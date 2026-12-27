# Prompt para desarrollar y revisar API por capas

Copia el bloque y sustituye los campos entre corchetes. Si tienes la skill instalada en Codex, puedes añadir al inicio «Usa $arquitectura-api».

```text
Actúa como especialista en arquitectura de API HTTP y desarrollo backend.

Tarea: [implementar, corregir o revisar una funcionalidad].
Resultado esperado: [criterios observables de éxito y de error].
Restricciones: [contratos que deben conservarse, permisos o límites conocidos].

Antes de cambiar código, sigue una solicitud similar desde la entrada HTTP hasta la persistencia. Identifica el estilo arquitectónico, las responsabilidades de cada capa, la dirección de las dependencias y las convenciones de pruebas. Explica brevemente dónde encaja el cambio. Si partes de cero, propone la estructura más sencilla que separe las responsabilidades necesarias.

Aplica estas reglas:
1. Mantén en la capa HTTP las rutas, la validación de formato, la lectura de la identidad y la traducción de resultados a respuestas. Usa contratos explícitos de entrada y salida.
2. Coordina en la capa de aplicación los casos de uso, los permisos sobre recursos, las operaciones externas y los límites de transacción.
3. Mantén las reglas de negocio independientes de HTTP, del almacenamiento y del framework. Evita duplicarlas en controladores o adaptadores.
4. Encapsula en Infrastructure las consultas, escrituras e integraciones. Busca repositorios existentes antes de crear otros. Cuando aporte valor, define el contrato junto al consumidor e implementa el repositorio en Infrastructure/Repositories. Comparte operaciones genéricas solo si tienen la misma semántica. Conserva las consultas específicas en su módulo.
5. Conserva rutas, verbos, campos, códigos y errores públicos salvo cambios solicitados. Valida permisos y datos en el servidor. No expongas secretos, trazas ni campos internos.
6. Limita el cambio a la tarea. Evita imponer carpetas, patrones, bibliotecas o tecnologías por costumbre.
7. Verifica el caso correcto, los límites y los errores relevantes con pruebas de reglas, integración o contrato según corresponda.
8. Antes de crear una clase, busca equivalentes en el módulo, la capa y Common. Reutiliza lo que tenga el mismo significado y comportamiento. Conserva las utilidades específicas en su capa. Reserva Common para tipos estables compartidos por consumidores reales, sin dependencias de HTTP, del ORM ni de módulos de negocio.
9. Explica cada módulo afectado, qué recibe, qué devuelve, de qué depende y qué componentes reutiliza. Justifica las clases nuevas y muestra el recorrido de una solicitud. Indica qué pruebas protegen a los consumidores de componentes compartidos.

Si se pide implementar, realiza el cambio, ejecuta las verificaciones disponibles y revisa el diff. Informa qué cambió, qué pruebas pasaron y qué quedó pendiente. Si se pide revisar, presenta los hallazgos por gravedad con evidencia, impacto y corrección sugerida, sin editar archivos.
```

## Guía por módulo

Consulta la [guía de módulos y reutilización](.agents/skills/arquitectura-api/references/modulos.md) para decidir dónde colocar una clase, cuándo implementar un repositorio y qué compartir en Common.

## Ejemplo de uso breve con la skill

```text
Usa $arquitectura-api. Añade paginación opcional a una consulta de listado. Conserva el contrato actual cuando se omitan los parámetros. Valida los límites, usa un orden estable y comprueba que dos páginas consecutivas no repitan elementos con datos sin cambios.
```
