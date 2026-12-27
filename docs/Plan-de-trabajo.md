# JaviDesk · plan de trabajo

Objetivo de esta entrega: completar el recorrido entre una solicitud en Angular y una decisión autorizada por el equipo de destino. Mantener las rutas públicas y la separación por capas. Trabajar en JaviDesk-Web, la carpeta hermana, y en la solución JaviDesk.

| Orden | Trabajo | Criterio de salida |
|---|---|---|
| 1 | Verificar línea base, identificar permisos y riesgos, definir pruebas | Comandos reproducibles y casos positivos y negativos |
| 2 | Integrar renovación de JWT, salida y credenciales de invitado en Angular | Una renovación concurrente por cliente, sin reenvíos en bucle ni tokens a otros orígenes |
| 3 | Autorizar cada operación HTTP y SignalR, validar estados y recuperar estado al reconectar | Un tercero no puede leer, aprobar, intervenir ni cerrar. El navegador distingue señalización y aprobación |
| 4 | Preparar la recuperación de contraseña en desarrollo | Prueba local sin exponer códigos en la API ni en el repositorio |
| 5 | Implementar el agente WPF y el visor WebRTC de solo lectura | Consentimiento explícito y cierre verificable antes de permitir transmisión |
| 6 | Revisar accesibilidad, lint, compilaciones y regresiones | Resultados y limitaciones registrados en el [plan de pruebas](Plan-de-pruebas.md) |

## Entrega y reversión

El 27 de diciembre se implementaron las seis líneas de trabajo para el piloto local. La migración aditiva BindSessionParticipants ya está aplicada en JaviDesk local. Para otras bases, revisar el historial de EF y respaldar los datos antes de actualizar. Mantener las columnas nuevas durante una reversión para evitar perder la asociación de las sesiones.

1. Jose configura un remitente Brevo y prueba una ventana sin datos privados siguiendo el plan de pruebas. Registrar el resultado sin adjuntar códigos ni claves.
2. Antes de ampliar el piloto, probar desconexiones, caducidad del agente y revocación durante una transmisión. Revisar avisos NuGet, claves por entorno y exposición de tokens ante XSS.
3. Antes de probar entre equipos, parametrizar URL, certificados y orígenes autorizados y configurar STUN/TURN. Audio, control, archivos y portapapeles quedan fuera de esta entrega.

Validar primero con datos efímeros. Desplegar la API antes del cliente. Mantener la instancia en localhost durante las pruebas. Ante fallos de autorización o de consentimiento, detener las pruebas de transmisión. Para revertir, conservar los datos y restaurar versiones compatibles de la API y del cliente. No publicar en Internet hasta completar las comprobaciones pendientes.
