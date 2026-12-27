# JaviDesk — Contexto y avances

> Archivo de continuidad para Jose, Muse, Codex o cualquier asistente que retome el proyecto.
> Actualizar este archivo al cerrar cada sesión de trabajo: qué se hizo, qué se decidió, qué sigue y qué está bloqueado.

## Qué es JaviDesk
Acceso remoto personalizado para desarrolladores, estilo AnyDesk pero pensado para flujo de trabajo dev.
Proyecto de portafolio público de Jose Javier Pinales Alvarado (GitHub: Pinales004).

## Decisiones tomadas (2026-12-27)
- Backend: API en .NET 10 con Clean Architecture, basado en la arquitectura de Api-Base.
- Frontend: Angular, solo web en el MVP.
- Base de datos: SQL Server con EF Core 10.
- Agente en la PC destino: app WPF única (Windows primero).
- Repositorio: público, https://github.com/Pinales004/JaviDesk
- Ruta local en la PC de Jose: C:\Users\MEPYD\Desktop\Personal\JaviDesk
- Autenticación OPCIONAL:
  - Sin cuenta (invitado): puede conectarse a 1 PC con código de emparejamiento, sin guardar dispositivos ni historial.
  - Con cuenta: guarda varias PCs, permisos, historial y auditoría.
  - Si un invitado intenta agregar una segunda PC, se le pide registrarse.
  - Seguridad: la PC destino aprueba la conexión de un invitado o exige código temporal válido.

## Alcance MVP
1. Autenticación opcional (invitado 1 PC / cuenta varias PCs), JWT + refresh tokens para cuentas.
2. Dispositivos: registro, código de emparejamiento, estado en línea/fuera de línea.
3. Permisos por dispositivo: ver, controlar, acceso total.
4. Sesión remota: pantalla en tiempo real + control mouse/teclado.
5. Clipboard compartido y transferencia de archivos.
6. Auditoría de sesiones.

## Fuera del MVP
- SSO universal completo (el SSO de Jose aún no está listo; es evolución posterior).
- macOS/Linux, acceso desatendido sin aprobación inicial, grabación de sesiones.

## Arquitectura prevista
- JaviDesk.API / Application / Domain / Infrastructure (Clean Architecture).
- SignalR para señalización y comandos; WebRTC para video de baja latencia.
- Captura de pantalla: Windows Graphics Capture; video H.264.
- Diferenciadores dev (post-MVP): terminal remota, port forwarding de localhost, sincronización de carpetas de proyectos.

## Estado actual
- [x] Requisitos definidos (docs/requisitos.md).
- [x] Copia de Api-Base renombrada a JaviDesk y actualizada de .NET 8 a .NET 10
      (EF Core/JwtBearer línea 10, Swashbuckle 10.3.1, clave JWT de ejemplo reemplazada
      por marcador para User Secrets, proyecto Domain duplicado eliminado).
- [x] Repositorio público creado en GitHub (vacío al crearse).
- [x] Subir el código inicial al repositorio.
- [~] Modelo de datos iniciado: entidades User, Device, RemoteSession y enums de permisos/estado; DbSets agregados.
- [~] Autenticación: registro/login reales (PBKDF2) y token de invitado con MaxDevices=1; falta aplicar el límite al registrar dispositivos.
- [~] Dispositivos: registro con código de emparejamiento (hash SHA-256) y listado; invitado no guarda dispositivos.
- [ ] Frontend Angular: panel de dispositivos y visor remoto.
- [ ] Agente WPF: emparejamiento, captura y control.

## Reglas de arquitectura a respetar
- Skill del proyecto en `docs/SKILL.md` (arquitectura-api), con `docs/modulos.md` y `docs/PROMPT-ARQUITECTURA.md`.
- HTTP: rutas, validación de formato, identidad y traducción a respuestas; contratos DTO explícitos.
- Application: casos de uso, permisos sobre recursos y límite de transacción.
- Domain: reglas de negocio sin HTTP ni base de datos.
- Infrastructure: persistencia e integraciones; reutilizar repositorios existentes antes de crear otros.
- Common solo para tipos estables con consumidores reales; nada de Utils/Helper genéricos.
- Conservar contratos públicos, validar en servidor, no exponer secretos ni campos internos.
- Verificar con pruebas según riesgo y revisar el diff antes de entregar.

## Organización y SOLID
- Módulos divididos en carpetas por funcionalidad en cada capa: Auth/Users, Devices, Sessions.
- Domain: Users, Devices, Sessions (entidad + enums juntos). Application: Auth, Devices, Sessions.
- Infrastructure: Repositories/Auth, Repositories/Devices, Security, Persistence.
- SOLID: interfaces pequeñas junto al consumidor (ISP/DIP), servicios con una responsabilidad (SRP),
  dependencias hacia abstracciones; consultar la web ante dudas de buenas prácticas.

- El proyecto web y la API van aparte: API en repo JaviDesk, web en repo JaviDesk-Web; en la PC, carpetas Personal\JaviDesk y Personal\JaviDesk-Web.
- Regla de Jose: siempre crear en su PC la carpeta con el proyecto subido a GitHub (sincronizar cada avance en C:\Users\MEPYD\Desktop\Personal\JaviDesk).

## Notas importantes
- No subir secretos reales: JwtSettings:SecretKey va en User Secrets o variables de entorno.
- El código aún no se ha compilado tras el paso a .NET 10; verificar con `dotnet build` en la PC de Jose.
- Paquetes heredados por revisar: AutoMapper.Extensions.Microsoft.DependencyInjection 8.1.1,
  Microsoft.AspNetCore.Mvc.Versioning 5.1.0, Microsoft.AspNetCore.Http 2.3.0.

## Registro de avances
- 2026-12-27: idea refinada, requisitos cerrados, base .NET 10 preparada y repo público creado.
- 2026-12-27: código inicial subido a GitHub; entidades de dominio creadas.
- 2026-12-27: auth real por capas (AuthService, IUserRepository, Pbkdf2PasswordHasher, endpoints register/login/guest).
- 2026-12-27: servidor por ahora localhost; migración pendiente a petición de Jose, seguir avanzando en API.
- 2026-12-27: configuraciones EF por módulo (User, Device, RemoteSession) con ApplyConfigurationsFromAssembly; ejemplo eliminado.
- 2026-12-27: módulo Sessions (crear con código/dispositivo propio, aprobar/rechazar/cerrar) + hub SignalR /hubs/remote-session con JWT por query string.

- Front terminado (base): arquitectura core/shared/features/layouts, home diseño dev,
  panel de dispositivos con device-card, página de sesión con SignalR y toolbar,
  rutas lazy con public/app layout, app.config con interceptor JWT, angular.json/tsconfig.
  Repo JaviDesk-Web y carpeta Personal\JaviDesk-Web sincronizados.
- Jose trabaja a la par con Codex: revisar su PC antes de tocar archivos y adaptarse a cambios.
