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

## Modelo de datos (Table Storage)

- **Conversations**: PartitionKey = número E.164 sin `+` del copropietario, RowKey = `"STATE"`.
  Campos: `Estado` (string del enum `ConversationState`), `DepartamentoSeleccionado`,
  `OpcionSeleccionada`, `UltimaInteraccionUtc`.
- **Departments**: PartitionKey = `"Departamento"`, RowKey = id de departamento (ej. `Facturacion`,
  `ReportarPagos`). Campos: `Nombre`, `Orden`, `Activo`, `TieneSubmenu`, `MensajeDirecto`
  (usado cuando `TieneSubmenu = false`, ej. Reportar pagos).
- **DepartmentOptions**: PartitionKey = id de departamento, RowKey = id de opción (ej.
  `EstadoCuenta`). Campos: `Etiqueta`, `NumeroAsesora`, `PlantillaMensaje`, `Orden`, `Activo`.
- **ProcessedMessages**: PartitionKey = número del remitente, RowKey = `wamid` del mensaje de Meta.
  Se inserta con `Add` (falla en 409 si ya existe) **antes** de procesar: es el mecanismo de
  idempotencia, no una comprobación de lectura previa.

## Estados de conversación

`EsperandoMenuPrincipal` → `EsperandoSubmenu` → `Redirigido` / `Completado`. Comandos globales en
cualquier estado: "menú" (reinicia a `EsperandoMenuPrincipal`), "cancelar" (`Completado`).

## Avance por etapas

- [x] Etapa 1: Dominio + persistencia en Table Storage.
- [ ] Etapa 2: Cliente WhatsApp Cloud API (envío, firma, DTOs).
- [ ] Etapa 3: Orquestador de conversación.
- [ ] Etapa 4: Function HTTP del webhook (GET/POST).
- [ ] Etapa 5: Construcción dinámica de menús y enlaces wa.me.
- [ ] Etapa 6: Configuración, secretos y datos semilla.

Se desarrolla por etapas: no generar toda la solución de una sola vez, cada etapa entrega código
funcional y se explica antes de seguir.
