# Prueba de JaviDesk desde otra red

Tailscale Serve presenta JaviDesk por HTTPS dentro de una red privada. La PC anfitriona mantiene Angular, API y SQL Server en Docker. Caddy escucha en el puerto interno 8081 en el loopback del contenedor web. El contenedor de Tailscale comparte esa interfaz. No se publica un puerto nuevo en Windows ni se necesita reenviar puertos en el router.

## Activar el enlace

Con la publicación LAN en marcha, usa PowerShell desde JaviDesk.

```powershell
docker compose --env-file .env.lan exec -T web caddy reload --config /etc/caddy/Caddyfile --adapter caddyfile
docker compose --env-file .env.lan -f compose.yaml -f compose.remoto.yaml up -d acceso-remoto
docker compose --env-file .env.lan -f compose.yaml -f compose.remoto.yaml logs --tail 30 acceso-remoto
```

Abre la URL de autorización que imprime el contenedor desde tu cuenta de Tailscale. Luego ejecuta:

```powershell
docker compose --env-file .env.lan -f compose.yaml -f compose.remoto.yaml exec -T acceso-remoto tailscale serve --bg http://127.0.0.1:8081
docker compose --env-file .env.lan -f compose.yaml -f compose.remoto.yaml exec -T acceso-remoto tailscale serve status
```

Si Serve solicita habilitar HTTPS en la red privada, completa ese paso en el panel de Tailscale. Comparte únicamente el equipo **javidesk-pruebas** desde la consola de Tailscale con tu amigo. Tu amigo instala Tailscale, acepta la invitación y abre la URL HTTPS que muestra Serve. El enlace remoto usa el certificado gestionado por Tailscale.

## Prueba con dos redes

En la anfitriona puedes usar el enlace HTTPS de la publicación LAN con su certificado local de confianza. El invitado usa la URL de Serve desde su PC conectada a Tailscale. Ambos enlaces llegan al mismo servicio y comparten la misma base de datos. Para abrir la URL de Serve directamente en Windows, ese Windows también debe estar conectado a Tailscale. El contenedor y el sistema anfitrión tienen conexiones de red separadas.

En la anfitriona, inicia sesión y pulsa **Obtener mi código**. En el otro equipo, introduce el código como invitado. Comprueba primero que la solicitud y el rechazo llegan. Luego realiza una segunda solicitud, selecciona una ventana de prueba y comprueba el vídeo.

El proxy transporta la web, API y señalización. El vídeo viaja por WebRTC. Docker usa STUN para intentar una conexión directa. Si las redes bloquean esa ruta, configura un servidor coturn accesible por ambos equipos con la autenticación REST habilitada. Define `JAVIDESK_TURN_URLS` y `JAVIDESK_TURN_SECRET` en `.env.lan`, y recrea el contenedor de la API. El secreto se comparte solo entre la API y coturn. Los participantes de una sesión aprobada reciben credenciales temporales. Puedes cambiar el servidor STUN con `JAVIDESK_STUN_URLS`.

Referencias oficiales [Tailscale Serve](https://tailscale.com/docs/features/tailscale-serve) y [Compartir un equipo](https://tailscale.com/docs/features/sharing).

## Enlace público de prueba

La variante `compose.publico.yaml` monta la configuración local de Caddy que protege el puerto interno 8082. Tailscale Funnel apunta a ese puerto. El navegador pide el usuario de prueba y su contraseña antes de servir la página. Luego JaviDesk usa su propio inicio de sesión y el código de emparejamiento. El visitante puede abrir el enlace público sin instalar Tailscale.

La contraseña se guarda localmente en `.env.publico`. La configuración generada en `deploy/.publico/` y la contraseña están excluidas de Git. El enlace público permite probar la web, la API y la señalización. La transmisión de vídeo entre redes todavía requiere una prueba de WebRTC.

Para cerrar el enlace público al terminar:

```powershell
docker compose --env-file .env.lan -f compose.yaml -f compose.remoto.yaml -f compose.publico.yaml exec -T acceso-remoto tailscale funnel --https=443 off
```

[Tailscale Funnel](https://tailscale.com/docs/features/tailscale-funnel)
