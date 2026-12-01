using System.Globalization;
using System.Text;
using ChatBot.Domain;
using Microsoft.Extensions.Logging;

namespace ChatBot.Application;

/// <summary>
/// Máquina de estados de la conversación. No conoce la forma del webhook de Meta
/// (eso es trabajo de Infrastructure/WhatsApp): recibe un IncomingUserMessage ya
/// normalizado y decide qué responder y a qué estado pasar.
///
/// Los mensajes salientes se envían ANTES de mutar el estado en memoria, y el estado
/// se persiste una sola vez al final de HandleIncomingMessageAsync. Si el envío falla
/// (WhatsAppSendException), la excepción se propaga sin llegar a esa mutación ni al
/// guardado: el usuario queda en el mismo estado que tenía, listo para reintentar con
/// su próximo mensaje, en vez de avanzar un estado que nunca llegó a notificársele.
/// </summary>
public class ConversationOrchestrator : IConversationOrchestrator
{
    private static readonly HashSet<string> MenuCommands = new(StringComparer.Ordinal) { "menu", "inicio", "volver", "regresar" };
    private static readonly HashSet<string> CancelCommands = new(StringComparer.Ordinal) { "cancelar", "cancel" };

    private readonly IConversationRepository _conversations;
    private readonly IDepartmentRepository _departments;
    private readonly IWhatsAppSender _sender;
    private readonly IMenuPresenter _menuPresenter;
    private readonly IRedirectionLinkBuilder _linkBuilder;
    private readonly ILogger<ConversationOrchestrator> _logger;

    public ConversationOrchestrator(
        IConversationRepository conversations,
        IDepartmentRepository departments,
        IWhatsAppSender sender,
        IMenuPresenter menuPresenter,
        IRedirectionLinkBuilder linkBuilder,
        ILogger<ConversationOrchestrator> logger)
    {
        _conversations = conversations;
        _departments = departments;
        _sender = sender;
        _menuPresenter = menuPresenter;
        _linkBuilder = linkBuilder;
        _logger = logger;
    }

    public async Task HandleIncomingMessageAsync(IncomingUserMessage message, CancellationToken cancellationToken = default)
    {
        var conversation = await _conversations.GetOrCreateAsync(message.UserId, message.PhoneNumber, cancellationToken)
            .ConfigureAwait(false);

        if (!string.IsNullOrEmpty(message.PhoneNumber))
        {
            conversation.NumeroTelefono = message.PhoneNumber;
        }

        var normalizedCommand = message.Text is null ? null : NormalizeCommand(message.Text);

        if (normalizedCommand is not null && MenuCommands.Contains(normalizedCommand))
        {
            await ResetToMainMenuAsync(conversation, cancellationToken).ConfigureAwait(false);
        }
        else if (normalizedCommand is not null && CancelCommands.Contains(normalizedCommand))
        {
            await CancelAsync(conversation, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            if (!Enum.TryParse<ConversationState>(conversation.Estado, out var state))
            {
                _logger.LogWarning(
                    "Estado de conversación desconocido '{Estado}' para {UserId}; se reinicia al menú principal.",
                    conversation.Estado, conversation.PartitionKey);
                state = ConversationState.EsperandoMenuPrincipal;
            }

            switch (state)
            {
                case ConversationState.EsperandoMenuPrincipal:
                    await HandleMainMenuAsync(conversation, message, cancellationToken).ConfigureAwait(false);
                    break;
                case ConversationState.EsperandoSubmenu:
                    await HandleSubmenuAsync(conversation, message, cancellationToken).ConfigureAwait(false);
                    break;
                default:
                    await HandleTerminalStateAsync(conversation, cancellationToken).ConfigureAwait(false);
                    break;
            }
        }

        await _conversations.SaveAsync(conversation, cancellationToken).ConfigureAwait(false);
    }

    private async Task HandleMainMenuAsync(ConversationEntity conversation, IncomingUserMessage message, CancellationToken cancellationToken)
    {
        if (message.SelectedOptionId is { } departmentId)
        {
            var department = await _departments.GetDepartmentAsync(departmentId, cancellationToken).ConfigureAwait(false);
            if (department is { Activo: true })
            {
                if (!department.TieneSubmenu)
                {
                    // Caso "Reportar pagos": no hay asesora ni submenú, solo instrucción directa.
                    await _sender.SendTextMessageAsync(
                        conversation.PartitionKey,
                        conversation.NumeroTelefono,
                        department.MensajeDirecto ?? "Gracias, hemos recibido tu mensaje.",
                        cancellationToken).ConfigureAwait(false);

                    conversation.Estado = nameof(ConversationState.Completado);
                    conversation.DepartamentoSeleccionado = department.RowKey;
                    conversation.OpcionSeleccionada = null;
                    return;
                }

                var options = await _departments.GetActiveOptionsAsync(department.RowKey, cancellationToken).ConfigureAwait(false);
                if (options.Count == 0)
                {
                    _logger.LogWarning("El departamento {DepartmentId} no tiene opciones activas configuradas.", department.RowKey);
                    await _sender.SendTextMessageAsync(
                        conversation.PartitionKey,
                        conversation.NumeroTelefono,
                        "En este momento no hay opciones disponibles para ese departamento. Por favor intenta más tarde.",
                        cancellationToken).ConfigureAwait(false);
                    return;
                }

                await _sender.SendInteractiveListAsync(
                    conversation.PartitionKey,
                    conversation.NumeroTelefono,
                    _menuPresenter.BuildSubmenu(department, options),
                    cancellationToken).ConfigureAwait(false);

                conversation.Estado = nameof(ConversationState.EsperandoSubmenu);
                conversation.DepartamentoSeleccionado = department.RowKey;
                conversation.OpcionSeleccionada = null;
                return;
            }
        }

        // Sin selección reconocida (primer contacto, texto libre, o id inválido/inactivo):
        // (re)enviar el menú principal es la respuesta correcta en todos los casos.
        await SendMainMenuAsync(conversation, cancellationToken).ConfigureAwait(false);
    }

    private async Task HandleSubmenuAsync(ConversationEntity conversation, IncomingUserMessage message, CancellationToken cancellationToken)
    {
        var departmentId = conversation.DepartamentoSeleccionado;
        if (departmentId is null)
        {
            // Estado inconsistente (no debería ocurrir en operación normal): reiniciar es más seguro que fallar.
            await ResetToMainMenuAsync(conversation, cancellationToken).ConfigureAwait(false);
            return;
        }

        if (message.SelectedOptionId is { } optionId)
        {
            var option = await _departments.GetOptionAsync(departmentId, optionId, cancellationToken).ConfigureAwait(false);
            if (option is { Activo: true })
            {
                var link = _linkBuilder.Build(option);
                await _sender.SendCtaUrlMessageAsync(
                    conversation.PartitionKey,
                    conversation.NumeroTelefono,
                    new CtaUrlMessage(
                        BodyText: $"Para continuar con *{option.Etiqueta}*, pulsa el botón y envía el mensaje que ya dejamos preparado.",
                        DisplayText: "Abrir chat",
                        Url: link),
                    cancellationToken).ConfigureAwait(false);

                conversation.Estado = nameof(ConversationState.Redirigido);
                conversation.OpcionSeleccionada = option.RowKey;
                return;
            }
        }

        // Selección no reconocida: reenviar el submenú del mismo departamento.
        var department = await _departments.GetDepartmentAsync(departmentId, cancellationToken).ConfigureAwait(false);
        if (department is null)
        {
            await ResetToMainMenuAsync(conversation, cancellationToken).ConfigureAwait(false);
            return;
        }

        var options = await _departments.GetActiveOptionsAsync(departmentId, cancellationToken).ConfigureAwait(false);
        await _sender.SendInteractiveListAsync(
            conversation.PartitionKey,
            conversation.NumeroTelefono,
            _menuPresenter.BuildSubmenu(department, options),
            cancellationToken).ConfigureAwait(false);
    }

    private Task HandleTerminalStateAsync(ConversationEntity conversation, CancellationToken cancellationToken)
    {
        return _sender.SendTextMessageAsync(
            conversation.PartitionKey,
            conversation.NumeroTelefono,
            "Tu solicitud anterior ya fue gestionada. Escribe *menú* si necesitas iniciar una nueva consulta.",
            cancellationToken);
    }

    private async Task ResetToMainMenuAsync(ConversationEntity conversation, CancellationToken cancellationToken)
    {
        conversation.Estado = nameof(ConversationState.EsperandoMenuPrincipal);
        conversation.DepartamentoSeleccionado = null;
        conversation.OpcionSeleccionada = null;
        await SendMainMenuAsync(conversation, cancellationToken).ConfigureAwait(false);
    }

    private async Task CancelAsync(ConversationEntity conversation, CancellationToken cancellationToken)
    {
        await _sender.SendTextMessageAsync(
            conversation.PartitionKey,
            conversation.NumeroTelefono,
            "Listo, cancelamos tu solicitud. Escribe *menú* si necesitas ayuda nuevamente.",
            cancellationToken).ConfigureAwait(false);

        conversation.Estado = nameof(ConversationState.Completado);
    }

    private async Task SendMainMenuAsync(ConversationEntity conversation, CancellationToken cancellationToken)
    {
        var departments = await _departments.GetActiveDepartmentsAsync(cancellationToken).ConfigureAwait(false);
        if (departments.Count == 0)
        {
            _logger.LogWarning("No hay departamentos activos configurados en la tabla Departments.");
            await _sender.SendTextMessageAsync(
                conversation.PartitionKey,
                conversation.NumeroTelefono,
                "En este momento el menú no está disponible. Por favor intenta más tarde.",
                cancellationToken).ConfigureAwait(false);
            return;
        }

        await _sender.SendInteractiveListAsync(
            conversation.PartitionKey,
            conversation.NumeroTelefono,
            _menuPresenter.BuildMainMenu(departments),
            cancellationToken).ConfigureAwait(false);
    }

    private static string NormalizeCommand(string input)
    {
        var formD = input.Trim().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(formD.Length);
        foreach (var c in formD)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(c);
            }
        }

        return sb.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
    }
}
