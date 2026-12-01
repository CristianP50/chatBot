# Bot de WhatsApp María

Chatbot de WhatsApp para una administradora de propiedad horizontal. Recibe solicitudes de copropietarios
por el número central de WhatsApp Business, presenta un menú de opciones y redirige al copropietario a un
enlace `wa.me` del asesor responsable del departamento elegido. No hay integración de los números de las
asesoras con Cloud API: solo se usan para construir enlaces.

## Stack

- C# / .NET 10, Azure Functions Isolated Worker (Consumption plan).
- Persistencia: Azure Table Storage (mismo storage account que `AzureWebJobsStorage`).
- Integración de WhatsApp: Meta WhatsApp Cloud API (Graph API), solo el número central.
- Monitoreo: Application Insights vía OpenTelemetry (ya configurado en `Program.cs`).
- Secretos: Application Settings del Function App (Key Vault references a futuro, no desde el día uno).

## Arquitectura

```
Meta WhatsApp Cloud API
        │  GET/POST /api/webhook
        ▼
Functions/            → HTTP trigger: verificación de firma, parsing, idempotencia
Application/           → ConversationOrchestrator (máquina de estados), interfaces de repos
Infrastructure/
  WhatsApp/            → cliente Graph API, validador de firma, DTOs de Meta
  Persistence/         → repositorios de Table Storage
Domain/                → entidades de tabla y enum de estado
Options/               → configuración fuertemente tipada
```

Reglas de diseño que no se deben romper:
- Los números de las asesoras y los textos del menú viven en Table Storage (`Departments` /
  `DepartmentOptions`), nunca hardcodeados en código ni en wa.me construidos a mano.
- Agregar un departamento u opción nueva = insertar filas, no tocar el orquestador.
- La Function nunca asume que puede enviar mensajes desde el número de una asesora: solo construye
  enlaces `wa.me` para que el copropietario los pulse.
- Toda escritura de secretos pasa por configuración/Key Vault, nunca por código fuente.
- Responder 200 a Meta siempre que la firma sea válida, incluso si falló el envío de la respuesta
  (se loguea el error en App Insights, no se reintenta infinitamente).

## Identidad del usuario: user_id (BSUID), no número de teléfono

Desde 2026 Meta identifica a cada contacto con un **Business-Scoped User ID** (`user_id` en
`contacts[]`, `from_user_id` en `messages[]`), además del `wa_id`/`from` tradicional. Motivo por
el que NO usamos el número de teléfono como clave:
- `wa_id`/`from` pueden venir **ausentes** del webhook si el usuario activó un username de
  WhatsApp y no se cumplen ciertas condiciones de interacción reciente.
- El `user_id` siempre está presente en todo webhook de mensaje entrante.
- Si el usuario cambia de número, Meta regenera el `user_id` pero envía un evento de sistema
  (`user_changed_number` / `user_changed_user_id`) con `previous_user_id` → `user_id`, pensado
  para que el negocio re-enlace su propio registro. **Pendiente**: hoy no escuchamos ese evento;
  si ocurre, el copropietario simplemente ve el menú de nuevo (impacto bajo, es solo navegación
  de menú, no se pierde historial de negocio). Re-evaluar si se agrega historial persistente.
- Para responder, el Graph API ahora acepta un campo `recipient` con el `user_id` (BSUID) en vez
  de `to` con el número — así evitamos depender del teléfono también para el envío.
- Fuente: [Business-scoped user IDs — Meta for Developers](https://developers.facebook.com/documentation/business-messaging/whatsapp/business-scoped-user-ids/).

Por eso: `PartitionKey` de `Conversations` y `ProcessedMessages` = `user_id` (BSUID). El `wa_id`
se guarda solo como dato informativo (`ConversationEntity.NumeroTelefono`), nunca como clave.

## Modelo de datos (Table Storage)

- **Conversations**: PartitionKey = `user_id` (BSUID) del copropietario, RowKey = `"STATE"`.
  Campos: `Estado` (string del enum `ConversationState`), `DepartamentoSeleccionado`,
  `OpcionSeleccionada`, `UltimaInteraccionUtc`, `NumeroTelefono` (wa_id, opcional/informativo).
- **Departments**: PartitionKey = `"Departamento"`, RowKey = id de departamento (ej. `Facturacion`,
  `ReportarPagos`). Campos: `Nombre`, `Orden`, `Activo`, `TieneSubmenu`, `MensajeDirecto`
  (usado cuando `TieneSubmenu = false`, ej. Reportar pagos).
- **DepartmentOptions**: PartitionKey = id de departamento, RowKey = id de opción (ej.
  `EstadoCuenta`). Campos: `Etiqueta`, `NumeroAsesora`, `PlantillaMensaje`, `Orden`, `Activo`.
  `NumeroAsesora` sigue siendo un número de teléfono real: es para construir el enlace público
  `wa.me`, no para llamar al Graph API, así que el cambio de identidad de arriba no le aplica.
- **ProcessedMessages**: PartitionKey = `user_id` (BSUID) del remitente, RowKey = `wamid` del
  mensaje de Meta. Se inserta con `Add` (falla en 409 si ya existe) **antes** de procesar: es el
  mecanismo de idempotencia, no una comprobación de lectura previa.

## Estados de conversación

`EsperandoMenuPrincipal` → `EsperandoSubmenu` → `Redirigido` / `Completado`. Comandos globales en
cualquier estado: "menú" (reinicia a `EsperandoMenuPrincipal`), "cancelar" (`Completado`).

## Cliente de WhatsApp Cloud API (Etapa 2)

- `IWhatsAppSender` (Application) expone tres operaciones: texto libre, interactive list, y botón
  CTA URL (`CtaUrlMessage`: cuerpo + texto de botón + url), cada una con su propio modelo —
  no la forma de Meta. Así, quien construya un menú o una redirección no depende del formato de
  Graph API.
- `WhatsAppCloudApiClient` (Infrastructure/WhatsApp) traduce ese modelo a `SendTextMessageRequest` /
  `SendInteractiveListRequest` y hace POST a `{PhoneNumberId}/messages`. **Siempre** envía por
  `"recipient"` (BSUID, ver sección de identidad de usuario más arriba) y **además** envía `"to"`
  (el teléfono) cuando se conoce — `IWhatsAppSender.SendTextMessageAsync`/`SendInteractiveListAsync`
  reciben un `recipientPhoneNumber` opcional para esto, que el orquestador llena con
  `conversation.NumeroTelefono`. Motivo (confirmado empíricamente en diciembre 2026, no solo por
  doc): el allow-list de números de destinatario del número de pruebas de Meta valida el campo
  `"to"`, no `"recipient"` — enviando solo `"recipient"` Graph API devuelve 400
  `(#131030) Recipient phone number not in allowed list` aunque el número sí esté permitido. Un
  POST con ambos campos a la vez sí es aceptado por Graph API sin conflicto. Cuando no se conoce el
  teléfono (usuario con username de WhatsApp, `wa_id` ausente) se omite `"to"` y se envía solo
  `"recipient"`, como antes.
- Falla de envío → `WhatsAppSendException` (status HTTP + código de error de Meta + fbtrace_id).
  No se reintenta sola: Etapa 4 decide qué hacer (loguear y de todas formas responder 200 a Meta).
- `IWebhookSignatureValidator` valida `X-Hub-Signature-256` con HMAC-SHA256 sobre el **body crudo**
  (bytes, antes de cualquier deserialización) y comparación en tiempo constante
  (`CryptographicOperations.FixedTimeEquals`) para evitar timing attacks.
- `WhatsAppOptions` (Options/) se registra con `Configure<T>` desde la sección `WhatsApp` de la
  configuración; en `local.settings.json`/Application Settings las claves van planas con `__`
  (`WhatsApp__AccessToken`, etc.) — es la convención que Azure App Service traduce a `:` y que
  también acepta Key Vault references sin tocar código.
- DTOs del payload entrante (`Infrastructure/WhatsApp/Dtos/Inbound`) ya contemplan que `wa_id`/`from`
  pueden venir null (username de WhatsApp) y que `statuses` (confirmaciones de entrega/lectura) no
  son solicitudes del usuario: Etapa 3/4 deben ignorarlas explícitamente, no solo omitir su manejo.

## Orquestador de conversación y menús (Etapa 3, absorbe la Etapa 5)

La Etapa 5 ("construcción dinámica de menús y enlaces") se fusionó con la 3: el orquestador no
tiene nada funcional que hacer sin poder construir un menú o un enlace, así que se implementaron
juntas. El plan original de 6 etapas queda en 5.

- `IConversationOrchestrator.HandleIncomingMessageAsync(IncomingUserMessage)` es el único punto de
  entrada de la máquina de estados; no conoce la forma del webhook de Meta (eso es de Infra/Etapa 4).
- Orden deliberado dentro de cada rama: **enviar primero, mutar el estado en memoria después**. El
  guardado (`IConversationRepository.SaveAsync`) ocurre una sola vez, al final de
  `HandleIncomingMessageAsync`. Si el envío lanza `WhatsAppSendException`, la mutación de estado
  nunca se alcanza y el guardado tampoco se ejecuta: el usuario queda en el mismo estado, listo
  para reintentar con su próximo mensaje, en vez de avanzar algo que nunca llegó a notificársele.
- Comandos globales ("menu"/"menú"/"inicio"/"volver"/"regresar" → reinicia; "cancelar"/"cancel" →
  `Completado`) se evalúan ANTES que el estado, en cualquier estado. Se normalizan quitando tildes
  (Unicode NFD) y pasando a minúsculas, para que "menú" y "menu" sean equivalentes.
- En `EsperandoMenuPrincipal` o `EsperandoSubmenu`, cualquier entrada no reconocida (texto libre,
  tipo de mensaje no soportado como audio/imagen, id inactivo o inexistente) reenvía el menú o
  submenú correspondiente — no hace falta distinguir "usuario nuevo" de "tecleó algo raro", el
  resultado correcto es el mismo. En `Redirigido`/`Completado`, cualquier entrada que no sea un
  comando global solo recuerda escribir "menú".
- `IMenuPresenter`/`MenuPresenter` (Application) traduce `DepartmentEntity`/`DepartmentOptionEntity`
  a `InteractiveListMessage`, respetando los límites reales de WhatsApp: título de fila ≤ 24
  caracteres, descripción ≤ 72, botón ≤ 20, máx. 10 filas. Dos opciones del guion original del menú
  ("Inquietudes de convivencia", "Emergencias fuera del horario laboral") superan los 24 caracteres
  de título: se truncan con "…" y el texto completo se conserva en la descripción, así no se pierde
  información frente al usuario aunque la tabla `DepartmentOptions` use etiquetas largas.
- `IRedirectionLinkBuilder`/`RedirectionLinkBuilder` arma el `wa.me/<numero>?text=<mensaje>` desde
  `DepartmentOptionEntity` (número y plantilla siempre de configuración, nunca fijos en código),
  usando `Uri.EscapeDataString` — produce el mismo formato de codificación del ejemplo de Meta
  (`%20`, `%2C`, etc.). `ConversationOrchestrator.HandleSubmenuAsync` no manda ese link como texto
  plano: lo envía con `IWhatsAppSender.SendCtaUrlMessageAsync` (botón CTA URL con ícono de enlace,
  texto de botón fijo "Abrir chat"), para que no se vea como una URL pelada en el chat.

## Function HTTP del webhook (Etapa 4)

- `Functions/WebhookFunction.cs` es el único punto de entrada HTTP, con dos funciones sobre la
  misma ruta `webhook`: `WebhookVerify` (GET, verificación de Meta) y `WebhookReceive` (POST,
  eventos entrantes). No conoce estados de conversación: solo traduce el payload crudo a
  `IncomingUserMessage` y delega en `IConversationOrchestrator`.
- `WebhookVerify` responde el `hub.challenge` tal cual (texto plano, no JSON) solo si
  `hub.mode=subscribe` y `hub.verify_token` coincide con `WhatsAppOptions.VerifyToken`; si no,
  403.
- `WebhookReceive` lee el body crudo en bytes (antes de deserializar) y lo pasa a
  `IWebhookSignatureValidator.IsValid`. Firma inválida → 401 sin procesar nada. Firma válida →
  siempre se responde 200 a Meta de ahí en adelante, incluso si falla el parseo, el envío de
  WhatsApp, o cualquier otro paso (se loguea en `ILogger`, no se reintenta), según la regla de
  diseño de la sección Arquitectura.
- Recorre `entry[].changes[].value`: si `messages` viene vacío/ausente (el `value` solo trae
  `statuses`), se ignora ese `change` completo sin tocar el orquestador.
- Por cada `WhatsAppMessage`: si falta `from_user_id` (BSUID) o `id` (wamid) se descarta con
  log de error (no se puede identificar al usuario ni garantizar idempotencia). Si no,
  `IProcessedMessageRepository.TryMarkAsProcessedAsync` decide si es duplicado (reintento de
  Meta) antes de construir el `IncomingUserMessage`.
- Mapeo a `IncomingUserMessage`: `Text` solo se llena si `message.Type == "text"`;
  `SelectedOptionId` solo si `message.Type == "interactive"` (`list_reply` o `button_reply`).
  Cualquier otro tipo (audio, imagen, sticker, ubicación, etc.) llega con ambos en `null`, y es
  el orquestador quien decide que eso reenvía el menú/submenú — la Function no distingue tipos
  no soportados de texto libre no reconocido.
- `WhatsAppSendException` se captura alrededor de la llamada al orquestador: se loguea con
  `HttpStatusCode`/`MetaErrorCode`/`FbtraceId` y la función igual devuelve 200.

## Datos semilla y seed tool (Etapa 5)

- `ChatBot.Seed/` es un proyecto de consola separado del Function App (no se despliega a Azure):
  referencia `ChatBot.csproj` para reutilizar `DepartmentEntity`/`DepartmentOptionEntity` en vez
  de duplicar el esquema. `SeedData.cs` define en código el guion real de departamentos/opciones;
  `Program.cs` hace `UpsertEntity` (idempotente, se puede correr varias veces sin duplicar filas)
  contra las tablas `Departments`/`DepartmentOptions` de la connection string que recibe.
- Uso: `dotnet run --project ChatBot.Seed -- "<connection-string>"`, o sin argumento si la
  variable de entorno `AzureWebJobsStorage` ya apunta al storage account correcto (local con
  Azurite: `UseDevelopmentStorage=true`; contra el storage account real: su connection string).
  Las tablas se crean solas (`CreateIfNotExistsAsync`) si no existen.
- Guion actual sembrado (todas las asesoras apuntan hoy al número de pruebas de Cristian,
  `573112258040`, mientras se asignan los números definitivos de cada asesora):
  1. Facturación → Pago de proveedores, Estado de cuenta.
  2. Daños → Inquietudes de convivencia, Mantenimientos.
  3. Paz y salvo → Solicitud de paz y salvo, Certificados.
  4. Otras consultas → Consultas generales, Emergencias fuera del horario laboral.
  5. Reportar pagos → sin submenú ni asesora (`TieneSubmenu = false`): ese número de Meta solo
     recibe comprobantes, no es para contacto humano, así que su `MensajeDirecto` trae el enlace
     `wa.me` ya embebido y codificado (mismo `Uri.EscapeDataString` que usa
     `RedirectionLinkBuilder`) en vez de solo texto informativo.
- Application Settings del Function App en Azure (mismas claves que `local.settings.json`, con
  `__` para que Azure las traduzca a la sección `WhatsApp` de configuración): `WhatsApp__AccessToken`,
  `WhatsApp__PhoneNumberId`, `WhatsApp__ApiVersion`, `WhatsApp__AppSecret`, `WhatsApp__VerifyToken`.
  `AzureWebJobsStorage` ya la gestiona Azure al crear el Function App (Consumption plan); el seed
  tool debe apuntar a ese mismo storage account para que el bot lea las filas que inserta.
  Key Vault references quedan para más adelante (ver sección Stack), no es parte de esta etapa.

## Avance por etapas

- [x] Etapa 1: Dominio + persistencia en Table Storage.
- [x] Etapa 2: Cliente WhatsApp Cloud API (envío, firma, DTOs).
- [x] Etapa 3: Orquestador de conversación + construcción de menús y enlaces wa.me.
- [x] Etapa 4: Function HTTP del webhook (GET/POST) — conecta firma + idempotencia + parsing de
      payload + orquestador.
- [x] Etapa 5: Datos semilla reales (`ChatBot.Seed`) para Departments/DepartmentOptions y claves
      de Application Settings documentadas. Pendiente que el usuario cargue los valores reales de
      `WhatsApp__AccessToken`/`PhoneNumberId`/`AppSecret` en el Function App ya creado en Azure y
      corra el seed contra el storage account real.

Se desarrolla por etapas: no generar toda la solución de una sola vez, cada etapa entrega código
funcional y se explica antes de seguir.
