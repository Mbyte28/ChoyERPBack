# ChoyERP — Backend

Backend interno del ERP de CHOY. Implementa la **Fase 1**, el módulo de
**Contrataciones**, el de **Almacén**, el de **Ventas e instalaciones**, el de
**Equipos instalados y su seguimiento**, el de **Visitas técnicas y
mantenimiento** y el de **Ingeniería y documentación técnica** definidos en
[`ERP_CHOY_Especificacion_Backend.md`](ERP_CHOY_Especificacion_Backend.md):

- Estructura base de la solución y manejo consistente de errores.
- Autenticación con JWT y refresh tokens rotativos.
- Usuarios, roles y permisos.
- Trabajadores de CHOY.
- Clientes y sus direcciones.
- Solicitudes, cotizaciones, contratos y proyectos.
- Almacén: artículos, existencias, entradas, salidas, ajustes y kardex.
- Ventas de equipos con descuento de stock al confirmar.
- Instalaciones derivadas de una venta o de un proyecto.
- Equipos instalados con su ficha técnica e historial de estados operativos.
- Visitas técnicas e inspecciones de equipos con mediciones.
- Planes de mantenimiento preventivo y órdenes de trabajo con repuestos.
- Sistemas de refrigeración con componentes y documentación técnica asociada.
- Documentación OpenAPI / Swagger UI integrada en el backend (sin frontend dedicado).
- Migraciones de base de datos y seed inicial.

> **Estado:** Fase 1, Contrataciones, Almacén, Ventas e instalaciones, Equipos
> instalados, Visitas y mantenimiento, e Ingeniería y documentación técnica.
> La Fase 1 de la especificación queda cubierta; las siguientes fases se
> detallan al final del documento.

---

## 1. Stack

| Componente | Tecnología |
|---|---|
| Lenguaje | C# 14 / .NET 10 |
| Framework | ASP.NET Core Web API (controladores) |
| Base de datos | PostgreSQL 17 |
| ORM | Entity Framework Core 10 + Npgsql |
| Autenticación | JWT (access token) + refresh token opaco rotativo |
| Contraseñas | BCrypt (work factor 12) |
| Validación | FluentValidation |
| Documentación | OpenAPI + Swagger UI (Swashbuckle) |
| Pruebas | xUnit + EF Core InMemory |
| Contenedores | Docker / Docker Compose |

---

## 2. Arquitectura

Monolito modular organizado con **Clean Architecture**. No son
microservicios: es un único proceso desplegable, dividido en capas con
dependencias hacia adentro y módulos por funcionalidad. Esa separación
permite extraer un módulo a un microservicio más adelante sin reescribir
el dominio.

```
ChoyERP.Api ──────────────► ChoyERP.Infrastructure ──► ChoyERP.Application ──► ChoyERP.Domain
     │                              │                          │
     └──────────────► ChoyERP.Application ◄────────────────────┘
```

| Proyecto | Responsabilidad |
|---|---|
| `ChoyERP.Domain` | Entidades y reglas centrales. Sin dependencias de framework. |
| `ChoyERP.Application` | Casos de uso, DTOs, validaciones, contratos de persistencia y seguridad. |
| `ChoyERP.Infrastructure` | EF Core/PostgreSQL, BCrypt, JWT, auditoría y seed. |
| `ChoyERP.Api` | Endpoints, autenticación/autorización HTTP, middleware y composición. |
| `tests/ChoyERP.UnitTests` | Pruebas de reglas y servicios de aplicación. |

### Estructura

```
src/
  ChoyERP.Domain/
    Entities/{Users,Workers,Clients,Contracting,Inventory,Sales,Installations,Equipment,Maintenance,Engineering,Auditing}
  ChoyERP.Application/
    Common/{Exceptions,Extensions,Interfaces,Models,Security}
    Features/{Auth,Users,Roles,Workers,Clients,Contracting,Inventory,Sales,Installations,Equipment,Maintenance,Engineering}
  ChoyERP.Infrastructure/
    Persistence/{Configurations,Migrations,Seed}
    Identity/  Auditing/
  ChoyERP.Api/
    Authorization/  Controllers/  Filters/  Middleware/  Services/
tests/ChoyERP.UnitTests/
```

---

## 3. Puesta en marcha

### Requisitos

- .NET SDK 10
- Docker Desktop (para PostgreSQL) o una instancia de PostgreSQL 17

### Opción A — API local + PostgreSQL en Docker (recomendada para desarrollo)

```bash
# 1. Levantar solo PostgreSQL
docker compose up -d db

# 2. Restaurar herramientas y dependencias
dotnet tool restore
dotnet restore

# 3. Ejecutar la API (aplica migraciones y seed en Development)
dotnet run --project src/ChoyERP.Api
```

- Swagger UI: <https://localhost:7080/swagger>
- OpenAPI JSON: <https://localhost:7080/swagger/v1/swagger.json>
- Health check: <https://localhost:7080/health>
- API HTTP: <http://localhost:5080>

### Opción B — Todo con Docker

```bash
docker compose up --build
```

- API + Swagger UI: <http://localhost:5080/swagger>
- OpenAPI JSON: <http://localhost:5080/swagger/v1/swagger.json>
- PostgreSQL: `localhost:5432`

### Credenciales iniciales (solo desarrollo)

| Campo | Valor |
|---|---|
| Correo | `admin@choy.local` |
| Contraseña | `Choy.Admin#2026` |

El seed es idempotente y se controla con la sección `Seed`. En producción
configure `Seed__AdminPassword` (o desactive el seed) y **cambie la
contraseña en el primer acceso**. En Development también se crean datos de
demostración (`Seed:DemoData`): tres trabajadores, dos clientes, cuatro
artículos de almacén y su stock inicial (uno de ellos bajo el mínimo).

---

## 4. Configuración

| Clave | Descripción | Producción |
|---|---|---|
| `ConnectionStrings:Default` | Cadena de conexión a PostgreSQL | Obligatoria |
| `Jwt:Issuer` / `Jwt:Audience` | Emisor y audiencia del token | Obligatorias |
| `Jwt:SigningKey` | Clave HMAC de al menos 32 caracteres | Obligatoria (secreto) |
| `Jwt:AccessTokenMinutes` | Vida del access token (15 por defecto) | Configurable |
| `Jwt:RefreshTokenDays` | Vida del refresh token (7 por defecto) | Configurable |
| `Cors:AllowedOrigins` | Orígenes permitidos del frontend | Obligatorio |
| `Database:MigrateOnStartup` | Aplica migraciones al arrancar | Recomendado `false` en prod |
| `Seed:Enabled` | Ejecuta el seed idempotente | `false` tras el primer despliegue |
| `Seed:AdminEmail` / `Seed:AdminPassword` | Administrador inicial | Solo el primer arranque |
| `Seed:DemoData` | Datos de demostración | `false` |

En contenedores use variables de entorno con doble guion bajo, por ejemplo
`Jwt__SigningKey`. **Nunca** versione secretos reales: `appsettings.json`
deja las claves sensibles vacías a propósito.

---

## 5. Autenticación y autorización

### Flujo

1. `POST /api/auth/login` valida credenciales y devuelve:
   - `accessToken` JWT (15 min) con `sub`, `email`, `name`, `role` y `permission`.
   - `refreshToken` opaco (7 días). En la base solo se guarda su hash SHA-256.
2. El frontend envía `Authorization: Bearer <accessToken>`.
3. `POST /api/auth/refresh` **rota** el refresh token: revoca el anterior y
   emite uno nuevo. Si se reutiliza un token ya rotado, se revocan todas las
   sesiones del usuario (detección de robo).
4. `POST /api/auth/logout` revoca el refresh token indicado o todas las
   sesiones si se omite.
5. `POST /api/auth/change-password` cambia la contraseña propia y revoca
   todas las sesiones.
6. `GET /api/users/me` devuelve la cuenta con sus permisos efectivos.

### Reglas

- La autorización se evalúa **en el servidor** con permisos, no con roles
  enviados por el frontend.
- Los permisos efectivos son la unión de los permisos de todos los roles.
- Los roles del sistema (`Administrador`, `Comercial`, `Ingeniería`,
  `Almacenero`, `Técnico`) no se pueden renombrar ni eliminar.
- El login está limitado a 10 intentos por minuto por IP.
- Al desactivar una cuenta se revocan sus refresh tokens.
- No es posible desactivar la propia cuenta.

### Permisos iniciales

| Módulo | Permisos |
|---|---|
| Usuarios | `users.read`, `users.create`, `users.update`, `users.deactivate`, `users.reset_password` |
| Roles | `roles.read`, `roles.manage` |
| Trabajadores | `workers.read`, `workers.create`, `workers.update`, `workers.deactivate` |
| Clientes | `clients.read`, `clients.create`, `clients.update`, `clients.deactivate` |
| Solicitudes | `requests.read`, `requests.create`, `requests.update`, `requests.cancel` |
| Cotizaciones | `quotes.read`, `quotes.create`, `quotes.update`, `quotes.send`, `quotes.decide` |
| Contratos | `contracts.read`, `contracts.create`, `contracts.update` |
| Proyectos | `projects.read`, `projects.create`, `projects.update` |
| Ingeniería | `engineering.read`, `engineering.create`, `engineering.update`, `engineering.approve` |
| Documentación técnica | `technical_documents.read`, `technical_documents.create`, `technical_documents.update`, `technical_documents.approve` |
| Almacén | `inventory.read`, `inventory.create`, `inventory.update`, `inventory.deactivate`, `inventory.move` |
| Ventas | `sales.read`, `sales.create`, `sales.update`, `sales.confirm`, `sales.deliver`, `sales.complete`, `sales.cancel` |
| Instalaciones | `installations.read`, `installations.create`, `installations.update`, `installations.complete`, `installations.cancel` |
| Equipos instalados | `equipment.read`, `equipment.create`, `equipment.update`, `equipment.change_status` |
| Visitas técnicas | `visits.read`, `visits.create`, `visits.update`, `visits.complete`, `visits.cancel` |
| Mantenimiento | `maintenance.read`, `maintenance.create`, `maintenance.update`, `maintenance.deactivate` |
| Órdenes de trabajo | `work_orders.read`, `work_orders.create`, `work_orders.update`, `work_orders.schedule`, `work_orders.start`, `work_orders.complete`, `work_orders.cancel`, `work_orders.parts` |

`Administrador` recibe todos los permisos al sembrarse. `Comercial` recibe el
flujo completo de contrataciones y de ventas (registro, confirmación y cierre),
registra los equipos instalados y consulta visitas, planes y órdenes de trabajo;
`Ingeniería` consulta solicitudes, cotizaciones, contratos, proyectos, almacén,
ventas e instalaciones, actualiza proyectos y equipos, cambia el estado
operativo de los equipos, programa y completa visitas, crea y programa planes
y órdenes de trabajo, y gestiona los sistemas de refrigeración, sus componentes
y la documentación técnica; `Almacenero` gestiona el catálogo y los movimientos de
inventario, registra la entrega de ventas y consulta los equipos y las órdenes
de trabajo; `Técnico` consulta proyectos, existencias y ventas, edita, inicia y
completa instalaciones, edita equipos y cambia su estado, programa y ejecuta
visitas con inspecciones, y crea, programa, inicia, completa y anula órdenes de
trabajo con sus repuestos.

> Al incorporar permisos nuevos, vuelva a ejecutar el seed (`Seed:Enabled=true`)
> una vez para registrarlos y asignarlos a los roles del sistema.

---

## 6. Endpoints

Todas las respuestas son JSON. Los errores usan `application/problem+json`
(`ProblemDetails`) con `traceId` y, en validaciones, un diccionario
`errors` por campo.

### Autenticación

| Método | Ruta | Acceso |
|---|---|---|
| POST | `/api/auth/login` | Anónimo (rate limited) |
| POST | `/api/auth/refresh` | Anónimo |
| POST | `/api/auth/logout` | Autenticado |
| POST | `/api/auth/change-password` | Autenticado |

### Usuarios

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/users/me` | Autenticado |
| GET | `/api/users` | `users.read` |
| GET | `/api/users/{id}` | `users.read` |
| POST | `/api/users` | `users.create` |
| PUT | `/api/users/{id}` | `users.update` |
| PATCH | `/api/users/{id}/status` | `users.deactivate` |
| POST | `/api/users/{id}/reset-password` | `users.reset_password` |

### Roles y permisos

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/roles` | `roles.read` |
| GET | `/api/roles/{id}` | `roles.read` |
| POST | `/api/roles` | `roles.manage` |
| PUT | `/api/roles/{id}` | `roles.manage` |
| DELETE | `/api/roles/{id}` | `roles.manage` |
| GET | `/api/permissions` | `roles.read` |

### Trabajadores

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/workers` | `workers.read` |
| GET | `/api/workers/{id}` | `workers.read` |
| POST | `/api/workers` | `workers.create` |
| PUT | `/api/workers/{id}` | `workers.update` |
| PATCH | `/api/workers/{id}/status` | `workers.deactivate` |

### Clientes

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/clients` | `clients.read` |
| GET | `/api/clients/{id}` | `clients.read` |
| POST | `/api/clients` | `clients.create` |
| PUT | `/api/clients/{id}` | `clients.update` |
| PATCH | `/api/clients/{id}/status` | `clients.deactivate` |
| POST | `/api/clients/{id}/addresses` | `clients.update` |
| PUT | `/api/clients/{id}/addresses/{addressId}` | `clients.update` |
| DELETE | `/api/clients/{id}/addresses/{addressId}` | `clients.update` |

### Contrataciones

Flujo completo: **solicitud → cotización → contrato → proyecto**. Los códigos
se generan automáticamente con los prefijos `SOL-`, `COT-`, `CTR-` y `PRY-`.

#### Solicitudes de proyecto

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/project-requests` | `requests.read` |
| GET | `/api/project-requests/{id}` | `requests.read` |
| POST | `/api/project-requests` | `requests.create` |
| PUT | `/api/project-requests/{id}` | `requests.update` |
| PATCH | `/api/project-requests/{id}/status` | `requests.cancel` |

#### Cotizaciones

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/quotes` | `quotes.read` |
| GET | `/api/quotes/{id}` | `quotes.read` |
| POST | `/api/quotes` | `quotes.create` |
| PUT | `/api/quotes/{id}` | `quotes.update` |
| POST | `/api/quotes/{id}/send` | `quotes.send` |
| POST | `/api/quotes/{id}/accept` | `quotes.decide` |
| POST | `/api/quotes/{id}/reject` | `quotes.decide` |
| POST | `/api/quotes/{id}/cancel` | `quotes.update` |

Reglas del flujo:

- Solo puede existir **una cotización en borrador** por solicitud. Al enviarla
  se libera la creación de una nueva versión (`COT-00002`, `COT-00003`…).
- Las cotizaciones enviadas son **inmutables**: para cambiar importes se crea
  una versión nueva.
- Aceptar una cotización **rechaza automáticamente** las demás y marca la
  solicitud como `Accepted`.
- Una cotización vencida (`validUntil`) no se puede aceptar: pasa a `Expired`.
- Los estados `Quoted` y `Accepted` de la solicitud los asigna el flujo de
  cotizaciones; no se pueden fijar manualmente.

#### Contratos

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/contracts` | `contracts.read` |
| GET | `/api/contracts/{id}` | `contracts.read` |
| POST | `/api/contracts` | `contracts.create` |
| PUT | `/api/contracts/{id}` | `contracts.update` |
| PATCH | `/api/contracts/{id}/status` | `contracts.update` |

- Se crea un contrato por cotización **aceptada**; el importe y la moneda se
  copian de la cotización.
- Transiciones: `Draft → Active → Completed`, y `Draft`/`Active → Cancelled`.
- Al anular un contrato se cancela el proyecto asociado si no está finalizado, la
  cotización aceptada pasa a `Cancelled` y la solicitud vuelve a `InEvaluation`
  para permitir una nueva cotización.
- No se puede completar un contrato mientras su proyecto no esté completado, ni
  anularlo si el proyecto ya está completado.

#### Proyectos

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/projects` | `projects.read` |
| GET | `/api/projects/{id}` | `projects.read` |
| POST | `/api/projects` | `projects.create` |
| PUT | `/api/projects/{id}` | `projects.update` |
| PATCH | `/api/projects/{id}/progress` | `projects.update` |
| PATCH | `/api/projects/{id}/status` | `projects.update` |

- Se crea un proyecto por contrato **vigente** (`Active`).
- El nombre y la ubicación se heredan de la solicitud; la ubicación queda
  congelada como texto para conservar el historial.
- Transiciones: `Planned → InProgress → Paused/Completed`, y
  `Planned`/`InProgress`/`Paused → Cancelled`.
- Al registrar un avance mayor que cero el proyecto pasa a `InProgress`; al
  llegar a **100 %** se completa, se registra la fecha real de fin y el
  contrato vigente se cierra automáticamente.

#### Catálogos y estados

Los enums se serializan como texto (`JsonStringEnumConverter`):

| Catálogo | Valores |
|---|---|
| `projectType` | `ColdRoom`, `FreezingTunnel`, `CoolingTunnel`, `Other` |
| `priority` | `Low`, `Normal`, `High`, `Urgent` |
| Estado de solicitud | `Received`, `InEvaluation`, `Quoted`, `Accepted`, `Rejected`, `Cancelled` |
| Estado de cotización | `Draft`, `Sent`, `Accepted`, `Rejected`, `Expired`, `Cancelled` |
| Estado de contrato | `Draft`, `Active`, `Completed`, `Cancelled` |
| Estado de proyecto | `Planned`, `InProgress`, `Paused`, `Completed`, `Cancelled` |

### Almacén

Catálogo de artículos y control de existencias. Los códigos se generan
automáticamente con los prefijos `ART-` (artículo) y `MOV-` (movimiento).

#### Artículos

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/inventory/items` | `inventory.read` |
| GET | `/api/inventory/items/{id}` | `inventory.read` |
| GET | `/api/inventory/items/{id}/movements` | `inventory.read` |
| POST | `/api/inventory/items` | `inventory.create` |
| PUT | `/api/inventory/items/{id}` | `inventory.update` |
| PATCH | `/api/inventory/items/{id}/status` | `inventory.deactivate` |

#### Movimientos

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/inventory/movements` | `inventory.read` |
| GET | `/api/inventory/movements/{id}` | `inventory.read` |
| POST | `/api/inventory/movements` | `inventory.move` |

Reglas del flujo:

- La existencia **solo** cambia con movimientos; editar el artículo no altera
  el stock. Un artículo nuevo empieza con existencia cero.
- Una **entrada** (`Entry`) suma cantidad y recalcula el **costo promedio
  ponderado**. Si no se envía `unitCost` se usa el costo promedio vigente.
- Una **salida** (`Exit`) valida la disponibilidad y descuenta al costo
  promedio; si no hay existencia suficiente devuelve `409` con el disponible.
  Puede asociarse a un proyecto (`projectId`), pero no a uno cancelado.
- Un **ajuste** (`Adjustment`) interpreta `quantity` como la **existencia
  contada resultante**, exige `reason` y guarda la diferencia. Un ajuste que no
  cambia la existencia devuelve `409`.
- `movementDate` no puede ser futura. `stockBefore`, `stockAfter` y
  `quantityDelta` quedan congelados en cada movimiento para construir el kardex.
- `totalCost` lleva signo: positivo en entradas y negativo en salidas o
  faltantes de un ajuste.
- Las salidas generadas al completar una orden de trabajo guardan `workOrderId`
  y usan el código `OT-xxxxx` como referencia; se consultan en el kardex del
  artículo y en el detalle de la orden.
- Un artículo inactivo no admite movimientos y no puede desactivarse mientras
  tenga existencia. La unidad de medida tampoco cambia si ya hay movimientos
  registrados (devuelve `409`).

#### Catálogos de almacén

| Catálogo | Valores |
|---|---|
| `category` | `Spare`, `Component`, `Equipment`, `Supply`, `Tool`, `Other` |
| `unit` | `Unit`, `Kilogram`, `Liter`, `Meter`, `Box`, `Set`, `Other` |
| `type` (movimiento) | `Entry`, `Exit`, `Adjustment` |

### Ventas de equipos

Venta de artículos del catálogo de almacén a un cliente, opcionalmente
asociada a un proyecto de ese mismo cliente. Los códigos se generan
automáticamente con el prefijo `VEN-`.

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/sales` | `sales.read` |
| GET | `/api/sales/{id}` | `sales.read` |
| POST | `/api/sales` | `sales.create` |
| PUT | `/api/sales/{id}` | `sales.update` |
| POST | `/api/sales/{id}/confirm` | `sales.confirm` |
| POST | `/api/sales/{id}/deliver` | `sales.deliver` |
| POST | `/api/sales/{id}/complete` | `sales.complete` |
| POST | `/api/sales/{id}/cancel` | `sales.cancel` |

Reglas del flujo:

- Ciclo de vida: `Draft → Confirmed → Delivered → Completed`, y
  `Draft → Cancelled`.
- Crear o editar un borrador **no** modifica el stock. Al **confirmar** se
  valida la disponibilidad de cada artículo y se descuenta el inventario con
  movimientos `Exit` que guardan `saleId` y `reference = VEN-xxxxx`.
- Una venta confirmada es **inmutable**: no se puede editar ni anular. Para
  devolver equipos se registra una entrada de almacén.
- Los importes se calculan en el servidor: `subtotal` es la suma de las líneas,
  `taxAmount = subtotal × taxRate` y `total = subtotal + taxAmount`. La tasa de
  impuesto debe estar entre 0 y 1.
- Cada línea congela la descripción y la unidad del artículo en el momento de
  la venta, y no admite artículos repetidos.
- Se valida que el cliente esté activo, que el proyecto pertenezca al cliente y
  no esté cancelado, y que las fechas no sean futuras (`saleDate`) ni
  incoherentes (`expectedDeliveryDate ≥ saleDate`).
- La entrega solo aplica a ventas confirmadas; `deliveredDate` no puede ser
  futura ni anterior a `saleDate`.
- El cierre solo aplica a ventas entregadas y se bloquea mientras la
  instalación asociada siga `Scheduled` o `InProgress`.
- La anulación solo aplica a borradores y exige un motivo.

| Catálogo | Valores |
|---|---|
| Estado de venta | `Draft`, `Confirmed`, `Delivered`, `Completed`, `Cancelled` |

### Instalaciones

Instalación de los equipos vendidos o de un proyecto de ingeniería. Los
códigos se generan automáticamente con el prefijo `INS-`.

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/installations` | `installations.read` |
| GET | `/api/installations/{id}` | `installations.read` |
| POST | `/api/installations` | `installations.create` |
| PUT | `/api/installations/{id}` | `installations.update` |
| POST | `/api/installations/{id}/start` | `installations.complete` |
| POST | `/api/installations/{id}/complete` | `installations.complete` |
| POST | `/api/installations/{id}/cancel` | `installations.cancel` |

Reglas del flujo:

- Una instalación se asocia **exactamente a una venta o a un proyecto**, nunca a
  ambos. Solo puede existir una instalación por venta y una por proyecto.
- La venta de origen debe estar `Confirmed` o `Delivered`; el proyecto no puede
  estar cancelado. El cliente debe estar activo.
- Si no se envían `name` ni `location`, se heredan del origen (por ejemplo,
  `Instalación de venta VEN-00001` y la ubicación del proyecto o de la
  dirección del cliente). El nombre y la ubicación quedan congelados como texto.
- La dirección y el técnico son opcionales, pero la dirección debe pertenecer al
  cliente y el técnico debe ser un trabajador activo.
- Ciclo de vida: `Scheduled → InProgress → Completed`, y
  `Scheduled`/`InProgress → Cancelled`.
- Una instalación debe **iniciarse antes de completarse**; cerrar una
  instalación programada sin fecha de inicio devuelve `409`.
- Las fechas de inicio y fin no pueden ser futuras, y el fin no puede ser
  anterior al inicio.
- Completar la instalación de una venta ya **entregada** cierra la venta
  automáticamente (`Completed`) y lo registra en auditoría.
- Una instalación completada o anulada no se puede editar ni volver a anular.

| Catálogo | Valores |
|---|---|
| Estado de instalación | `Scheduled`, `InProgress`, `Completed`, `Cancelled` |

### Equipos instalados

Equipos entregados e instalados en el cliente, con su identidad física (serie,
marca y modelo) y el seguimiento de su estado operativo. Los códigos se generan
automáticamente con el prefijo `EQP-`.

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/equipment` | `equipment.read` |
| GET | `/api/equipment/{id}` | `equipment.read` |
| GET | `/api/equipment/{id}/history` | `equipment.read` |
| POST | `/api/equipment` | `equipment.create` |
| PUT | `/api/equipment/{id}` | `equipment.update` |
| POST | `/api/equipment/{id}/status` | `equipment.change_status` |

Reglas del flujo:

- Un equipo solo se registra sobre una **instalación completada**. El cliente
  se hereda de la instalación y la fecha de instalación, si no se envía, se
  toma de la fecha de cierre de la instalación.
- El artículo debe estar activo y representa el modelo del equipo. Si no se
  envían `name`, `brand` o `model`, se heredan del artículo (`name` incluye el
  modelo cuando existe).
- El número de serie es opcional, se normaliza a mayúsculas y es **único por
  artículo**; el mismo número puede repetirse en artículos distintos.
- El equipo nace en estado `Operational` y el registro inicial queda en el
  historial con `fromStatus` nulo.
- Cada cambio de estado exige un motivo, no puede repetir el estado actual ni
  usar una fecha futura o anterior a la instalación.
- La ficha (nombre, serie, marca, modelo, ubicación, garantía y notas) se puede
  editar mientras el equipo no esté dado de baja. El fin de garantía no puede
  ser anterior a la fecha de instalación.
- `Retired` es un estado **terminal**: un equipo dado de baja no admite más
  cambios de estado ni edición de su ficha.
- El historial devuelve los cambios del más reciente al más antiguo e incluye
  el estado anterior, el nuevo, la fecha y el motivo.

| Catálogo | Valores |
|---|---|
| Estado de equipo | `Operational`, `UnderMaintenance`, `OutOfService`, `Retired` |

### Visitas técnicas

Visitas a instalaciones con inspecciones de los equipos instalados. Los códigos
se generan automáticamente con el prefijo `VIS-`.

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/visits` | `visits.read` |
| GET | `/api/visits/{id}` | `visits.read` |
| POST | `/api/visits` | `visits.create` |
| PUT | `/api/visits/{id}` | `visits.update` |
| POST | `/api/visits/{id}/inspections` | `visits.complete` |
| POST | `/api/visits/{id}/complete` | `visits.complete` |
| POST | `/api/visits/{id}/cancel` | `visits.cancel` |

Reglas del flujo:

- La visita se programa sobre una instalación de un cliente activo y con un
  trabajador responsable activo; el cliente y la instalación se heredan.
- Ciclo de vida: `Scheduled → Completed` y `Scheduled → Cancelled`.
- Una visita completada o anulada no se puede editar ni volver a completar o
  anular.
- Solo se pueden registrar inspecciones mientras la visita está `Scheduled`. El
  equipo debe pertenecer a la instalación de la visita, no puede estar `Retired`
  y solo se inspecciona **una vez por visita**.
- Completar la visita exige un resultado y registra la fecha real (por defecto,
  hoy). La fecha de la visita no puede ser futura.
- La anulación exige un motivo. Las visitas no se eliminan: conservan su
  historial de inspecciones.

| Catálogo | Valores |
|---|---|
| `purpose` | `Preventive`, `Corrective`, `Inspection`, `Other` |
| Estado de visita | `Scheduled`, `Completed`, `Cancelled` |
| `result` de inspección | `Pass`, `PassWithObservations`, `Fail` |

### Planes de mantenimiento

Programación de mantenimiento preventivo por instalación o por equipo. Los
códigos se generan automáticamente con el prefijo `MNT-`.

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/maintenance/plans` | `maintenance.read` |
| GET | `/api/maintenance/plans/{id}` | `maintenance.read` |
| POST | `/api/maintenance/plans` | `maintenance.create` |
| PUT | `/api/maintenance/plans/{id}` | `maintenance.update` |
| PATCH | `/api/maintenance/plans/{id}/status` | `maintenance.deactivate` |
| POST | `/api/maintenance/plans/{id}/work-orders` | `work_orders.create` |

Reglas del flujo:

- El plan se crea sobre una instalación de un cliente activo. Si se indica
  equipo, debe pertenecer a esa instalación y no estar dado de baja; sin equipo
  el plan cubre la instalación completa.
- `nextDueDate` es opcional y, si se omite, se usa `startDate`. No puede ser
  anterior al inicio ni posterior al fin de vigencia.
- `intervalDays` solo aplica a la frecuencia `Custom` y debe ser mayor que cero;
  en las demás frecuencias se ignora y se guarda nulo.
- La próxima fecha se **avanza automáticamente** al completar una orden de
  trabajo del plan, saltando los ciclos ya cubiertos. Si supera `endDate`, el
  plan se desactiva.
- Un plan vencido por su fecha de fin no se puede reactivar hasta actualizar su
  vigencia.
- Un plan solo admite **una orden de trabajo activa** a la vez.
- Al generar una orden desde el plan, si no se indica fecha se usa
  `nextDueDate` (o la fecha de hoy si el plan está vencido); si no se indica
  responsable se hereda el del plan. La orden es siempre preventiva y hereda
  instalación y equipo.

| Catálogo | Valores |
|---|---|
| `frequency` | `Monthly`, `Quarterly`, `Semiannual`, `Annual`, `Custom` |

### Órdenes de trabajo

Órdenes preventivas y correctivas con diagnóstico, actividades y repuestos
consumidos. Los códigos se generan automáticamente con el prefijo `OT-`.

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/work-orders` | `work_orders.read` |
| GET | `/api/work-orders/{id}` | `work_orders.read` |
| POST | `/api/work-orders` | `work_orders.create` |
| PUT | `/api/work-orders/{id}` | `work_orders.update` |
| POST | `/api/work-orders/{id}/schedule` | `work_orders.schedule` |
| POST | `/api/work-orders/{id}/start` | `work_orders.start` |
| POST | `/api/work-orders/{id}/complete` | `work_orders.complete` |
| POST | `/api/work-orders/{id}/cancel` | `work_orders.cancel` |
| POST | `/api/work-orders/{id}/parts` | `work_orders.parts` |
| DELETE | `/api/work-orders/{id}/parts/{partId}` | `work_orders.parts` |

Reglas del flujo:

- Una orden sin plan exige instalación, trabajador responsable, tipo y título.
  Una orden con plan exige que el plan esté activo y vigente, hereda
  instalación, equipo y responsable, y **debe ser preventiva**.
- Ciclo de vida: `Open → Scheduled → InProgress → Completed`, y
  `Open`/`Scheduled`/`InProgress → Cancelled`.
- Sin `scheduledDate` la orden nace `Open`; con fecha nace `Scheduled`. La fecha
  programada no puede ser anterior a la de reporte y esta no puede ser futura.
- Solo se edita una orden `Open` o `Scheduled`. El equipo de una orden
  preventiva se hereda del plan y no se puede cambiar.
- Solo se completa una orden **en curso** y se exigen diagnóstico y
  actividades. La fecha de fin no puede ser futura ni anterior al inicio.
- Al completar se valida la existencia de todos los repuestos, se descuenta el
  stock al costo promedio vigente, se generan movimientos `Exit` vinculados a la
  orden (`workOrderId`) con `reference = OT-xxxxx` y se avanza el plan asociado.
- Los repuestos se agregan mientras la orden no esté finalizada. No se admiten
  artículos inactivos ni repetidos; quitar una línea no altera el stock.
- La anulación exige motivo y solo aplica a órdenes no completadas.

| Catálogo | Valores |
|---|---|
| `type` | `Preventive`, `Corrective` |
| Estado de orden | `Open`, `Scheduled`, `InProgress`, `Completed`, `Cancelled` |

### Sistemas de refrigeración

Diseños de ingeniería asociados a proyectos, con sus componentes y su vínculo
con la instalación del cliente. Los códigos se generan automáticamente con el
prefijo `SYS-`.

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/engineering/systems` | `engineering.read` |
| GET | `/api/engineering/systems/{id}` | `engineering.read` |
| POST | `/api/engineering/systems` | `engineering.create` |
| PUT | `/api/engineering/systems/{id}` | `engineering.update` |
| PATCH | `/api/engineering/systems/{id}/status` | `engineering.approve` |
| POST | `/api/engineering/systems/{id}/components` | `engineering.update` |
| PUT | `/api/engineering/systems/{id}/components/{componentId}` | `engineering.update` |
| DELETE | `/api/engineering/systems/{id}/components/{componentId}` | `engineering.update` |

Reglas del flujo:

- El sistema pertenece a un proyecto no cancelado de un cliente activo. Si se
  indica instalación, debe pertenecer al mismo proyecto y cliente y no estar
  anulada.
- Ciclo de vida: `Draft → InDesign`, `Draft`/`InDesign → Approved`,
  `Approved → Installed` e `Installed → Retired`.
- Aprobar exige al menos un componente y registra `approvedDate`.
- Instalar exige indicar la instalación donde se montó y registra
  `installedDate`.
- Un sistema `Installed` o `Retired` conserva su ficha como histórico y no
  admite cambios.
- Los componentes solo se modifican mientras el diseño está `Draft` o
  `InDesign`. El artículo de almacén es opcional, pero si se indica debe existir
  y estar activo.
- La temperatura máxima no puede ser menor que la mínima y la capacidad debe ser
  mayor que cero.

| Catálogo | Valores |
|---|---|
| `type` | `ColdRoom`, `FreezingTunnel`, `CoolingTunnel`, `Other` |
| Estado del sistema | `Draft`, `InDesign`, `Approved`, `Installed`, `Retired` |
| Tipo de componente | `Compressor`, `Evaporator`, `Condenser`, `ExpansionValve`, `Piping`, `Control`, `Other` |

### Documentación técnica

Planos, especificaciones, memorias de cálculo, manuales, certificados e
informes asociados a proyectos, instalaciones o sistemas. Los códigos se
generan automáticamente con el prefijo `DOC-`.

| Método | Ruta | Permiso |
|---|---|---|
| GET | `/api/engineering/documents` | `technical_documents.read` |
| GET | `/api/engineering/documents/{id}` | `technical_documents.read` |
| POST | `/api/engineering/documents` | `technical_documents.create` |
| PUT | `/api/engineering/documents/{id}` | `technical_documents.update` |
| PATCH | `/api/engineering/documents/{id}/status` | `technical_documents.approve` |

Reglas del flujo:

- Todo documento debe asociarse al menos a un proyecto, una instalación o un
  sistema.
- Los destinos deben ser coherentes: un sistema pertenece a un proyecto y, si
  está instalado, a una instalación; una instalación de proyecto debe
  corresponder al proyecto indicado.
- Si se asocia un sistema, el proyecto y la instalación se heredan cuando no se
  indican.
- Solo se editan documentos en `Draft`. Un documento aprobado conserva su
  versión.
- Aprobar exige un trabajador activo y registra `approvedDate`; marcar como
  obsoleto es el estado final.
- El backend guarda los metadatos y la URL del archivo; el binario se almacena
  fuera de la API.

| Catálogo | Valores |
|---|---|
| `type` | `Blueprint`, `Specification`, `Calculation`, `Manual`, `Certificate`, `Report`, `Other` |
| Estado del documento | `Draft`, `Approved`, `Obsolete` |

### Listados

Los listados aceptan `page` (1..n), `pageSize` (máx. 100), `search`,
`isActive`, `sortBy` y `sortDesc`. La respuesta tiene la forma:

```json
{
  "items": [],
  "page": 1,
  "pageSize": 20,
  "totalItems": 0,
  "totalPages": 0
}
```

Ordenamientos admitidos:

- Usuarios: `email`, `createdAt`, `lastLoginAt`, `isActive`
- Trabajadores: `lastName` (por defecto), `documentNumber`, `createdAt`, `hireDate`
- Clientes: `name` (por defecto), `code`, `createdAt`, `isActive`
- Solicitudes: `requestedAt` (por defecto), `code`, `title`, `status`, `priority`, `createdAt`
- Cotizaciones: `createdAt` (por defecto), `code`, `version`, `status`, `total`, `validUntil`
- Contratos: `createdAt` (por defecto), `code`, `status`, `amount`, `startDate`
- Proyectos: `createdAt` (por defecto), `code`, `name`, `status`, `progress`, `startDate`
- Artículos: `name` (por defecto), `code`, `category`, `quantityOnHand`, `minimumStock`, `createdAt`
- Movimientos: `movementDate` (por defecto), `code`, `type`, `quantity`, `createdAt`
- Ventas: `createdAt` (por defecto), `code`, `saleDate`, `status`, `total`, `clientName`
- Instalaciones: `scheduledDate` (por defecto), `code`, `status`, `clientName`, `createdAt`
- Equipos: `installedDate` (por defecto), `code`, `name`, `status`, `warrantyEndDate`, `clientName`, `createdAt`
- Visitas: `scheduledDate` (por defecto), `code`, `status`, `visitDate`, `clientName`, `createdAt`
- Planes de mantenimiento: `nextDueDate` (por defecto), `code`, `name`, `frequency`, `clientName`, `createdAt`
- Órdenes de trabajo: `reportedDate` (por defecto), `code`, `status`, `priority`, `type`, `completedDate`, `scheduledDate`, `clientName`, `createdAt`
- Sistemas de refrigeración: `createdAt` (por defecto), `code`, `name`, `status`, `type`, `project`, `clientName`, `designDate`
- Documentos técnicos: `createdAt` (por defecto), `code`, `title`, `type`, `status`, `issuedDate`, `project`

Además, los listados aceptan filtros específicos:

| Recurso | Filtros |
|---|---|
| Solicitudes | `status`, `clientId`, `projectType`, `priority`, `responsibleWorkerId` |
| Cotizaciones | `status`, `projectRequestId`, `clientId` |
| Contratos | `status`, `clientId`, `quoteId` |
| Proyectos | `status`, `clientId`, `contractId`, `responsibleWorkerId` |
| Artículos | `category`, `unit`, `isActive`, `belowMinimum` |
| Movimientos | `itemId`, `type`, `projectId`, `fromDate`, `toDate` |
| Ventas | `status`, `clientId`, `projectId`, `fromDate`, `toDate` (por fecha de venta) |
| Instalaciones | `status`, `clientId`, `saleId`, `projectId`, `technicianWorkerId`, `fromDate`, `toDate` (por fecha programada) |
| Equipos | `status`, `clientId`, `installationId`, `inventoryItemId`, `underWarranty`, `fromDate`, `toDate` (por fecha de instalación) |
| Visitas | `status`, `purpose`, `clientId`, `installationId`, `responsibleWorkerId`, `fromDate`, `toDate` (por fecha programada) |
| Planes de mantenimiento | `isActive`, `frequency`, `clientId`, `installationId`, `equipmentId`, `overdue`, `dueFrom`, `dueTo` (por próxima fecha) |
| Órdenes de trabajo | `status`, `type`, `priority`, `clientId`, `installationId`, `equipmentId`, `maintenancePlanId`, `assignedWorkerId`, `overdue`, `fromDate`, `toDate` (por fecha programada) |
| Sistemas de refrigeración | `projectId`, `clientId`, `installationId`, `status`, `type`, `responsibleWorkerId` |
| Documentos técnicos | `projectId`, `installationId`, `systemId`, `type`, `status` |

En equipos, `search` cubre código, nombre, número de serie, ubicación, cliente,
instalación y artículo; `underWarranty=true` devuelve solo equipos con garantía
vigente y `false` los vencidos o sin garantía.

En visitas, `search` cubre código, cliente, instalación, motivo y responsable. En
planes cubre código, nombre, descripción, cliente, instalación y equipo; en
órdenes cubre además el plan de origen y el trabajador asignado. `overdue=true`
devuelve planes activos con la próxima fecha vencida y órdenes no finalizadas con
la fecha programada vencida. En sistemas de refrigeración, `search` cubre
código, nombre, descripción, ubicación, refrigerante, proyecto, cliente e
instalación; en documentos técnicos cubre código, título, descripción, archivo,
proyecto, instalación y sistema.

---

## 7. Base de datos

Esquema en `snake_case` generado con migraciones de EF Core:

`users`, `roles`, `permissions`, `user_roles`, `role_permissions`,
`refresh_tokens`, `workers`, `clients`, `client_addresses`, `audit_logs`,
`project_requests`, `quotes`, `quote_items`, `contracts`, `projects`,
`inventory_items`, `inventory_movements`, `sales`, `sale_items`,
`installations`, `installed_equipment`, `equipment_status_changes`,
`technical_visits`, `equipment_inspections`, `inspection_measurements`,
`maintenance_plans`, `work_orders`, `work_order_parts`, `refrigeration_systems`,
`system_components`, `technical_documents`.

### Comandos

```bash
# Aplicar migraciones
dotnet ef database update \
  --project src/ChoyERP.Infrastructure \
  --startup-project src/ChoyERP.Api

# Nueva migración
dotnet ef migrations add NombreMigracion \
  --project src/ChoyERP.Infrastructure \
  --startup-project src/ChoyERP.Api \
  --output-dir Persistence/Migrations

# Script SQL para despliegue controlado
dotnet ef migrations script --idempotent \
  --project src/ChoyERP.Infrastructure \
  --startup-project src/ChoyERP.Api \
  --output migrations.sql
```

La fábrica de diseño (`AppDbContextFactory`) permite ejecutar `dotnet ef`
sin levantar la API; usa `ConnectionStrings__Default` o la cadena local por
defecto.

El repositorio ya incluye `migrations.sql`, generado con `--idempotent`, para
que un DBA pueda revisar y aplicar el esquema en entornos controlados sin
ejecutar `dotnet ef`.

### Reglas de integridad

- Correo de usuario y nombre de rol únicos (normalizados).
- Documento de trabajador y código/RUC de cliente únicos.
- Una cuenta por trabajador (índice único en `users.worker_id`).
- Códigos de solicitud, cotización, contrato, proyecto, artículo y movimiento únicos.
- Códigos de venta (`VEN-`), instalación (`INS-`) y equipo (`EQP-`) únicos.
- Códigos de visita (`VIS-`), plan de mantenimiento (`MNT-`) y orden de trabajo
  (`OT-`) únicos.
- Códigos de sistema de refrigeración (`SYS-`) y documento técnico (`DOC-`)
  únicos.
- El sistema valida temperaturas coherentes (`min <= max`), capacidad y
  cantidades positivas, y el documento exige al menos un destino, tamaño de
  archivo no negativo, versión positiva y datos de aprobación cuando está
  aprobado.
- Una sola cotización en borrador por solicitud y una sola aceptada.
- Un solo contrato por cotización y un solo proyecto por contrato.
- Una sola instalación por venta y una sola por proyecto; el *check constraint*
  `ck_installations_origin` exige exactamente un origen (venta **o** proyecto).
- Un número de serie único por artículo (`inventory_item_id`, `serial_number`);
  el mismo serial puede existir en artículos distintos.
- La garantía de un equipo no vence antes de su instalación
  (`ck_installed_equipment_warranty`) y el historial no admite transiciones al
  mismo estado (`ck_equipment_status_changes_transition`).
- Un equipo no se inspecciona dos veces en la misma visita
  (`visit_id`, `equipment_id`) y una orden no repite el mismo artículo de
  almacén (`work_order_id`, `inventory_item_id`).
- Las cantidades de repuestos y los intervalos personalizados son mayores que
  cero, y los importes de mantenimiento no son negativos.
- Importes y cantidades validados en API y protegidos con *check constraints*
  en PostgreSQL (`quantity > 0`, avance entre 0 y 100, tasa de impuesto entre
  0 y 1, importes de venta no negativos).
- Existencia, stock mínimo y costo promedio no negativos; cada movimiento es
  coherente con su kardex (`stock_before`/`stock_after`).
- Borrado en cascada de sesiones, líneas de cotización, líneas de venta,
  movimientos de almacén, historial de estados de equipos, inspecciones y
  mediciones de visitas, repuestos de órdenes y componentes de sistemas de
  refrigeración. El cliente, la instalación y el artículo de un equipo se
  conservan con `ON DELETE RESTRICT`; el proyecto, la venta o la orden de
  trabajo asociados a un movimiento, y el proyecto, la instalación o el sistema
  asociados a un documento, también se conservan con `ON DELETE RESTRICT`. La
  instalación y el responsable de un sistema, y los trabajadores de un
  documento, usan `ON DELETE SET NULL`.
- Desactivar un trabajador con cuenta activa devuelve `409`.
- Desactivar un artículo con existencia devuelve `409`.

---

## 8. Auditoría

Se registran en `audit_logs` los eventos relevantes sin datos sensibles:

- `auth.login.succeeded`, `auth.login.failed`, `auth.login.blocked`
- `auth.refresh.reuse_detected`, `auth.logout`, `auth.password_changed`
- `users.created`, `users.updated`, `users.activated`, `users.deactivated`, `users.password_reset`
- `roles.created`, `roles.updated`, `roles.deleted`
- `workers.created`, `workers.updated`, `workers.activated`, `workers.deactivated`
- `clients.created`, `clients.updated`, `clients.activated`, `clients.deactivated`
- `clients.address_added`, `clients.address_updated`, `clients.address_deleted`
- `requests.created`, `requests.updated`, `requests.status_changed`
- `quotes.created`, `quotes.updated`, `quotes.sent`, `quotes.accepted`,
  `quotes.rejected`, `quotes.cancelled`, `quotes.expired`
- `contracts.created`, `contracts.updated`, `contracts.status_changed`,
  `contracts.completed`
- `projects.created`, `projects.updated`, `projects.progress_updated`,
  `projects.status_changed`, `projects.completed`, `projects.cancelled`
- `inventory.items.created`, `inventory.items.updated`,
  `inventory.items.activated`, `inventory.items.deactivated`
- `inventory.movements.created` (incluye tipo, artículo y existencia resultante)
- `sales.created`, `sales.updated`, `sales.confirmed`, `sales.delivered`,
  `sales.completed`, `sales.cancelled`
- `installations.created`, `installations.updated`, `installations.started`,
  `installations.completed`, `installations.cancelled`
- `equipment.created`, `equipment.updated`, `equipment.status_changed`
- `visits.created`, `visits.updated`, `visits.inspection_recorded`,
  `visits.completed`, `visits.cancelled`
- `maintenance.plans.created`, `maintenance.plans.updated`,
  `maintenance.plans.activated`, `maintenance.plans.deactivated`
- `work_orders.created`, `work_orders.updated`, `work_orders.scheduled`,
  `work_orders.started`, `work_orders.completed`, `work_orders.cancelled`
- `work_orders.part_added`, `work_orders.part_removed`
- `engineering.systems.created`, `engineering.systems.updated`,
  `engineering.systems.status_changed`, `engineering.systems.component_added`,
  `engineering.systems.component_updated`, `engineering.systems.component_removed`
- `engineering.documents.created`, `engineering.documents.updated`,
  `engineering.documents.status_changed`

Cada registro incluye usuario, correo, IP, user agent, entidad afectada y
detalle. Los intentos fallidos de login también se registran.

---

## 9. Pruebas

```bash
dotnet test
```

Cobertura actual (119 pruebas):

- Política de contraseñas, BCrypt y hash de tokens.
- Login correcto/incorrecto/cuenta desactivada.
- Rotación de refresh token y detección de reutilización.
- Reglas de usuarios: correo duplicado, autodesactivación, revocación de sesiones.
- Reglas de clientes: código automático, RUC único, direcciones primarias.
- Contrataciones: flujo completo solicitud → cotización → contrato → proyecto,
  versionado de cotizaciones, aceptación y rechazo de competidoras, vencimiento,
  inmutabilidad de cotizaciones enviadas, unicidad de contrato y proyecto,
  cancelación en cascada y validación de dirección del cliente.
- Almacén: código automático de artículos, costo promedio ponderado en
  entradas, validación de disponibilidad en salidas, ajustes por conteo
  físico, bloqueo de desactivación con existencia, movimientos sobre
  artículos inactivos o proyectos cancelados, fechas futuras, cambio de unidad
  con movimientos, filtro de stock mínimo y validaciones de entrada.
- Ventas: código automático, cálculo de importes, stock intacto en borrador,
  descuento y movimientos de salida al confirmar, rechazo por stock
  insuficiente, inmutabilidad tras confirmar, ciclo de entrega y cierre,
  bloqueo del cierre con instalación pendiente, anulación solo en borrador y
  filtros por estado, cliente y fechas.
- Instalaciones: origen exclusivo venta/proyecto, unicidad por venta y
  proyecto, herencia de nombre y ubicación, asignación de técnicos activos,
  flujo programada → en curso → completada, cierre automático de la venta
  entregada y bloqueo de edición o anulación en estados finales.
- Equipos instalados: registro solo sobre instalaciones completadas, herencia
  de cliente, fecha, nombre, marca y modelo, normalización y unicidad de serie
  por artículo, fechas de instalación y garantía, edición de la ficha,
  historial inicial y de cambios de estado, bloqueo del estado repetido y del
  estado terminal `Retired`, filtros por estado, cliente, instalación, artículo,
  garantía y fechas, y validaciones de los DTOs.
- Visitas técnicas: código automático, herencia de cliente e instalación,
  validación de cliente y responsable activos, registro de inspecciones con
  mediciones, unicidad de equipo por visita, bloqueo de equipos ajenos o dados
  de baja, cierre con fecha y resultado, anulación con motivo y filtros por
  estado, motivo, cliente y rango de fechas.
- Planes de mantenimiento: código automático, alcance por instalación o equipo,
  validación de equipo ajeno o retirado, intervalo personalizado, fechas de
  vigencia, actualización de frecuencia y alcance, activación y bloqueo de
  reactivación vencida, y filtros por vencimiento, frecuencia, equipo y rango.
- Ingeniería: código automático de sistemas, herencia de proyecto, cliente e
  instalación, validación de proyecto cancelado, cliente y responsable
  inactivos, rangos de temperatura y capacidad, transiciones de estado,
  aprobación con componentes, instalación con instalación válida, inmutabilidad
  de estados finales y alta, edición y baja de componentes.
- Documentación técnica: código automático, destinos derivados del sistema y
  coherencia entre proyecto, instalación y sistema, exigencia de al menos un
  destino, aprobación con trabajador activo, obsolescencia final, bloqueo de
  edición tras aprobar y filtros por sistema, estado y búsqueda.
- Órdenes de trabajo: creación manual y desde plan con herencia de instalación,
  equipo y responsable, reglas de plan activo/vigente y orden preventiva,
  unicidad de orden activa por plan, ciclo `Open → Scheduled → InProgress →
  Completed` y anulación, reprogramación y reasignación, edición solo en estados
  iniciales, repuestos sin duplicados, validación de stock al completar,
  descuento de existencias, movimientos de salida vinculados y avance de la
  próxima fecha del plan, y filtros por estado, tipo, vencimiento y fechas.

---

## 10. Decisiones de diseño

1. **Monolito modular con Clean Architecture.** Responde a la complejidad
   real del ERP sin el coste operativo de microservicios. La separación por
   `Features` permite extraer módulos en el futuro.
2. **JWT + refresh token rotativo.** El frontend React puede consumir la API
   desde otro origen. El refresh token es opaco, se guarda hasheado y se
   rota en cada uso; la reutilización revoca la familia completa.
3. **Autorización por permisos.** Escala mejor que comprobar roles: los
   roles agrupan permisos y el token lleva los permisos efectivos.
4. **DTOs y ProblemDetails.** El contrato HTTP no expone entidades y los
   errores son uniformes y documentados.
5. **Desactivación en lugar de borrado.** Usuarios, trabajadores, clientes y
   artículos se desactivan para conservar el historial de proyectos, equipos y
   movimientos.
6. **`snake_case` en PostgreSQL.** Esquema consistente con las convenciones
   habituales de PostgreSQL, aplicado por `EFCore.NamingConventions`.
7. **Auditoría en base de datos.** Requisito de seguridad de la
   especificación, especialmente para inventario y órdenes de trabajo.
8. **Validación con FluentValidation.** Reglas expresivas y reutilizables,
   ejecutadas por un filtro global antes de entrar al caso de uso.
9. **Kardex inmutable y costo promedio ponderado.** Cada movimiento guarda la
   existencia anterior y resultante y el costo aplicado, de modo que el
   historial no dependa del estado actual del artículo. El costo promedio se
   recalcula en cada entrada.
10. **Doble protección de la existencia.** El servicio valida disponibilidad
    antes de guardar y PostgreSQL impide existencias negativas con un *check
    constraint*, incluso ante errores de concurrencia.
11. **El stock se descuenta al confirmar la venta.** El borrador es un
    documento comercial sin efectos en almacén; confirmar es el punto de no
    retorno que descuenta el inventario y genera el kardex asociado (`saleId`).
12. **Venta confirmada inmutable.** Editar o anular una venta ya confirmada
    rompería la trazabilidad del stock y de la instalación. Las devoluciones se
    registran como entradas de almacén.
13. **Instalación con origen exclusivo.** Una instalación nace de una venta o
    de un proyecto, nunca de ambos, y se refuerza con validación en el servicio
    y un *check constraint*. Completarla cierra la venta entregada para no
    dejar ventas abiertas sin trabajo pendiente.
14. **Equipo instalado como activo trazable.** El equipo guarda una copia de su
    identidad física (nombre, serie, marca, modelo y ubicación) en lugar de
    depender del artículo de almacén, que puede cambiar de precio o
    descripción. El historial de estados es inmutable y `Retired` es terminal
    para conservar la trazabilidad de la baja.
15. **Visita e inspección como documentos separados.** La visita registra el
    motivo, el responsable y el resultado global; cada equipo inspeccionado
    guarda su propio resultado y mediciones. Un equipo solo se inspecciona una
    vez por visita y las mediciones quedan normalizadas para poder compararlas
    entre visitas.
16. **Plan de mantenimiento como programación viva.** El plan guarda la próxima
    fecha y la avanza al completar su orden de trabajo, saltando los ciclos ya
    cubiertos. Solo admite una orden activa para evitar duplicar el mismo
    mantenimiento y se desactiva automáticamente al superar su vigencia.
17. **Repuestos descontados al completar la orden.** Agregar líneas es una
    intención de consumo sin efecto en almacén; completar es el punto de no
    retorno que valida la existencia, congela el costo, genera el kardex y avanza
    el plan en una sola transacción lógica.
18. **Sistema de refrigeración como diseño trazable.** Vive en el proyecto,
    conserva sus componentes y su documentación, y solo pasa a instalado cuando
    se vincula a la instalación real. Después queda inmutable para preservar el
    diseño aprobado y su ejecución.
19. **Documento técnico con metadatos y URL.** El backend no almacena binarios:
    conserva título, tipo, versión, destinos, responsables y vigencia, y
    referencia el archivo mediante una URL. Así se puede integrar un
    almacenamiento externo sin acoplar la API.

### Simplificaciones conocidas

- El código de cliente se autogenera con el patrón `CLI-00001`. En alta
  concurrencia el índice único protege la integridad, pero puede devolver
  `409`; el cliente puede reintentar. Lo mismo aplica a `SOL-`, `COT-`, `CTR-`,
  `PRY-`, `ART-`, `MOV-`, `VEN-`, `INS-`, `EQP-`, `VIS-`, `MNT-`, `OT-`,
  `SYS-` y `DOC-`.
- Los roles del sistema no son editables desde la API; se actualizan por
  seed cuando cambia el catálogo de permisos.
- El catálogo comercial reutiliza los artículos de almacén: no hay un catálogo
  de venta separado. Cada línea congela descripción, unidad y precio, de modo
  que editar el artículo no altera ventas pasadas.
- Una venta no se elimina: la anulación solo aplica a borradores y, como el
  stock aún no se descontó, no requiere revertir inventario.
- El inventario usa costo promedio ponderado; no hay valorización por lote
  ni FIFO.
- El equipo se registra manualmente sobre una instalación completada; el stock
  ya se descontó al confirmar la venta, por lo que el registro no genera
  movimientos adicionales.
- Un equipo no se elimina: se conserva con su historial y se marca como
  `Retired` para reflejar la baja.
- Las visitas y los planes no se eliminan: se completan, anulan o desactivan
  para conservar el historial. No hay adjuntos ni firmas digitales todavía.
- Los repuestos de una orden no reservan stock: la disponibilidad se valida al
  completar, por lo que dos órdenes podrían competir por la misma existencia.
  El *check constraint* impide stock negativo y la API devuelve `409`.
- El mantenimiento preventivo no genera órdenes automáticamente por calendario;
  el plan debe generar su orden de forma explícita (desde la API o el futuro
  frontend).
- Las salidas concurrentes del mismo artículo pueden competir. El *check
  constraint* impide existencias negativas y la API devuelve `409`, pero aún
  no hay bloqueo optimista explícito (por ejemplo, `xmin`).
- Los documentos técnicos referencian un archivo por URL; no hay carga,
  descarga ni almacenamiento de binarios en el backend.
- El vínculo entre un componente y el catálogo de almacén es opcional y manual;
  no se generan componentes automáticamente a partir del inventario.
- El control de versiones documental se limita al campo `version`: una nueva
  versión es un documento nuevo y el anterior se marca como obsoleto.
- No hay endpoint de consulta de auditoría todavía (los datos ya se
  registran).

---

## 11. Siguientes fases

1. Carga y almacenamiento de archivos técnicos (S3/MinIO) con control de
   versiones y firmas.
2. Generación automática de órdenes preventivas por calendario y notificaciones.
3. Endpoint de auditoría, pruebas de integración con Testcontainers y CI/CD.
