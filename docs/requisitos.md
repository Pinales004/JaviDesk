# JaviDesk — Requisitos v1

Proyecto: acceso remoto personalizado para desarrolladores, basado en Api-Base.
Ruta destino en la PC de Jose: C:\Users\MEPYD\Desktop\Personal
Stack: API en .NET 10 + frontend Angular + agente Windows.

## Problema
Controlar las computadoras de desarrollo propias desde cualquier lugar, con identidad, permisos y herramientas de desarrollador, sin depender de códigos temporales tipo AnyDesk.

## Alcance MVP
1. Autenticación opcional: sin cuenta se puede conectar a 1 PC; para guardar o gestionar más de una PC es obligatorio registrarse. Cuentas con JWT + refresh tokens.
2. Dispositivos: registrar PCs, código de emparejamiento, estado en línea/fuera de línea. El modo invitado permite una sola PC por sesión/navegador y no guarda historial ni dispositivos.
3. Permisos por dispositivo: ver, controlar, acceso total.
4. Sesión remota: ver pantalla en tiempo real y controlar mouse/teclado.
5. Clipboard compartido y transferencia de archivos.
6. Auditoría de sesiones.

## Fuera del MVP
- SSO universal completo (evolución posterior).
- Soporte macOS/Linux.
- Acceso desatendido sin aprobación inicial del dispositivo.
- Grabación de sesiones.

## Requisitos funcionales
- RF1: El usuario puede usar JaviDesk sin registrarse para conectarse a una PC. Si intenta agregar o guardar una segunda PC, el sistema le pide registrarse o iniciar sesión.
- RF2: El agente se instala en una PC y se empareja mediante código; con cuenta, el dispositivo queda guardado en su lista.
- RF3: El panel lista dispositivos con estado, sistema operativo y última conexión.
- RF4: El usuario inicia sesión remota solo a dispositivos propios o autorizados.
- RF5: La sesión transmite pantalla con baja latencia y permite control.
- RF6: Toda sesión queda auditada.

## Requisitos no funcionales
- Seguridad: TLS, tokens de corta duración, permisos verificados en servidor, sin contraseñas en texto plano.
- Rendimiento: video H.264/WebRTC, objetivo de latencia percibida menor a 200 ms en red local.
- Arquitectura: Clean Architecture en la API, SignalR para señalización, WebRTC para video.
- Calidad: pruebas de autenticación y permisos, logs estructurados.

## Decisiones pendientes
- Frontend: Angular (decidido 2026-12-27).
- Base de datos: SQL Server (decidido 2026-12-27).
- Cliente remoto: solo web en el MVP (decidido 2026-12-27).
- Agente: app WPF única (decidido 2026-12-27).
