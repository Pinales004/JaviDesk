---
name: arquitectura-api
description: Aplica esta guía al diseñar, implementar, corregir o revisar API HTTP con separación por capas. Úsala para decidir dónde ubicar lógica, conservar contratos, revisar dependencias y verificar seguridad, persistencia y pruebas en cualquier lenguaje o framework.
---

# Arquitectura de API por capas

## Reconocer la arquitectura

Sigue un caso de uso parecido desde la ruta hasta sus pruebas. Identifica quién recibe la solicitud, quién toma decisiones, quién accede a datos y cómo vuelven los errores. Revisa los puntos de composición y las dependencias reales entre módulos. Los nombres de carpetas por sí solos no demuestran la arquitectura.

Usa las responsabilidades siguientes como mapa. Pueden convivir en un módulo o distribuirse por funcionalidad. Respeta la organización existente y evita crear una clase, interfaz o proyecto por cada fila.

| Responsabilidad | Qué le corresponde | Qué comprobar |
| --- | --- | --- |
| Transporte HTTP | Enlazar parámetros, validar formato y traducir resultados a HTTP | El contrato público y los campos permitidos son explícitos |
| Aplicación | Coordinar casos de uso, comprobar acceso al recurso y definir la unidad de trabajo | El mismo caso de uso mantiene sus permisos desde otro punto de entrada |
| Dominio | Expresar invariantes, cálculos y transiciones de estado | Las reglas pueden probarse sin servidor HTTP ni base de datos |
| Infraestructura | Implementar persistencia, transacciones e integraciones | Los detalles del proveedor quedan encapsulados |
| Composición | Configurar dependencias y su ciclo de vida | La configuración se obtiene del entorno adecuado y evita secretos en código |

En una arquitectura con puertos y adaptadores, define los contratos de salida junto al código que los necesita e implementa los adaptadores en infraestructura. En una arquitectura por capas tradicional, conserva las dependencias permitidas entre capas. Evita ciclos y migraciones arquitectónicas ajenas a la tarea.

## Seleccionar componentes reutilizables

Al diseñar o explicar módulos, crear repositorios o cambiar clases compartidas, consulta [Módulos y reutilización](references/modulos.md).

1. Busca implementaciones equivalentes en el módulo, en su capa y en Common. Comprueba sus consumidores, contratos y pruebas antes de ampliar una abstracción.
2. Cuando se necesite un repositorio, reutiliza el contrato adecuado o define las operaciones mínimas junto al consumidor según la arquitectura. Ubica su implementación en Infrastructure/Repositories o el equivalente existente. Mantén el ORM y las consultas técnicas dentro de infraestructura.
3. Comparte una implementación genérica solo si coinciden las reglas de acceso, eliminación, seguimiento y persistencia. Conserva las consultas específicas en su módulo. Evita envolver el ORM por rutina.
4. Distingue las utilidades de una capa de los tipos compartidos entre capas. Reserva Common para conceptos estables con consumidores reales y dependencias compatibles. Evita convertirlo en un contenedor de reglas de negocio o detalles técnicos.
5. Al explicar la solución, describe la entrada, salida, dependencias y componentes reutilizados de cada módulo afectado. Justifica las clases nuevas y verifica el impacto en los demás consumidores.

## Decidir dónde validar

Por ejemplo, para cambiar el estado de un recurso, verifica en la entrada que el valor tenga el formato esperado. En aplicación comprueba que el actor pueda modificar ese recurso. En dominio valida que la transición esté permitida. Al guardar, detecta si otra operación cambió la versión leída. Traduce cada fallo al contrato HTTP existente.

## Implementar según el riesgo

- **Contrato HTTP.** Comprueba ruta, verbo, parámetros, campos opcionales, valores nulos, códigos, errores y consumidores. Conserva la compatibilidad salvo indicación explícita. Actualiza la especificación de la API si existe y cambia el contrato.
- **Seguridad.** Obtén la identidad de una fuente confiable. Verifica permisos sobre la operación y el recurso. Limita los campos editables y visibles. Evita registrar credenciales, datos sensibles o cuerpos completos sin necesidad.
- **Lecturas.** Filtra y proyecta en el origen. Para listados grandes, aplica límites y un orden estable cuando el contrato lo permita. Evita una consulta adicional por cada fila.
- **Escrituras.** Agrupa cambios que deban confirmarse juntos. Protege las invariantes frente a escrituras concurrentes. Si una solicitud puede repetirse, evalúa el efecto de reintentar antes de habilitar reintentos.
- **Errores.** Distingue fallos esperados de errores inesperados. Centraliza su traducción cuando exista un mecanismo común. Devuelve mensajes seguros y conserva información de diagnóstico interna.
- **Esquema.** Si cambian datos persistidos, revisa compatibilidad, migración de datos existentes y recuperación ante fallos. Evita operaciones destructivas fuera del alcance solicitado.

## Verificar y entregar

1. Prueba las reglas con casos válidos, inválidos y valores límite. Para cambios de permisos incluye un intento de acceso a un recurso ajeno cuando corresponda.
2. Prueba la integración cuando cambien consultas, restricciones, transacciones o adaptadores. Para cambios HTTP comprueba el código, las cabeceras relevantes, el cuerpo y la ausencia de campos privados.
3. Descubre los comandos de compilación, análisis y pruebas en la documentación, scripts o integración continua. Ejecuta los pertinentes e informa de cualquier impedimento.
4. Revisa el diff. Resume el comportamiento, las decisiones y los resultados observados. Si la tarea es solo de revisión, entrega hallazgos con ubicación, gravedad, impacto y propuesta de corrección sin modificar archivos.
