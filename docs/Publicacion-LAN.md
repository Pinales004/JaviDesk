# JaviDesk en dos PC con Docker

Esta publicación usa Docker Desktop en modo de contenedores Linux y las carpetas hermanas JaviDesk y JaviDesk-Web. Caddy sirve Angular y reenvía las solicitudes de la API y SignalR por el mismo enlace HTTPS. SQL Server y la API se comunican dentro de la red de Docker. Solo Caddy publica un puerto en la dirección LAN indicada.

## Arranque

Desde la raíz de JaviDesk, ejecuta en PowerShell con la IP IPv4 de tu adaptador Wi-Fi o Ethernet:

```powershell
.\Iniciar-JaviDesk-LAN.ps1 -LanIp 10.0.0.15
docker compose --env-file .env.lan ps
```

La base de datos de Docker es independiente de la base de desarrollo y recibe sus migraciones al iniciar. Registra una cuenta de prueba en esta publicación. El archivo local `.env.lan` conserva las claves de la publicación y queda excluido de Git.

## HTTPS y prueba

Caddy crea una autoridad de certificación local. Exporta solo su certificado público y comparte su huella por un canal de confianza con la persona que hará la prueba. Cada equipo puede importar el certificado en el almacén de confianza que utiliza su navegador. Retira esa confianza al terminar el piloto. [HTTPS local de Caddy](https://caddyserver.com/docs/automatic-https#local-https).

```powershell
docker compose --env-file .env.lan cp web:/data/caddy/pki/authorities/local/root.crt ./javidesk-lan-root.crt
Get-FileHash -Algorithm SHA256 ./javidesk-lan-root.crt
```

1. Abre `https://10.0.0.15:8443/` en ambas PC usando la dirección de tu equipo. Si la segunda PC no llega al enlace, comprueba que esté en la misma LAN y que la red permita comunicación entre clientes. Cualquier regla de Firewall para TCP 8443 debe limitarse a la red privada de la prueba.
2. En la PC que compartirá pantalla, inicia sesión, abre **Mis dispositivos** y pulsa **Obtener mi código**.
3. En la otra PC, usa la portada e introduce el código como invitado. La PC que comparte debe aprobar y elegir una ventana de prueba.
4. Comprueba que el vídeo cambia, que se detiene al pulsar **Dejar de compartir** y que una solicitud rechazada nunca muestra vídeo.

La IP privada solo sirve en redes que puedan enrutar hacia ella. Para una prueba por Internet hace falta una solución aparte de acceso y conectividad WebRTC.

## Detener la publicación

```powershell
docker compose --env-file .env.lan down
```

Los volúmenes preservan las cuentas, las claves de la aplicación y el certificado local entre arranques.
