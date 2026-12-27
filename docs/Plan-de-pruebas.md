# Plan de pruebas de JaviDesk

Ejecución local del 27 de diciembre de 2026. El objetivo del piloto es que una persona pueda ver vídeo únicamente después de que el equipo de destino lo permita. Usar cuentas desechables y una ventana vacía. No registrar contraseñas, tokens, códigos ni imágenes privadas.

## Preparación

En Windows se necesitan SQL Server local, .NET SDK 10, WebView2 Runtime, Node 24, npm y un certificado de desarrollo HTTPS de confianza. La base JaviDesk del equipo ya incluye InitialCreateWithRefreshSessions y BindSessionParticipants. En otras instalaciones comprobar la conexión y las migraciones antes de iniciar.

Desde la raíz del backend ejecutar en PowerShell cada bloque por separado. La primera compilación del agente instala sus dependencias web si faltan.

```powershell
dotnet build JaviDesk.sln -c Release
dotnet test JaviDesk.Tests -c Release --no-build
dotnet run --project JaviDesk.API --launch-profile https --urls https://localhost:7001
```

```powershell
Set-Location ../JaviDesk-Web
npm ci
npm run lint
npm test
npm run build
npm start
```

```powershell
dotnet run --project JaviDesk.Agent
```

Para repetir el ensayo sin escritorio, cerrar el agente y ejecutar `node JaviDesk.Agent/tests/synthetic-host.cjs`. Abrir http://127.0.0.1:4317 y confirmar el rótulo de prueba sintética. Este servidor local sustituye la captura por un lienzo animado y bloquea la captura real. Cerrar con Ctrl+C al terminar.

## Casos y resultados

| Caso | Acción y resultado esperado | Resultado |
|---|---|---|
| 01 · Compilación | Compilar Debug y Release, ejecutar lint y producción Angular. Cero errores. | Superado. 34 avisos .NET contando repeticiones. |
| 02 · Cuenta | Ejecutar pruebas de autenticación, recuperación simulada, cambio de clave, renovación y revocación. La credencial anterior deja de dar acceso. | Superado dentro de las 3 pruebas de integración .NET con SQLite. |
| 03 · Navegador | Renovar en paralelo, provocar 401 tardíos, cambiar de cuenta y salir durante la renovación. Sin reenvío a otra identidad ni a dominios externos. Descartar invitados vencidos. | Superado. 5 pruebas de autenticación y 22 de contraste, 27 en total. |
| 04 · Participantes | Solicitar como invitado y cuenta. Intentar acceso desde otra sesión, incluso de la misma cuenta. Comprobar denegación HTTP y SignalR, límite de un equipo por identidad invitada y señalización tras aprobación. | Superado en integración. |
| 05 · Denegación nativa | Registrar en Angular y vincular el mismo usuario en WPF. En Mis dispositivos pulsar Conectar. Comparar referencias. Pulsar Aprobar y elegir ventana y cancelar el aviso con Escape. El visor debe seguir esperando. Pulsar Rechazar. | Superado. Angular indicó solicitud rechazada. Se revocaron ambos accesos al salir y se retiraron los datos de prueba. |
| 06 · Vídeo | Vincular el emisor sintético, solicitar desde Angular, aprobar y verificar movimiento. Detener desde el emisor. Repetir con invitado y rechazar. | Superado. WebRTC reprodujo 640 × 360 con tiempo de vídeo en avance. Cierre y rechazo reflejados en el visor. |
| 07 · Captura real | Con consentimiento local, repetir 05, aceptar y seleccionar solo una ventana de prueba vacía. Mover texto ficticio, comprobar vídeo sin audio ni control. Detener y comprobar que desaparece el indicador de captura. | Pendiente con el usuario. |
| 08 · Correo | Seguir [Autenticación](Autenticacion.md). Solicitar recuperación de una cuenta de prueba autorizada. Verificar entrega, cambio, rechazo de reutilización y caducidad a los 15 minutos. | Conexión a Brevo por 587 y STARTTLS comprobados. Faltan credenciales y entrega real. |
| 09 · Interrupciones | Cortar la red del emisor, cerrar el visor y revocar durante una sesión por separado. Verificar cese del vídeo y ausencia de reanudación sin consentimiento. Comprobar expiración del código a los 10 minutos y de la solicitud a los 5. | Pendiente de ensayo completo. |
| 10 · Accesibilidad | Recorrer con teclado y lector de pantalla hasta rechazo y cierre. Revisar foco, anuncios, zoom al 200 % y ancho de 320 px. | Lint y contraste automatizados superados. Falta revisión completa con lector. |

## Criterios de aceptación

Bloquear la publicación si hay vídeo previo al consentimiento, acceso de terceros, captura que continúa al detener o filtración de secretos. Ante un fallo detener la captura, cerrar el agente, revocar accesos y documentar pasos, versión y resultado sin datos sensibles. Repetir los casos afectados y toda la batería automática tras cada corrección.

El piloto sigue en localhost. Antes de publicar, resolver los avisos NU1902 y NU1903 de AutoMapper, Microsoft.AspNetCore.WebUtilities, System.Security.Cryptography.Pkcs y System.Security.Cryptography.Xml, sustituir la clave JWT de desarrollo, probar la revocación en canales abiertos y validar la conectividad entre redes. El éxito del ensayo sintético no valida el selector de Windows ni el funcionamiento detrás de NAT.
