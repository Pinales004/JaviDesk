# JaviDesk

Acceso remoto personalizado para desarrolladores.

Backend basado en la arquitectura de Api-Base, actualizado a .NET 10 con Clean Architecture:
`JaviDesk.API`, `JaviDesk.Application`, `JaviDesk.Domain` y `JaviDesk.Infrastructure`.

- Base de datos: SQL Server (EF Core 10)
- Autenticación opcional: invitado = 1 PC; cuenta = varias PCs guardadas
- Frontend planificado: Angular (solo web en el MVP)
- Agente planificado: WPF

Ver `docs/requisitos.md`.

> Antes de ejecutar, define `JwtSettings:SecretKey` en User Secrets o variables de entorno. No subas secretos reales al repositorio.
