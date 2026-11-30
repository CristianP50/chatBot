using Azure;
using Azure.Data.Tables;
using ChatBot.Application;
using ChatBot.Domain;

namespace ChatBot.Infrastructure.Persistence;

public class TableStorageConversationRepository : IConversationRepository
{
    private const string TableName = "Conversations";

    private readonly TableClient _table;

    public TableStorageConversationRepository(TableServiceClient tableServiceClient)
    {
        _table = tableServiceClient.GetTableClient(TableName);
    }

    public async Task<ConversationEntity> GetOrCreateAsync(string userId, string? numeroTelefono = null, CancellationToken cancellationToken = default)
    {
        await _table.CreateIfNotExistsAsync(cancellationToken).ConfigureAwait(false);

        var existing = await _table.GetEntityIfExistsAsync<ConversationEntity>(
            userId, ConversationEntity.FixedRowKey, cancellationToken: cancellationToken).ConfigureAwait(false);

        if (existing.HasValue)
        {
            return existing.Value!;
        }

        var created = new ConversationEntity
        {
            PartitionKey = userId,
            Estado = nameof(ConversationState.EsperandoMenuPrincipal),
            UltimaInteraccionUtc = DateTimeOffset.UtcNow,
            NumeroTelefono = numeroTelefono
        };

        try
        {
            await _table.AddEntityAsync(created, cancellationToken).ConfigureAwait(false);
            return created;
        }
        catch (RequestFailedException ex) when (ex.Status == 409)
        {
            // Carrera entre dos entregas casi simultáneas de Meta para el mismo usuario nuevo.
            var fresh = await _table.GetEntityAsync<ConversationEntity>(
                userId, ConversationEntity.FixedRowKey, cancellationToken: cancellationToken).ConfigureAwait(false);
            return fresh.Value;
        }
    }

    public async Task SaveAsync(ConversationEntity conversation, CancellationToken cancellationToken = default)
    {
        conversation.UltimaInteraccionUtc = DateTimeOffset.UtcNow;
        await _table.UpsertEntityAsync(conversation, TableUpdateMode.Replace, cancellationToken).ConfigureAwait(false);
    }
}
