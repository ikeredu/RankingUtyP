# Apunte 06 — Editar y eliminar resultados sin perder el contexto de la edición

**Editar y eliminar actúan sobre el `Id` del resultado, no sobre el año, el número de posición ni el ID de la edición.** El controlador recupera el registro desde MySQL, aplica el cambio y redirige a la consulta. **La posición solo puede aparecer una vez dentro de la misma edición y disciplina**, tanto en el alta como en la edición.

**Punto de partida:** [04 — CRUD de resultados](../demo/puntos%20de%20partida/04-rankingutyp-crud-resultados.zip). Este apunte continúa el [Apunte 05 — Registrar un resultado y volver a su pestaña](05-flujo-alta-resultados-mvc.md). No cubre administración de catálogos ni cambios al esquema.

## 1. Cada fila apunta a un resultado concreto

En la [vista de edición](../demo/RankingUTyP/RankingUTyP/Views/ResultadoEncuentro/Edicion.cshtml), la primera columna muestra dos acciones por fila. Para poder generar los destinos, el controlador proyecta el `Id` del resultado al [`PosicionEncuentroViewModel`](../demo/RankingUTyP/RankingUTyP/Models/PosicionEncuentroViewModel.cs), junto con el nombre de la universidad y la posición.

| Acción | Qué genera Razor | Ejemplo con el resultado `3` |
|---|---|---|
| **Lápiz** | Un enlace a `Editar` con `asp-route-id="@posicion.Id"`. | `GET /ResultadoEncuentro/Editar/3` |
| **Papelera** | Un formulario por fila con `asp-action="Eliminar"`, el ID de ruta y `method="post"`. | `POST /ResultadoEncuentro/Eliminar/3` |

En los datos de prueba, el resultado `3` corresponde a **UPC, Fútbol, 2026, posición 3**. La coincidencia entre el ID y la posición es casual. **Si se corrige la posición a 1, el resultado sigue teniendo el ID 3.** Para los ejercicios de escritura se recomienda crear un resultado ficticio nuevo, no borrar los datos base.

## 2. Editar: abrir el formulario y recuperar el registro

En el [controlador](../demo/RankingUTyP/RankingUTyP/Controllers/ResultadoEncuentroController.cs), conviven dos acciones `Editar`:

1. **GET:** `FindAsync(id)` recupera el resultado. Si no existe, devuelve `404`. Carga la edición a la que pertenece y prepara el formulario con la disciplina, universidad y posición actuales.
2. **POST:** busca otra vez el resultado usando el `id` **de la ruta**. La edición se toma del registro encontrado en MySQL, no de un campo enviado por el navegador. La edición permanece fija; la disciplina, la universidad y la posición sí se pueden corregir.

Alta y edición reutilizan [`ResultadoFormularioViewModel`](../demo/RankingUTyP/RankingUTyP/Models/ResultadoFormularioViewModel.cs) y [`Formulario.cshtml`](../demo/RankingUTyP/RankingUTyP/Views/ResultadoEncuentro/Formulario.cshtml). Si el servidor llena `ResultadoId`, la vista muestra **Editar resultado** y publica en `Editar`; si no, muestra **Registrar resultado** y publica en `Registrar`. La edición, el identificador del resultado y las listas de opciones son datos que prepara el servidor, no campos editables.

El POST revisa `ModelState` y los catálogos. Si hay un error, vuelve al mismo formulario con los valores ingresados y sus mensajes. Si todo es válido, actualiza las propiedades de la [entidad que EF Core está siguiendo](../demo/RankingUTyP/RankingUTyP/Models/Entidades/ResultadoEncuentro.cs) y llama a `SaveChangesAsync()`. **No se crea una segunda fila con `Add`.** Después redirige a la edición y a la disciplina **realmente guardada**.

## 3. Dos reglas de duplicados, no una sola

La posición es obligatoria y debe ser un entero mayor que cero. En alta y edición también se comparte la comprobación de duplicados:

| Pregunta | Combinación que se comprueba |
|---|---|
| ¿Esta universidad ya tiene resultado en esta disciplina? | `EdicionId + DisciplinaId + UniversidadId` |
| ¿Otra universidad ya ocupa esta posición? | `EdicionId + DisciplinaId + Posicion` |

Primero se limita la consulta a **la edición y disciplina del formulario**. Después se comprueban universidad y posición mediante `AnyAsync`. Al editar se excluye el registro actual:

```csharp
if (modelo.ResultadoId is int id)
{
    resultadosDisciplina = resultadosDisciplina.Where(registro => registro.Id != id);
}
```

Sin esa exclusión, guardar sin cambiar la posición marcaría **el propio registro** como un duplicado.

- Si **UPC** ya tiene posición **3** en **Fútbol 2026**, no se puede dar esa misma posición a **UT** en esa disciplina.
- Si se edita el resultado de **UPC** y se conserva su **3**, sí se permite.
- Que una universidad tenga posición **3** en **Fútbol 2026** no impide un **3** en **Baile de Salón 2026** o **Fútbol 2025**.

**Límite actual:** la regla nueva se comprueba en la aplicación. En el [`DbContext`](../demo/RankingUTyP/RankingUTyP/Data/RankingUTyPDbContext.cs), MySQL ya tiene un índice único para **edición + disciplina + universidad** y un `CHECK` para posiciones positivas. **No hay un índice único sobre la posición**, así que dos escrituras concurrentes o una inserción directa pueden saltarse esa validación. No se generó una migración nueva para este bloque.

## 4. Eliminar: un POST directo y una nueva consulta

La papelera **no abre una confirmación ni ejecuta reglas de negocio adicionales**. Envía el ID de esa fila a la acción `Eliminar`, que solo acepta **POST** y valida el token antifalsificación. Un GET no elimina. La protección antifalsificación **no sustituye** los permisos por rol, todavía fuera del demo.

El controlador busca la fila por ID, devuelve `404` si ya no existe y hace:

```csharp
_contexto.Resultados.Remove(resultado);
await _contexto.SaveChangesAsync();
```

`Remove` marca la entidad para borrar; **`SaveChangesAsync()` aplica el borrado a MySQL**. No hay papelera ni restauración en la aplicación. Se elimina el resultado, **no** su universidad, disciplina ni edición.

Al terminar, el controlador comprueba si quedan resultados en esa edición y disciplina:

- **Quedan filas:** redirige a la misma pestaña.
- **No quedan filas:** redirige a la edición sin seleccionar una pestaña que ya no está disponible. Si era el último resultado de toda la edición, se muestra el estado vacío.

## Demostración en Visual Studio

1. En una **base de práctica** con los [datos ficticios originales](../demo/scripts/01-cargar-datos-prueba.sql), abra **2026 → Fútbol**. Registre a **UT** en posición **2** si esa combinación todavía no existe.
2. Abra el lápiz de UT y ponga un punto de interrupción en el GET de `Editar`. Compruebe que el ID de la URL identifica el **resultado**, y que la edición se recupera desde esa fila.
3. Intente cambiar la posición de UT a **3**: debe rechazarse porque UPC ocupa ese lugar en Fútbol 2026. Después conserve la **2** y guarde: la fila no debe detectarse a sí misma. Cambie a **1** si está disponible en Fútbol, aunque ese puesto exista en Baile de Salón.
4. Ponga un punto de interrupción antes de `SaveChangesAsync()` en `Eliminar` y use la papelera **solo sobre la fila ficticia de UT**. Después de continuar, el listado debe dejar de mostrarla sin alterar la fila de UPC.
5. Si quiere mostrar el estado vacío, repita la práctica en una edición sin resultados y elimine su única fila ficticia. Verifique que la vista vuelve a la edición sin una pestaña inválida.

**Resumen para clase:** la URL identifica la fila; el formulario transporta los cambios; el controlador valida; EF Core escribe; la redirección vuelve a leer. **El catálogo aporta opciones, pero el CRUD modifica resultados.**

## Documentación

- [Microsoft Learn — Acciones de edición y eliminación en ASP.NET Core MVC](https://learn.microsoft.com/es-es/aspnet/core/tutorials/first-mvc-app/controller-methods-views?view=aspnetcore-10.0)
- [Microsoft Learn — Seguimiento de cambios en EF Core](https://learn.microsoft.com/es-es/ef/core/change-tracking/)
- [Microsoft Learn — Validación de modelos con MVC](https://learn.microsoft.com/es-es/aspnet/core/mvc/models/validation?view=aspnetcore-10.0)
- [Microsoft Learn — Índices únicos y restricciones CHECK](https://learn.microsoft.com/es-es/ef/core/modeling/indexes)
