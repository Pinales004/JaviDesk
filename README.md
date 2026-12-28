# JaviDesk — API

Acceso remoto personalizado para desarrolladores, estilo AnyDesk pero pensado para el flujo de trabajo dev. Proyecto de portafolio público de Jose Javier Pinales Alvarado.

Frontend: [JaviDesk-Web](https://github.com/Pinales004/JaviDesk-Web)

## Stack

- .NET 10, ASP.NET Core, Clean Architecture
- SQL Server + EF Core 10
- JWT Bearer + refresh tokens rotativos
- SignalR para señalización de sesiones; WebRTC para video de baja latencia

## Arquitectura

```text
JaviDesk.API            Controllers por módulo, hub SignalR, seguridad HTTP
JaviDesk.Application    Dtos/ Interfaces/ Services/ divididos por módulos
                        (Auth, Devices, Sessions)
JaviDesk.Domain         Users, Devices, Sessions
JaviDesk.Infrastructure Repositories por módulo, Security, Persistence (EF Core)
JaviDesk.Tests          Pruebas de integración
```

Reglas: módulos siempre en carpetas, buenas prácticas y SOLID. Detalle en `docs/SKILL.md`, `docs/modulos.md` y `CONTEXTO_Y_AVANCES.md`.

## Funcionalidades

- Autenticación opcional: invitado se conecta a 1 PC con código de emparejamiento; con cuenta guarda varias PCs, permisos e historial.
- Registro/login con PBKDF2, recuperación y cambio de contraseña, refresh rotativo y logout.
- Dispositivos con código de emparejamiento (hash SHA-256 en base de datos).
- Sesiones remotas: crear, aprobar, rechazar y cerrar; hub SignalR `/hubs/remote-session`.

## Ejecutar localmente

Requiere .NET 10 SDK y SQL Server local.

```powershell
dotnet build
dotnet ef database update --project JaviDesk.Infrastructure --startup-project JaviDesk.API
dotnet run --project JaviDesk.API
dotnet test JaviDesk.sln
```

El perfil `https` sirve [Swagger UI](https://localhost:7049/swagger/) al ejecutar `dotnet run --project JaviDesk.API --launch-profile https`. La clave JWT va en User Secrets o variables de entorno, nunca en el repositorio.

La [publicación con Docker](docs/Publicacion-LAN.md) incluye Swagger UI en `/swagger/` y el documento OpenAPI en `/swagger/v1/swagger.json`, bajo el mismo dominio de JaviDesk. Para probar operaciones autenticadas, inicia sesión y pega el `accessToken` en **Authorize**.

En otros despliegues de producción, activa Swagger con la variable de entorno `Swagger__Enabled=true`.

## Pendientes

- Agente WPF (emparejamiento, captura y control)
- Autorización por sesión en el hub y límite de 1 PC por invitado en el servidor
- SMTP real para recuperación de contraseña
