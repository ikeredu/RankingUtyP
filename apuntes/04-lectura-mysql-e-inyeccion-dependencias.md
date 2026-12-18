# Apunte 04 — De la solicitud MVC a la lectura en MySQL

**La pantalla conserva sus rutas y ViewModels; cambia quién proporciona los datos.** En lugar de leer las clases `*Demo`, el controlador y el componente del lateral consultan MySQL mediante un `RankingUTyPDbContext` que ASP.NET Core les entrega por constructor.

**Punto de partida:** [03 — Lectura desde MySQL](../demo/puntos%20de%20partida/03-rankingutyp-lectura-mysql.zip). Este apunte continúa el [Apunte 03 — EF Core, migración inicial y datos de prueba](03-ef-core-migracion-y-datos-de-prueba.md). El ZIP no contiene credenciales: cada equipo configura su propia base de práctica.

## 1. `Program.cs` registra cómo crear el contexto

En [`Program.cs`](../demo/RankingUTyP/RankingUTyP/Program.cs), después de `AddControllersWithViews()` y antes de `builder.Build()`, se registra el contexto:

```csharp
var connString = builder.Configuration.GetConnectionString("RankingUTyP")
    ?? throw new InvalidOperationException("Falta configurar la cadena de conexión");

builder.Services.AddDbContext<RankingUTyPDbContext>(options =>
    options.UseMySQL(connString));
```

| Pieza | Qué hace |
|---|---|
| `GetConnectionString("RankingUTyP")` | Lee el valor de `ConnectionStrings:RankingUTyP`. El valor puede proceder de `appsettings.json`, Secretos de usuario en desarrollo o una variable de entorno. La clave no tiene por qué coincidir con el nombre de la base. |
| `UseMySQL(connString)` | Configura las opciones con el proveedor de MySQL Connector/NET y la cadena de conexión. La cadena indica el destino; este método selecciona el proveedor. |
| `AddDbContext<RankingUTyPDbContext>` | Registra el contexto en el contenedor de dependencias. Por defecto, su duración queda asociada al ámbito de la solicitud HTTP. No significa «crear tablas» ni «leer datos al arrancar». |

El ZIP trae una configuración sin cadenas reales. Antes de ejecutar, configurar **`ConnectionStrings:RankingUTyP`** en **Administrar secretos de usuario** de Visual Studio, o **`ConnectionStrings__RankingUTyP`** en una variable de entorno. La aplicación espera una base de práctica con el esquema y los datos ya cargados; no ejecuta migraciones automáticamente. Si falta la clave, el arranque se detiene con el mensaje indicado en `Program.cs`.

## 2. Quién crea el contexto y dónde ocurre la inyección

Para una solicitud a la pantalla de edición:

1. El navegador pide, por ejemplo, `/ResultadoEncuentro/Edicion/1?disciplinaId=1`. MVC selecciona el controlador y la acción.
2. MVC necesita una instancia del controlador. Cuando encuentra un constructor con un parámetro `RankingUTyPDbContext`, solicita esa dependencia al contenedor.
3. El contenedor resuelve el contexto según el registro anterior. Si aún no hay una instancia en ese ámbito, la crea con el constructor de [`RankingUTyPDbContext.cs`](../demo/RankingUTyP/RankingUTyP/Data/RankingUTyPDbContext.cs):

   ```csharp
   public RankingUTyPDbContext(DbContextOptions<RankingUTyPDbContext> options)
       : base(options)
   {
   }
   ```

   `options` es la configuración de EF Core, no el contenido directo de un archivo JSON. `: base(options)` entrega esas opciones a la implementación base de `DbContext`. El modelo relacional y sus restricciones siguen definidos en `OnModelCreating`.
4. MVC entrega la instancia al constructor del [`ResultadoEncuentroController`](../demo/RankingUTyP/RankingUTyP/Controllers/ResultadoEncuentroController.cs). Al finalizar el ámbito de la solicitud, ASP.NET Core libera el contexto.

```csharp
private readonly RankingUTyPDbContext _contexto;

public ResultadoEncuentroController(RankingUTyPDbContext contexto)
{
    _contexto = contexto;
}
```

**El campo no inyecta nada.** El parámetro del constructor declara la dependencia; ASP.NET Core la entrega; la asignación la guarda. `readonly` evita reasignar el campo después del constructor, pero **no convierte el contexto en uno de solo lectura**. En esta etapa solo leemos porque el código hace consultas y no llama a `SaveChanges`. Tampoco hace falta definir una interfaz para este ejemplo.

## 3. El lateral consulta el catálogo de ediciones

[`_Layout.cshtml`](../demo/RankingUTyP/RankingUTyP/Views/Shared/_Layout.cshtml) invoca `NavegacionEncuentro` cada vez que se renderiza el layout. MVC crea el [View Component](../demo/RankingUTyP/RankingUTyP/ViewComponents/NavegacionEncuentroViewComponent.cs) y le entrega el contexto por constructor, igual que al controlador. Esto **no** genera otra solicitud HTTP desde el navegador: el componente se ejecuta del lado del servidor como parte de la misma página. Por defecto, en esa solicitud el componente y el controlador pueden usar la misma instancia del contexto; no se mantiene entre solicitudes.

En `InvokeAsync()`, el componente:

- Parte de `_contexto.Ediciones`. Lee el catálogo, no la tabla de resultados; por eso **2023 aparece aunque no tenga posiciones registradas**.
- Ordena por `Id` y usa `Select` para proyectar solo `Id`, `Nombre` y `Anio` a `EdicionOpcionViewModel`.
- Ejecuta la consulta con `await ...ToListAsync()` y entrega la lista a [`Default.cshtml`](../demo/RankingUTyP/RankingUTyP/Views/Shared/Components/NavegacionEncuentro/Default.cshtml). Razor genera los mismos enlaces que en el Apunte 01.

## 4. El controlador consulta una edición y sus posiciones

Para **2026 → Baile de Salón**, el enlace envía `id = 1` y `disciplinaId = 1`; **no viaja un ViewModel**. La acción `Edicion` trabaja en este orden:

| Paso | Qué consulta y por qué |
|---|---|
| **Abrir la edición** | En `_contexto.Ediciones`, filtra por ID y proyecta el título mediante `FirstOrDefaultAsync()`. Si no encuentra la edición, devuelve `404`. |
| **Preparar el subconjunto de la edición** | `_contexto.Resultados.Where(resultado => resultado.EdicionId == edicion.Id)` define la consulta base. Todavía no descarga todos los resultados. |
| **Armar las pestañas** | En `_contexto.Disciplinas`, `Any` comprueba si existe al menos un resultado de la disciplina **en el subconjunto de esa edición**. `Select` arma las opciones y `ToListAsync()` ejecuta esta consulta. |
| **Validar la disciplina** | Busca el ID solicitado dentro de las opciones ya consultadas. Si falta la selección, pide elegir una. Si no pertenece a la edición, muestra un aviso y no consulta posiciones de otra. |
| **Traer las filas** | Filtra el mismo subconjunto por `DisciplinaId`, usa `join` con `_contexto.Universidades` para resolver el nombre y proyecta universidad y posición. `ToListAsync()` devuelve esas filas. Se ordenan por `Id` del resultado, sin recalcular la clasificación. |

La vista [`Edicion.cshtml`](../demo/RankingUTyP/RankingUTyP/Views/ResultadoEncuentro/Edicion.cshtml) sigue recibiendo el mismo [`ConsultaResultadosViewModel`](../demo/RankingUTyP/RankingUTyP/Models/ConsultaResultadosViewModel.cs): edición, pestañas, selección y posiciones. **Razor muestra datos; no abre una conexión ni decide a qué edición pertenece un resultado.**

### Qué cambió en LINQ respecto al Apunte 02

Antes, las consultas recorrían objetos que ya estaban **en memoria**. Ahora se construyen desde `DbSet<T>` y EF Core traduce las operaciones compatibles a SQL, incluidos el filtro de la edición y el cruce con universidades. **`Where`, `Any` dentro de la expresión y `Select` describen la consulta; `FirstOrDefaultAsync` y `ToListAsync` son los puntos donde se ejecutan las consultas de este flujo.** El `await` de cada operación se espera antes de usar el mismo contexto para la siguiente. Cuando se busca la opción elegida sobre la lista `disciplinas` ya cargada, esa búsqueda sí ocurre en memoria.

## Demostración en Visual Studio

1. Colocar puntos de interrupción en el **constructor del controlador** y en el del **View Component**. Ejecutar con **F5**, abrir una edición y comprobar que ambos reciben un contexto sin llamar a `new` en esas clases.
2. Inspeccionar `id` y `disciplinaId` en `Edicion(...)`. Al abrir **2026**, todavía no hay disciplina: se muestran Baile de Salón y Fútbol, sin tabla. Al elegir una pestaña, cambia la URL y se consultan sus posiciones.
3. Con los [datos de prueba originales](../demo/scripts/01-cargar-datos-prueba.sql), comprobar **2026 → Baile de Salón: UPC — 2 y UT — 1**; **2026 → Fútbol: UPC — 3**; **2023: sin resultados**. El [script de verificación](../demo/scripts/02-verificar-datos-prueba.sql) permite comparar contra MySQL.
4. En la demostración, se insertó desde HeidiSQL un resultado adicional para **UJAT → Baile de Salón → 2026**, con posición **4**. Al volver a consultar, apareció solo en esa pestaña. **Ese registro adicional no viene en el script de carga ni en el ZIP**: sirve para mostrar que la pantalla refleja los datos de la base, no una lista compilada.

**Resumen para clase:** `Program.cs` registra; ASP.NET Core crea e inyecta; el contexto consulta; el ViewModel transporta; Razor muestra. Este checkpoint termina con la **R de CRUD desde MySQL**. Si la base no está disponible, el lateral tampoco puede cargar ediciones: no existe un respaldo en memoria. Altas, edición y borrado quedan para la siguiente etapa.

## Documentación

- [Microsoft Learn — Registro y ciclo de vida de DbContext en ASP.NET Core](https://learn.microsoft.com/es-es/ef/core/dbcontext-configuration/#dbcontext-in-dependency-injection-for-aspnet-core)
- [Microsoft Learn — Tutorial MVC: trabajar con una base de datos](https://learn.microsoft.com/es-es/aspnet/core/tutorials/first-mvc-app/working-with-sql?view=aspnetcore-10.0)
- [Microsoft Learn — Consultas asincrónicas de EF Core](https://learn.microsoft.com/es-es/ef/core/miscellaneous/async)
- [Microsoft Learn — Proyectar solo los datos necesarios](https://learn.microsoft.com/es-es/ef/core/performance/efficient-querying)
- [Microsoft Learn — Componentes de vista de ASP.NET Core](https://learn.microsoft.com/es-es/aspnet/core/mvc/views/view-components?view=aspnetcore-10.0)
- [Microsoft Learn — Secretos de usuario](https://learn.microsoft.com/es-es/aspnet/core/security/app-secrets?view=aspnetcore-10.0)
