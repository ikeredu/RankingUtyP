# Apunte 02 — Consultar resultados por edición y disciplina con LINQ

**Primero se filtran los resultados por edición; después se elige la disciplina dentro de ese subconjunto.** De los mismos datos de la edición salen las pestañas y las posiciones. Todo se ejecuta sobre colecciones en memoria: **no hay SQL ni EF Core**.

**Punto de partida:** [02 — Consulta por edición y disciplina](../demo/puntos%20de%20partida/02-rankingutyp-consulta-edicion-disciplina.zip). Este apunte continúa el [Apunte 01 — Del panel lateral a la pantalla de una edición](01-flujo-panel-lateral-ediciones.md).

## 1. Seguir una solicitud concreta

```text
/ResultadoEncuentro/Edicion/1?disciplinaId=1
```

La acción [`Edicion(int id, int? disciplinaId)`](../demo/RankingUTyP/RankingUTyP/Controllers/ResultadoEncuentroController.cs) recibe **`id = 1`** desde la ruta y **`disciplinaId = 1`** desde la cadena de consulta. El primer identificador corresponde a la edición 2026 y el segundo a Baile de Salón. Son identificadores de catálogos diferentes; no representan el año ni la posición. Si el enlace no incluye `disciplinaId`, ese parámetro queda en `null`.

## 2. Buscar la edición y separar sus resultados

```csharp
var edicion = EdicionesDemo.Disponibles.FirstOrDefault(opcion => opcion.Id == id);

if (edicion is null)
{
    return NotFound();
}

var resultadosEdicion = ResultadosDemo.Disponibles
    .Where(resultado => resultado.EdicionId == edicion.Id)
    .ToList();
```

- **`FirstOrDefault`** busca el primer registro que cumpla la condición en [`EdicionesDemo`](../demo/puntos%20de%20partida/02-rankingutyp-consulta-edicion-disciplina.zip). Como una edición es un objeto de referencia, si no hay coincidencia devuelve `null`. La acción devuelve **HTTP 404** y no continúa.
- **`Where`** conserva solo los registros de [`ResultadosDemo`](../demo/puntos%20de%20partida/02-rankingutyp-consulta-edicion-disciplina.zip) que tengan el identificador de la edición. Para **2026**, quedan **tres**: UPC y UT en Baile de Salón, y UPC en Fútbol.
- **`ToList()`** recorre la secuencia y crea una lista en ese momento. Sin esa llamada, `Where` prepara una consulta que se evalúa al recorrerla. Aquí se usa el mismo subconjunto dos veces, para determinar las disciplinas y para consultar las posiciones.

## 3. Construir las pestañas desde el catálogo de disciplinas

```csharp
var disciplinas = DisciplinasDemo.Disponibles
    .Where(disciplina => resultadosEdicion.Any(
        resultado => resultado.DisciplinaId == disciplina.Id))
    .Select(disciplina => new DisciplinaOpcionViewModel
    {
        Id = disciplina.Id,
        Nombre = disciplina.Nombre
    })
    .ToList();
```

| Operación | Para qué se usa |
|---|---|
| `Any` | Responde «¿hay al menos un resultado de esta disciplina en la edición seleccionada?». Devuelve un booleano, no una lista. |
| `Where` | Conserva del [catálogo de disciplinas](../demo/puntos%20de%20partida/02-rankingutyp-consulta-edicion-disciplina.zip) únicamente las disciplinas para las que `Any` respondió que sí. |
| `Select` | Transforma cada disciplina en un `DisciplinaOpcionViewModel`: ID para el enlace y nombre para el texto visible. |
| `ToList()` | Ejecuta el filtro y la transformación, y deja una lista con las opciones que Razor puede recorrer. |

Aunque Baile de Salón tenga dos resultados, **es una sola pestaña**: la colección que se está filtrando es el catálogo, donde cada disciplina aparece una vez. Para 2026 quedan **Baile de Salón y Fútbol**.

## 4. Validar la selección y resolver los nombres de las universidades

El controlador busca la disciplina solicitada en **la lista de opciones de esta edición**, no en todo el catálogo:

```csharp
var disciplinaSeleccionada = disciplinas
    .FirstOrDefault(disciplina => disciplina.Id == disciplinaId);
```

Solo si hay una selección válida, la acción filtra `resultadosEdicion` por `DisciplinaId` y arma las filas:

```csharp
posiciones = (
    from resultado in resultadosDisciplina
    join universidad in UniversidadesDemo.Disponibles
        on resultado.UniversidadId equals universidad.Id
    select new PosicionEncuentroViewModel
    {
        Universidad = universidad.Nombre,
        Posicion = resultado.Posicion
    })
    .ToList();
```

Cada resultado tiene un `UniversidadId`, no el nombre de la universidad. El **`join`** encuentra la coincidencia en [`UniversidadesDemo`](../demo/puntos%20de%20partida/02-rankingutyp-consulta-edicion-disciplina.zip). **`select new`** construye la fila y **`ToList()`** ejecuta la consulta: **UPC — 2** y **UT — 1**, en el orden de los datos de prueba. La consulta no recalcula las posiciones ni agrega registros de otra edición.

Tanto `.Where(...).Select(...)` como `from … join … select` son **LINQ**: la primera usa sintaxis de métodos y la segunda, sintaxis de consulta. Aquí ambas operan en memoria.

## 5. Entregar a Razor el estado completo

El controlador pasa a [`Edicion.cshtml`](../demo/RankingUTyP/RankingUTyP/Views/ResultadoEncuentro/Edicion.cshtml) un [`ConsultaResultadosViewModel`](../demo/RankingUTyP/RankingUTyP/Models/ConsultaResultadosViewModel.cs) con la edición, las opciones y las posiciones. Razor recorre `Model.Disciplinas` para generar las pestañas y `Model.Posiciones` para dibujar la tabla.

| Solicitud | Qué debe verse |
|---|---|
| `/ResultadoEncuentro/Edicion/1` | Dos pestañas y una indicación para seleccionar una disciplina. No hay tabla todavía. |
| `/ResultadoEncuentro/Edicion/1?disciplinaId=1` | Baile de Salón marcado; filas UPC — 2 y UT — 1. |
| `/ResultadoEncuentro/Edicion/2?disciplinaId=2` | Fútbol existe en el catálogo, pero no tiene resultados en 2025. Se muestra un aviso y no se dibuja la tabla. |
| `/ResultadoEncuentro/Edicion/4` | La edición 2023 existe, pero no tiene resultados. No se muestran pestañas. |
| `/ResultadoEncuentro/Edicion/999` | HTTP 404: la edición no existe. |

`disciplinaSeleccionada?.Id` indica qué pestaña resaltar, si hay una selección válida. `disciplinaId.HasValue && disciplinaSeleccionada is null` distingue **«se pidió una disciplina que no está disponible»** de **«todavía no se eligió»**.

## Demostración en Visual Studio

1. Ejecutar el proyecto con **F5** y poner un punto de interrupción antes del `return View(...)` en la acción `Edicion`.
2. Hacer clic en **Edición 2026**. Inspeccionar **6 resultados totales → 3 de la edición → 2 disciplinas → 0 posiciones**, porque todavía no se eligió una pestaña.
3. Continuar con **F5** y elegir **Baile de Salón**. Verificar `disciplinaId = 1` y **2 filas**: UPC — 2 y UT — 1. Cambiar a Fútbol: debe quedar UPC — 3.
4. Abrir **2023** para comprobar que una edición puede existir aunque no tenga resultados.

**Resumen para clase:** `Where` filtra, `Any` comprueba si hay coincidencias, `Select` da forma a los datos, `join` relaciona colecciones y `ToList()` materializa la consulta. **El controlador decide qué datos entregar; Razor decide cómo mostrarlos.**

## Documentación

- [Microsoft Learn — Conceptos básicos de expresiones de consulta LINQ](https://learn.microsoft.com/es-es/dotnet/csharp/linq/get-started/query-expression-basics)
- [Microsoft Learn — Escribir consultas LINQ y comparar sintaxis](https://learn.microsoft.com/es-es/dotnet/csharp/linq/get-started/write-linq-queries)
- [Microsoft Learn — Cláusula `join`](https://learn.microsoft.com/es-es/dotnet/csharp/language-reference/keywords/join-clause)
