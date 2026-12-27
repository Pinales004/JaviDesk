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
  - El código temporal identifica el equipo. Tanto invitados como cuentas requieren aprobación local para ver vídeo.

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
- [~] Autenticación: registro/login (PBKDF2), JWT Bearer, invitado, recuperación/cambio de contraseña, refresh rotativo y logout. Ver [contrato de autenticación](docs/Autenticacion.md).
- [~] Dispositivos: registro con código de emparejamiento (hash SHA-256) y listado; invitado no guarda dispositivos.
- [x] Angular en ../JaviDesk-Web con renovación, cierre, estados SignalR y visor WebRTC probado con vídeo sintético.
- [~] Agente WPF con WebView2, presencia, código y aprobación local. Probado el rechazo en Windows. Pendiente compartir una ventana de prueba con consentimiento. Solo visualización.
- [x] SQL Server local actualizado hasta BindSessionParticipants. Ver [plan de trabajo](docs/Plan-de-trabajo.md) y [pruebas](docs/Plan-de-pruebas.md).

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

## Notas importantes
- No subir secretos reales: JwtSettings:SecretKey va en User Secrets o variables de entorno.
- Compilación .NET 10 verificada. Ejecutar `dotnet test JaviDesk.sln` para comprobar la API con SQLite en memoria y correo simulado.
- El servidor valida los participantes en HTTP y SignalR y limita al invitado a un equipo por identidad temporal. Pedir otro JWT de invitado crea otra identidad.
- Pendientes de prueba local con Jose el envío real de Brevo y la captura positiva de una ventana. Pendientes de producto el historial conectado a datos, permisos de control y conectividad entre redes.
- Paquetes heredados por revisar: AutoMapper.Extensions.Microsoft.DependencyInjection 8.1.1,
  Microsoft.AspNetCore.Mvc.Versioning 5.1.0, Microsoft.AspNetCore.Http 2.3.0.

## Registro de avances
- 2026-12-27 (Codex) Se aplicó 20261227150552_BindSessionParticipants en localhost. Se probaron autorización, vídeo sintético y rechazo WPF. API y agente usan el puerto 7001 en desarrollo, Angular el 4200. Configurar Brevo con Configurar-Brevo.ps1 sin guardar claves en el repositorio.
- 2026-12-27 (Nena, continuando donde Codex se quedó): Application reorganizada como Dtos/Interfaces/Services divididos por módulos (Auth, Devices, Sessions). En JaviDesk-Web se agregaron rutas y páginas de Configuración e Historial, y /sesion sin ID redirige a /dispositivos. Refresh/logout en Angular ya estaban implementados por Codex. Pendientes: SMTP real, historial con datos desde API, autorización por sesión en hub, límite 1 PC invitado en servidor y agente WPF.
- 2026-12-27 (Codex, rediseño): en la carpeta hermana JaviDesk-Web se separaron las rutas de autenticación, se sustituyeron los enlaces sin destino y se corrigió la navegación del invitado a /sesion/:id. Ver JaviDesk-Web/diseno-web.md. Registro, login, cambio de contraseña, espera, conexión SignalR y cierre probados localmente. Datos temporales retirados. Pendientes SMTP, gestión de refresh en Angular, confirmación del estado desde el servidor y agente WPF. Antes de desplegar, revisar autorización por sesión en el hub y en los cambios de estado.
- 2026-12-27 (Codex): frontend probado en la carpeta hermana JaviDesk-Web con Node 24, Angular en localhost:4200 y API en https://localhost:7001. Corregido tsConfig en angular.json. Compilación, registro, login, panel vacío y rechazo de código inválido verificados. Cuenta temporal retirada. Historial vuelve al inicio. Faltan rutas para Configuración y Sesión sin ID, y prueba con agente WPF.
- 2026-12-27 (Codex): resueltos repositorios duplicados y configuración de ejemplo de EF. Swagger admite Bearer. Agregados forgot-password, reset-password y change-password. Los cambios de contraseña invalidan los JWT anteriores. Prueba de integración superada. Sin cambios en Angular.
- 2026-12-27: idea refinada, requisitos cerrados, base .NET 10 preparada y repo público creado.
- 2026-12-27: código inicial subido a GitHub; entidades de dominio creadas.
- 2026-12-27: auth real por capas (AuthService, IUserRepository, Pbkdf2PasswordHasher, endpoints register/login/guest).
- 2026-12-27: servidor por ahora localhost; migración pendiente a petición de Jose, seguir avanzando en API.
- 2026-12-27: configuraciones EF por módulo (User, Device, RemoteSession) con ApplyConfigurationsFromAssembly; ejemplo eliminado.
- 2026-12-27: módulo Sessions (crear con código/dispositivo propio, aprobar/rechazar/cerrar) + hub SignalR /hubs/remote-session con JWT por query string.
- 2026-12-27 (Codex): POST /api/auth/refresh y /logout para cuentas, sesión máxima de siete días. Migración inicial InitialCreateWithRefreshSessions generada y verificada sin aplicarla por indicación de Jose. Crea Users, Devices, RemoteSessions y RefreshSessions. Revisar si ya existen tablas antes de aplicarla. Pendiente integrar en Angular la renovación y el cierre de sesión del servidor. Dos pruebas superadas con dotnet test.
- 2026-12-27 (Codex): Jose autorizó aplicar la migración. Se creó la base JaviDesk en SQL Server local (localhost) y se aplicó 20261227142433_InitialCreateWithRefreshSessions. Se verificaron el historial de EF, las cuatro tablas de aplicación y las tres claves foráneas habilitadas.
