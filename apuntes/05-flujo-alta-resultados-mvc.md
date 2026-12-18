# Apunte 05 — Registrar un resultado y volver a su pestaña

**El alta tiene tres solicitudes: un GET abre el formulario, un POST valida y guarda, y otro GET vuelve a leer la pestaña desde MySQL.** El botón **+ Nuevo** conserva el contexto de la edición y la disciplina; la aplicación no necesita conocer de antemano qué posición se va a registrar.

**Punto de partida:** [Apunte 04 — De la solicitud MVC a la lectura en MySQL](04-lectura-mysql-e-inyeccion-dependencias.md). Este apunte añade la **C del CRUD** sobre la consulta que ya funcionaba. No se agregaron capas ni migraciones: las restricciones de la base ya estaban en la migración inicial.

## 1. El clic en + Nuevo abre el formulario (GET)

En [`Views/ResultadoEncuentro/Edicion.cshtml`](../demo/RankingUTyP/RankingUTyP/Views/ResultadoEncuentro/Edicion.cshtml), el botón que acompaña al título es un enlace. Razor usa `asp-action="Registrar"`, `asp-route-id` y `asp-route-disciplinaId` para generar su URL. Desde **2026 → Fútbol**, la solicitud queda así:

```text
GET /ResultadoEncuentro/Registrar/1?disciplinaId=2
```

- **`id = 1`** identifica la edición 2026. No es el año.
- **`disciplinaId = 2`** identifica Fútbol. Si todavía no se eligió una pestaña, no se envía la disciplina.
- El navegador envía identificadores, **no el ViewModel de la pantalla anterior**.

[`ResultadoEncuentroController.cs`](../demo/RankingUTyP/RankingUTyP/Controllers/ResultadoEncuentroController.cs) tiene dos acciones llamadas `Registrar`. MVC selecciona la marcada con **`[HttpGet]`** cuando se abre el enlace y la marcada con **`[HttpPost]`** cuando se envía el formulario.

El GET busca la edición usando el `DbContext`. Si no existe, devuelve `404`. Si existe, deja la edición fija y precarga la disciplina que recibió. **Los selectores muestran los catálogos completos**, no solo las pestañas que ya tienen resultados: de otra manera no se podría registrar el primer resultado de una disciplina o de una edición vacía. **Este paso no guarda nada.**

## 2. El ViewModel separa la entrada de lo que se dibuja

[`ResultadoFormularioViewModel.cs`](../demo/RankingUTyP/RankingUTyP/Models/ResultadoFormularioViewModel.cs) modela el formulario. No es la entidad de la base ni el ViewModel de consulta.

| Propiedad | Quién la aporta y para qué |
|---|---|
| `DisciplinaId` | El usuario elige una opción. El GET puede precargarla desde la pestaña. |
| `UniversidadId` | El usuario elige una universidad por ID; no envía un nombre libre. |
| `Posicion` | El usuario captura un entero positivo. No se calcula ningún ranking. |
| `Edicion` | El servidor obtiene la edición a partir del ID de la ruta. Se muestra como contexto, no se puede cambiar desde un selector. |
| `Disciplinas` y `Universidades` | El servidor carga las opciones para dibujar los selectores. |

Los tres campos editables son **`int?`**. Un valor ausente queda en `null`; es distinto de `0`. Las propiedades de presentación llevan **`[BindNever]`**: el enlace de modelos del formulario no las toma del POST. La edición persistida se decide a partir de la ruta y su consulta a la base, no de un campo oculto.

En [`Formulario.cshtml`](../demo/RankingUTyP/RankingUTyP/Views/ResultadoEncuentro/Formulario.cshtml), **`asp-for`** enlaza un control con una propiedad y **`asp-items`** aporta las opciones del selector. **`asp-validation-for`** muestra el error junto a un campo; **`asp-validation-summary="ModelOnly"`** muestra los errores generales, como un resultado duplicado.

## 3. El POST recibe la captura y vuelve a validar

El formulario usa `method="post"` y conserva el ID de la edición en su destino:

```text
POST /ResultadoEncuentro/Registrar/1

DisciplinaId=2&UniversidadId=2&Posicion=2
```

El cuerpo anterior muestra solo los datos de captura. El Form Tag Helper también genera un campo oculto con el **token antifalsificación**, que el POST verifica con `[ValidateAntiForgeryToken]`. **Eso no equivale a autenticar o autorizar al organizador**: el demo todavía no limita el alta por rol y debe usarse en un entorno de práctica.

El parámetro `[FromRoute] int id` recibe la edición. Por separado, MVC enlaza los campos enviados al `ResultadoFormularioViewModel` y registra fallos en `ModelState`.

| Qué llega | Qué ocurre |
|---|---|
| Posición vacía | `[Required]` indica que el dato es obligatorio. |
| Texto que no se puede convertir a entero | El enlace de modelos registra un error de conversión. |
| Posición cero o negativa | `[Range(1, int.MaxValue)]` rechaza el valor. El `CHECK (Posicion > 0)` de MySQL protege también la tabla. |
| Disciplina o universidad inexistente | El controlador comprueba los IDs en la base y añade un error al campo correspondiente. |

Si `ModelState.IsValid` es falso, el controlador vuelve a cargar las opciones y devuelve la misma vista. Se conservan los valores ingresados y se muestran los mensajes. **No se llama a `SaveChangesAsync()`.** La validación del navegador puede ayudar, pero no sustituye las comprobaciones del servidor.

## 4. Comprobar los duplicados antes de guardar

El controlador crea un `ResultadoEncuentro` a partir de los campos validados. Antes de guardarlo, `AgregarErrorDeDuplicadoAsync` usa `AnyAsync` para comprobar si ya existe esta combinación:

**`EdicionId + DisciplinaId + UniversidadId`**

Por ejemplo, si **UPC ya tiene posición 3 en Fútbol 2026**, no se puede registrar otro resultado para esa combinación aunque se intente guardar la posición 1. El alta muestra el error y **no modifica la fila original**. En cambio, UPC puede tener un resultado en otra disciplina o en otra edición.

El formulario, ahora compartido con la edición, también rechaza una **posición ya ocupada por otra universidad en la misma disciplina y edición**. El mismo puesto sigue permitido en disciplinas o ediciones diferentes. En edición se excluye de ambas comprobaciones el resultado que se está corrigiendo. El [índice único de MySQL, definido en el mapeo](../demo/RankingUTyP/RankingUTyP/Data/RankingUTyPDbContext.cs), protege la combinación **universidad + disciplina + edición**, incluso si dos solicitudes llegan al mismo tiempo. Si el proveedor devuelve el error MySQL **1062**, el controlador vuelve a comprobar los conflictos del formulario; si no encuentra ninguno, vuelve a lanzar la excepción. **La posición única se valida en la aplicación**: no se agregó otro índice a la base, por lo que esta última regla no queda garantizada entre escrituras concurrentes o externas.

## 5. Guardar y volver a consultar (POST → redirección → GET)

```csharp
_contexto.Resultados.Add(resultado);
await _contexto.SaveChangesAsync();

return RedirectToAction(nameof(Edicion), new
{
    id = edicion.Id,
    disciplinaId = resultado.DisciplinaId
});
```

1. **`Add`** marca la entidad como nueva en el contexto; todavía no ejecuta el `INSERT`.
2. **`SaveChangesAsync`** envía la escritura a MySQL. El `Id` del resultado lo genera la base; no forma parte del formulario.
3. **`RedirectToAction`** devuelve una redirección al navegador. Si se guardó Fútbol, el destino es `/ResultadoEncuentro/Edicion/1?disciplinaId=2`. Si se cambió la disciplina en el formulario, el destino es la que **realmente se guardó**.
4. **El navegador hace un nuevo GET.** La acción `Edicion` consulta MySQL y [la vista de edición](../demo/RankingUTyP/RankingUTyP/Views/ResultadoEncuentro/Edicion.cshtml) muestra el resultado. Al actualizar la página se repite la lectura, no el alta.

Este patrón se conoce como **Post/Redirect/Get**. Solo se redirige si el guardado tuvo éxito. Ante un error, se devuelve el formulario desde el POST para no perder la captura.

## Demostración en Visual Studio

1. Abrir **2026 → Fútbol** y hacer clic en **+ Nuevo**. Depurar el GET: `id = 1`, `disciplinaId = 2`. Verificar el título y la disciplina preseleccionada.
2. Poner un punto de interrupción en el POST. Con los datos originales de práctica, intentar **UPC → Fútbol → 2026** con otra posición: debe aparecer el aviso y seguir mostrándose **UPC — 3**.
3. Elegir una universidad que aún no tenga resultado en esa combinación. Verificar `ModelState.IsValid`, avanzar por `SaveChangesAsync()` y observar el destino de la redirección. Poner un punto de interrupción en `Edicion()` para comprobar el nuevo GET y la fila recién guardada.
4. En una base con los datos originales, abrir **2023**, que comienza vacía. Comprobar que **+ Nuevo** está disponible y que la primera captura hace aparecer la pestaña de su disciplina. Este paso inserta un dato: usar únicamente la base de práctica.

**Resumen para clase:** el GET prepara, el POST valida y guarda, MySQL protege la integridad y el GET final confirma lo que quedó escrito.

## Documentación

- [Microsoft Learn — Asistentes de etiquetas para formularios en ASP.NET Core MVC](https://learn.microsoft.com/es-es/aspnet/core/mvc/views/working-with-forms?view=aspnetcore-10.0)
- [Microsoft Learn — Validación de modelos y ModelState](https://learn.microsoft.com/es-es/aspnet/core/mvc/models/validation?view=aspnetcore-10.0)
- [Microsoft Learn — Métodos de controlador y vistas MVC](https://learn.microsoft.com/es-es/aspnet/core/tutorials/first-mvc-app/controller-methods-views?view=aspnetcore-10.0)
- [Microsoft Learn — Índices únicos y restricciones CHECK](https://learn.microsoft.com/es-es/ef/core/modeling/indexes)
- [MySQL — Referencia de errores del servidor](https://dev.mysql.com/doc/mysql-errors/8.4/en/server-error-reference.html)
