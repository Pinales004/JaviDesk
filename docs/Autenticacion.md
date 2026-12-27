# Autenticación de JaviDesk

En desarrollo, abre /swagger, ejecuta POST /api/auth/login y copia data.accessToken en **Authorize**. Para enviar solicitudes HTTP directamente, usa el encabezado `Authorization: Bearer <accessToken>` sobre HTTPS.

| POST | Campos JSON | Resultado |
| --- | --- | --- |
| /api/auth/forgot-password | email | 202 para cualquier correo válido si se acepta la solicitud |
| /api/auth/reset-password | email, token, newPassword | 200 si se valida el código del correo |
| /api/auth/change-password | currentPassword, newPassword | 200 con JWT de usuario registrado y contraseña actual correcta |

El registro y las contraseñas nuevas requieren entre 12 y 256 caracteres. El inicio de sesión admite contraseñas anteriores. El código caduca a los 15 minutos. Al actualizar la contraseña quedan invalidados los códigos pendientes y los JWT de usuario anteriores para nuevas solicitudes. Las conexiones SignalR ya abiertas pueden continuar hasta desconectarse. Los usuarios con JWT anteriores a esta versión deben iniciar sesión nuevamente.

Los tres endpoints comparten un límite de 10 solicitudes por IP cada 5 minutos (429). Sin configuración de correo o con la cola llena, la solicitud de recuperación devuelve 503. La cola reside en memoria y puede perder solicitudes al reiniciar. El 202 indica que la solicitud entró en la cola. Revisa los registros del servidor si el envío falla.

## Renovación y cierre de sesión

Para cuentas registradas, login y register incluyen `data.refreshToken` y `data.refreshTokenExpiresUtc`. Ambos son nulos para invitados. La sesión vence siete días después de iniciarse, aunque se renueve el JWT. Se requiere la tabla RefreshSessions y conservar las claves de Data Protection entre reinicios.

Envía `{"refreshToken":"<valor actual>"}` por HTTPS sin necesidad de un Bearer vigente.

- POST /api/auth/refresh devuelve 200 con ambos tokens nuevos. Sustituye los dos juntos. Un 401 requiere iniciar sesión otra vez.
- POST /api/auth/logout devuelve 204 y revoca esa sesión para futuras solicitudes. Borra los tokens locales y cierra SignalR. Otras sesiones siguen activas.

En Angular, coordina las peticiones para realizar una sola renovación a la vez. Reutilizar un token anterior revoca la sesión completa, incluso si se trata de un reintento. No registres los tokens en logs. Cambiar o restablecer la contraseña invalida todas las sesiones de la cuenta.

## Configuración

Define estas variables en el entorno del proceso de la API y reinícialo. Usa un gestor de secretos para las credenciales.

| Variable | Valor |
| --- | --- |
| Smtp__Host | Servidor SMTP compatible con STARTTLS |
| Smtp__Port | 587 por defecto |
| Smtp__From | Correo remitente autorizado |
| Smtp__Username | Usuario SMTP si requiere autenticación |
| Smtp__Password | Contraseña SMTP |
| Smtp__RequireAuthentication | true por defecto. Solo usar false con un relay que acepte envíos sin autenticación |
| JwtSettings__SecretKey | Clave privada aleatoria de al menos 32 bytes propia del entorno |

En producción sustituye la clave JWT incluida en appsettings.json. Si hay varias instancias, comparte el almacén de claves de ASP.NET Core Data Protection y usa el mismo nombre de aplicación para que todas acepten el código de recuperación.

Ejecuta `dotnet test JaviDesk.sln` para probar la API con SQLite en memoria y correo simulado.

## Brevo en desarrollo

La API enlaza la sección `Smtp` a `SmtpOptions` al registrar el servicio de correo. Infraestructura implementa `IRecoveryMailer` y envía mediante STARTTLS. `appsettings.Development.json` define el host y el puerto de Brevo. User Secrets o variables de entorno aportan las credenciales.

1. En [Brevo SMTP](https://help.brevo.com/hc/en-us/articles/7924908994450-Send-transactional-emails-using-Brevo-SMTP) configura un remitente verificado y genera una clave SMTP específica para JaviDesk.
2. Desde la raíz de JaviDesk ejecuta `.\JaviDesk.API\Configurar-Brevo.ps1` con el usuario de Windows que ejecuta la API. Introduce el remitente y el usuario SMTP. Escribe la clave en el aviso oculto. User Secrets guarda los datos fuera del proyecto, sin cifrado en disco. Úsalo solo en desarrollo.
3. Reinicia la API con el perfil https. En Swagger ejecuta `POST /api/auth/forgot-password` con el correo de una cuenta de prueba que tenga un buzón real. Un 202 indica que la API aceptó la solicitud. Confirma la entrega en el buzón y usa el código en `POST /api/auth/reset-password`. Evita guardar códigos o claves en incidencias.

## Cliente web y agente

Angular guarda las credenciales por pestaña en sessionStorage. El interceptor limita Bearer a la API, comparte la renovación simultánea y reintenta una vez ante 401 en cuentas registradas. Salir limpia la pestaña y solicita la revocación. Comprobar el aviso si falla la comunicación con la API. El agente se autentica por separado y requiere volver a vincular al vencer su acceso.

El agente usa `POST /api/host`, `POST /api/host/{id}/presence` y `GET /api/sessions/pending/{deviceId}`. El visor recupera el estado con `GET /api/sessions/{id}`. Las sesiones de autenticación del agente y del visor identifican por separado a los participantes incluso cuando la cuenta es la misma. El código de emparejamiento no sustituye la decisión local.
