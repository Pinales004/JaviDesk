---
name: arquitectura-frontend-angular
description: Guía para construir el frontend Angular de JaviDesk con buenas prácticas 2026, SOLID y estructura por módulos.
---

# Arquitectura frontend Angular — JaviDesk

Fuentes consultadas (2026-12-27): angular.dev/ai/develop-with-ai (oficial),
skill angular-architecture (Gentleman-Programming), angular-architect (Jeffallan/claude-skills).

## Reglas
- Componentes standalone, sin NgModules. Rutas con lazy loading por feature.
- Estado con signals (`signal`, `computed`, `input()`, `output()`); RxJS solo para
  flujos asíncronos/eventos (HTTP, SignalR, WebRTC), con `takeUntilDestroyed`.
- Control flow nativo `@if/@for` con `track`; nada de `*ngIf/*ngFor`.
- `inject()` en vez de inyección por constructor. OnPush en componentes.
- Estructura por feature (módulos en carpetas, igual que el backend):
  `src/app/features/auth`, `features/devices`, `features/sessions`, `features/shared`.
  Regla de alcance: usado por 1 feature va dentro de esa feature; por 2+ va a shared.
- Servicios con una responsabilidad (SRP): `auth-api`, `devices-api`, `sessions-api`,
  `signalr`, `webrtc`. Sin lógica HTTP en componentes.
- Formularios reactivos tipados; validación en cliente y servidor.
- Accesibilidad WCAG AA: foco visible, contraste, ARIA donde aplique.
- Sin secretos en el frontend; token JWT en memoria/sessionStorage según decisión,
  nunca contraseñas guardadas.
- Nombres cortos sin sufijos `.component/.service` si se usa la guía nueva de Angular;
  mantener consistencia en todo el proyecto.
