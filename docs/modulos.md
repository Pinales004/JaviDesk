# Módulos y reutilización en una API por capas

Una capa agrupa responsabilidades técnicas. Un módulo funcional agrupa una capacidad del negocio, como Reservas. Una reserva puede tener un endpoint en API, un caso de uso en Application, reglas en Domain y un repositorio en Infrastructure. Los nombres siguientes son orientativos y también funcionan si las carpetas se organizan primero por funcionalidad.

## 1. API o presentación

Recibe solicitudes HTTP y devuelve respuestas públicas. Depende de los casos de uso de Application. Un controlador convierte la entrada en una solicitud de aplicación y traduce el resultado al contrato HTTP.

- **Controllers o Endpoints** definen rutas, verbos y parámetros. Evita consultar la base de datos desde el controlador.
- **Contracts** contiene DTO de entrada y salida. Declara explícitamente qué campos puede enviar o ver el cliente. Dos operaciones pueden necesitar DTO distintos aunque hoy coincidan sus campos.
- **Middleware y filtros** centralizan tareas comunes de HTTP, como identificar solicitudes y traducir errores. Reutiliza un traductor de errores antes de repetir la misma lógica en cada endpoint.

## 2. Application o aplicación

Recibe una intención como `CancelarReserva` y devuelve un resultado que puede usar cualquier adaptador. Depende de Domain y, cuando se usa inversión de dependencias, de contratos que infraestructura implementa.

- **Casos de uso o servicios** coordinan permisos, carga de datos, ejecución de reglas y confirmación de cambios. Mantén el límite de la transacción en el caso de uso.
- **Interfaces o puertos** expresan capacidades necesarias, como `IRepositorioReservas` o `IReloj`. Define solo las operaciones que necesita el consumidor. Si la arquitectura ya ubica los contratos de agregados en Domain, conserva esa convención.
- **Validadores y mapeadores** pueden compartirse entre casos de uso cuando aplican exactamente la misma política. Por ejemplo, dos listados pueden reutilizar los límites de paginación si admiten el mismo rango.

## 3. Domain o dominio

Recibe valores y operaciones de negocio. Devuelve estados válidos o errores de negocio sin depender de HTTP ni de la base de datos.

- **Entidades y agregados** protegen los cambios de estado. `Reserva.Cancelar(ahora)` puede rechazar la cancelación de una reserva ya iniciada.
- **Objetos de valor** reúnen datos y reglas que deben cumplirse juntos. `Intervalo` puede impedir que el fin sea anterior al inicio.
- **Políticas y servicios de dominio** expresan decisiones que involucran varias entidades. Comparte una política entre casos de uso cuando represente la misma regla empresarial.

Aunque tres endpoints utilicen la regla de cancelación, su dueño sigue siendo Reservas. Mantenerla en Domain evita que Common dependa del negocio.

## 4. Infrastructure o infraestructura

Recibe solicitudes de persistencia o integración y las ejecuta mediante una tecnología concreta. Aquí viven el acceso a datos, los mapeos del ORM, las migraciones, los repositorios concretos y los clientes de servicios externos.

### Cuándo utilizar un repositorio

| Situación | Decisión recomendada |
|---|---|
| Ya existe una operación con los mismos permisos, filtros y comportamiento | Reutiliza el repositorio y sus pruebas |
| Varios casos necesitan cargar y guardar el mismo agregado | Centraliza esa persistencia en un repositorio específico |
| Varios repositorios repiten una operación técnica idéntica | Extrae una función interna o un componente genérico pequeño |
| Un informe solo necesita tres campos de varias tablas | Considera una consulta de lectura que proyecte esos campos directamente |
| El ORM ya cubre una operación simple y la arquitectura permite usarlo en ese punto | Evita añadir un envoltorio que solo reproduzca sus métodos |

### Ejemplo de contrato e implementación en pseudocódigo

```text
Application/Interfaces/IRepositorioReservas
    ObtenerPorId(id, organizacionId) -> Reserva opcional
    Guardar(reserva, versionEsperada) -> Guardada o Conflicto

Infrastructure/Repositories/RepositorioReservas
    ObtenerPorId(id, organizacionId)
        buscar por id y organización en el almacenamiento
        convertir el registro en una Reserva si existe

    Guardar(reserva, versionEsperada)
        actualizar por id, organización y versión esperada en una sola operación
        incrementar la versión dentro de la misma actualización
        devolver Conflicto si ninguna fila coincide, o Guardada si se actualizó
```

La organización procede de la identidad verificada. La aplicación comprueba el permiso para cancelar y el repositorio limita la consulta a esa organización. Si el contrato distingue entre eliminación y conflicto de versión, adapta el resultado a esa distinción.

**Repositorio genérico.** Antes de crear `RepositorioBase<T>`, comprueba si todos sus consumidores comparten las mismas reglas de visibilidad, borrado lógico y seguimiento. Si solo comparten la paginación, extrae `AplicarPaginacion` dentro de Infrastructure. Mantén `BuscarReservasSolapadas` en el repositorio específico. Evita exponer consultas del ORM fuera de la capa.

**Unidad de trabajo.** Si un caso modifica varios repositorios de la misma base de datos, usa una transacción común cuando las escrituras deban ser atómicas. Aprovecha la unidad de trabajo existente del ORM si cubre esa necesidad. Evita que cada repositorio confirme por separado.

## 5. Common o componentes compartidos

Common es opcional. Para decidir dónde vive una clase, identifica quién la utiliza, qué significa y qué dependencias necesita. Elige el ámbito más pequeño que sirva a todos sus consumidores.

| Componente | Ubicación posible | Motivo |
|---|---|---|
| `Pagina<T>` con elementos, número, tamaño y total | `Common/Pagination` | Varios módulos comparten el mismo contrato de paginación y cálculo del total |
| `Resultado<T>` y `Error` con código y mensaje | `Application/Common` o `Common/Results` | Permiten expresar resultados compartidos sin códigos HTTP ni excepciones del proveedor |
| `TraductorErroresHttp` | `API/Common` | Conoce los códigos y formatos de respuesta HTTP |
| `AplicarPaginacion` sobre consultas del ORM | `Infrastructure/Common` | Depende de una tecnología de persistencia |
| `PoliticaCancelacion` | `Domain/Reservas` | Expresa una regla de un módulo concreto |
| `ConstructorReservaPrueba` | `Tests/Support` | Solo sirve para preparar escenarios de prueba |

Antes de promover una clase a Common, confirma que los consumidores comparten significado, restricciones y motivos de cambio. Si una lista usa cursores y otra usa números de página, conserva contratos separados. Mantén el Common general libre de referencias a las capas consumidoras. Evita clases ambiguas como `Utils` o `Helper` con funciones inconexas.

## 6. Composición y configuración

El punto de arranque recibe la configuración y conecta las implementaciones. Por ejemplo, registra `RepositorioReservas` como implementación de `IRepositorioReservas`. Agrupa registros repetidos por módulo si simplifica el arranque. Comprueba que el ciclo de vida del repositorio sea compatible con la conexión y la transacción.

## 7. Pruebas

| Alcance | Comprobación de ejemplo |
|---|---|
| Domain | Una reserva iniciada rechaza la cancelación, incluso en el instante límite |
| Application | Un actor sin permisos no ejecuta la escritura |
| Infrastructure | Una consulta no devuelve reservas de otra organización y dos escrituras con la misma versión no pueden ganar ambas |
| API | La respuesta de conflicto conserva el formato público y omite detalles internos |
| Common | La paginación conserva el total al devolver una última página incompleta. Los módulos consumidores mantienen su contrato |

## Recorrido completo de una cancelación

1. API valida el identificador y obtiene la identidad autenticada.
2. Application comprueba los permisos y pide la reserva al repositorio dentro de la organización autorizada.
3. Infrastructure recupera la reserva y su versión. Si no existe, Application termina con el resultado correspondiente.
4. Application comprueba el acceso al recurso y entrega la hora actual a Domain. La reserva decide si puede cancelarse.
5. Si la regla se cumple, Infrastructure guarda el cambio con la versión esperada. Application coordina la confirmación y devuelve el resultado.
6. API traduce el resultado al contrato HTTP. Si ya existe un traductor común de errores, lo reutiliza.

Common puede aportar tipos a varios pasos. No es una etapa obligatoria del flujo.
