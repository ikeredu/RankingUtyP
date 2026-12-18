# Apunte 03 — EF Core, migración inicial y datos de prueba en MySQL

**Configurar el proveedor, generar la migración, aplicar el esquema y cargar datos son operaciones distintas.** En RankingUTyP, EF Core prepara el esquema de MySQL; los scripts SQL cargan y comprueban los datos de práctica. Las pantallas todavía leen las colecciones en memoria.

**Punto de partida:** [Apunte 02 — Consulta por edición y disciplina con LINQ](02-flujo-consulta-edicion-disciplina-linq.md). Al terminar este apunte, las tablas y los datos de prueba podrán verificarse en el cliente SQL, independientemente de lo que muestre la aplicación.

## 1. Preparar el entorno y distinguir las dependencias

- **Visual Studio** con la carga de trabajo **ASP.NET y desarrollo web** y el [SDK de .NET 10](https://dotnet.microsoft.com/es-es/download/dotnet/10.0). Se puede comprobar el SDK con `dotnet --list-sdks`.
- **[DBeaver Community](https://dbeaver.io/download/)** para inspeccionar tablas y ejecutar los scripts. [HeidiSQL](https://www.heidisql.com/download.php) es una alternativa. Un cliente SQL **no instala el servidor**.
- **Una instancia MySQL de práctica**. Si la práctica es local y no hay una instancia disponible, [MySQL Community Server 8.4 LTS](https://dev.mysql.com/downloads/mysql/8.4.html) es una opción. Si se proporciona un servidor, usar una base y credenciales asignadas al equipo, no las de la demostración.

Paquetes del [proyecto RankingUTyP](../demo/RankingUTyP/RankingUTyP/RankingUTyP.csproj):

| Paquete NuGet | Versión del demo | Para qué se usa |
|---|---:|---|
| `Microsoft.EntityFrameworkCore.Relational` | `10.0.14` | Proporciona el soporte relacional para configurar tablas, claves, índices y restricciones. Referencia EF Core como dependencia. |
| `MySql.EntityFrameworkCore` | `10.0.12` | Es el proveedor oficial de MySQL Connector/NET. Aporta `UseMySQL(...)` y la adaptación a MySQL. |
| `Microsoft.EntityFrameworkCore.Tools` | `10.0.14` | Habilita los comandos de EF Core en la Consola del Administrador de paquetes de Visual Studio. |

Si se abre este proyecto con los tres paquetes ya declarados, basta con restaurarlos. Para agregar las herramientas de migración desde un punto anterior, seleccionar **RankingUTyP** como proyecto predeterminado y usar:

```powershell
Install-Package Microsoft.EntityFrameworkCore.Tools -Version 10.0.14
```

**SDK, NuGet y servidor no cumplen la misma función:** el SDK compila, los paquetes dan capacidades al proyecto y MySQL ejecuta las consultas y conserva los datos.

## 2. El `DbContext` describe el modelo persistente

[`RankingUTyPDbContext.cs`](../demo/RankingUTyP/RankingUTyP/Data/RankingUTyPDbContext.cs) recibe un `DbContextOptions<RankingUTyPDbContext>` y lo delega a EF Core con `: base(options)`. Expone cuatro conjuntos mediante `DbSet<T>`: universidades, disciplinas, ediciones y resultados. **Un `DbSet<T>` es un punto de entrada para consultar entidades; no es una tabla creada ni una lista que se carga al declarar la propiedad.**

Las [cuatro entidades](../demo/RankingUTyP/RankingUTyP/Models/Entidades) tienen una propiedad `Id`, que EF Core toma como **clave primaria por convención**. En `OnModelCreating` se declaran las reglas específicas del encuentro:

| Configuración | Qué garantiza en MySQL después de aplicar el esquema |
|---|---|
| Tres relaciones obligatorias desde `ResultadoEncuentro` | Cada resultado apunta a una edición, una disciplina y una universidad existentes. Las tres pueden existir sin resultados. |
| `DeleteBehavior.NoAction` | No se elimina el histórico en cascada si se intenta borrar un registro de catálogo que todavía está referenciado. |
| `HasIndex(...).IsUnique()` sobre `EdicionId`, `DisciplinaId` y `UniversidadId` | Una universidad tiene como máximo un resultado por disciplina y edición. El `Id` del resultado, en cambio, identifica la fila que se corrige o elimina. |
| `HasCheckConstraint(..., "Posicion > 0")` | Una posición cero o negativa no puede persistirse. La expresión es SQL literal: no usa corchetes de SQL Server. |

Ejemplo: **UPC + Baile de Salón + edición 2026** puede existir una sola vez. UPC puede tener otro resultado en **Fútbol 2026** o en **Baile de Salón 2025**. La restricción de posición no calcula rankings ni impone una regla de empates.

## 3. `appsettings` aporta la cadena; `Program.cs` configura el proveedor

En `appsettings.json`, la sección `ConnectionStrings` va al mismo nivel que `Logging`. Ejemplo de estructura para una configuración **sin datos reales**:

```json
{
  "ConnectionStrings": {
    "RankingUTyP": "Server=SERVIDOR;Port=3306;Database=ranking_utyp_db;User ID=USUARIO;Password=CONTRASENA;"
  }
}
```

Los parámetros se separan con **punto y coma**, no con coma. `RankingUTyP` es el nombre de la **clave de configuración**; `ranking_utyp_db` es el **nombre de la base**. El puerto es el de MySQL, no el del sitio que abre Visual Studio. Para credenciales reales, usar **Administrar secretos de usuario** en Visual Studio con la clave `ConnectionStrings:RankingUTyP`, o una variable de entorno `ConnectionStrings__RankingUTyP`. No guardar contraseñas en el archivo compartido, en el repositorio, en capturas ni en el ZIP del taller.

En [`Program.cs`](../demo/RankingUTyP/RankingUTyP/Program.cs), el registro va después de `AddControllersWithViews()` y **antes de `builder.Build()`**:

```csharp
var connString = builder.Configuration.GetConnectionString("RankingUTyP")
    ?? throw new InvalidOperationException("Falta configurar la cadena de conexión");

builder.Services.AddDbContext<RankingUTyPDbContext>(options =>
    options.UseMySQL(connString));
```

1. `GetConnectionString` obtiene el texto desde la configuración de ASP.NET Core.
2. `UseMySQL` selecciona el proveedor y le entrega la cadena.
3. `AddDbContext` registra cómo crear el contexto; al instanciarlo, la inyección de dependencias le proporciona las opciones. **El constructor no lee `appsettings.json` directamente.**

Registrar el contexto no modifica el esquema ni obliga al controlador a consultar MySQL: debe pedir y usar el contexto para cambiar su fuente de datos.

### Comprobar la conexión sin crear tablas

Abrir DBeaver y ejecutar `SELECT 1;` prueba la conexión **del cliente**. Para probar la configuración **de la aplicación**, se puede poner temporalmente este bloque después de `builder.Build()` y retirarlo al terminar:

```csharp
if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<RankingUTyPDbContext>();
    var puedeConectar = await db.Database.CanConnectAsync();

    Console.WriteLine(puedeConectar
        ? "Conexión a MySQL correcta."
        : "No se pudo conectar a MySQL.");
}
```

`true` indica que la base configurada es accesible, aunque esté vacía. `false` no aclara por sí solo la causa: revisar servidor, usuario y si la base existe. **No usar `EnsureCreatedAsync()` ni `MigrateAsync()` para esta prueba**: pueden modificar el esquema.

## 4. Generar, revisar y aplicar la migración son tres pasos

Abrir la **Consola del Administrador de paquetes** con **RankingUTyP** como proyecto predeterminado y de inicio. Usar la configuración de la **base de práctica**.

### Generar la migración inicial

Solo en un punto de partida que **todavía no tenga** `CreacionInicial`:

```powershell
Add-Migration CreacionInicial -Context RankingUTyPDbContext -OutputDir Data/Migrations
```

`-OutputDir` es relativo al proyecto. El comando genera la migración, su archivo auxiliar `.Designer.cs` y el [`ModelSnapshot`](../demo/RankingUTyP/RankingUTyP/Data/Migrations/RankingUTyPDbContextModelSnapshot.cs). El método `Up()` describe el cambio, `Down()` describe cómo revertirlo y el snapshot sirve para comparar el modelo en la siguiente migración. **No volver a generar la inicial en el estado actual del demo.**

### Generar el SQL para revisarlo

```powershell
Script-Migration -From 0 -To CreacionInicial -Context RankingUTyPDbContext
```

El `0` indica el estado anterior a la primera migración. El comando **genera el SQL, pero no lo aplica**. En el script, comprobar:

- Cuatro `CREATE TABLE` del encuentro, con `Id` como clave primaria.
- Tres claves foráneas en `ResultadosEncuentro`, sin borrado en cascada.
- Un índice único para **edición + disciplina + universidad** y un `CHECK (Posicion > 0)`.
- Una inserción en `__EFMigrationsHistory`; no hay inserciones de resultados de práctica.

El script revisado no trae un `CREATE DATABASE`. Además, en MySQL un `START TRANSACTION` no garantiza que todo el DDL se pueda deshacer: operaciones como `CREATE TABLE` pueden confirmar implícitamente. Revisar el destino y **no probar contra una base compartida o de producción**.

### Aplicar el esquema y comprobar el historial

Después de revisar el script y confirmar **servidor y base de práctica**:

```powershell
Update-Database -Migration CreacionInicial -Context RankingUTyPDbContext
```

Este es el paso que **modifica la base**. En DBeaver, refrescar el esquema y verificar `Disciplinas`, `Ediciones`, `Universidades`, `ResultadosEncuentro` y `__EFMigrationsHistory`. En el demo ya se observó el registro de la migración `20261216194230_CreacionInicial` con `ProductVersion = 10.0.14`. **El historial confirma la aplicación de la migración; no confirma que se hayan cargado los datos ficticios.**

## 5. Cargar datos de práctica y comprobarlos antes de confirmar

Los scripts están fuera de la solución:

1. Abrir [`02-verificar-datos-prueba.sql`](../demo/scripts/02-verificar-datos-prueba.sql) y ejecutar sus conteos. En una base recién preparada, las cuatro tablas del encuentro deben estar vacías. Si no lo están, **no ejecutar la carga**.
2. En DBeaver, cambiar a **Manual commit** en la conexión de práctica y ejecutar [`01-cargar-datos-prueba.sql`](../demo/scripts/01-cargar-datos-prueba.sql). Primero inserta los catálogos y después los resultados con los ID que los referencian. No contiene un `COMMIT` ni está pensado para repetirse.
3. En **la misma conexión**, volver a ejecutar el script de verificación. Deben aparecer **5 ediciones, 3 disciplinas, 3 universidades y 6 resultados**. El `JOIN` resuelve los nombres; el `LEFT JOIN` conserva **2023 con cero resultados**.
4. Si todo coincide, confirmar con **Commit**. Si ocurre un error o los datos no coinciden, usar **Rollback** antes de confirmar.

## Demostración para clase

1. Mostrar el índice único en `OnModelCreating`, el mismo índice en el SQL generado y su regla de negocio: **no duplicar una universidad dentro de una disciplina y edición**.
2. Abrir el historial en DBeaver para explicar qué cambió al aplicar la migración, antes de mostrar los datos de prueba.
3. Ejecutar la verificación de resultados. Si se activa el `WHERE` comentado para **2026 → Baile de Salón**, deben aparecer **UPC — 2** y **UT — 1**. En el conteo por edición, **2023 → 0**.

**Siguiente paso, fuera de este apunte:** cambiar el View Component y el controlador para leer de MySQL y repetir la comprobación en el navegador. Hasta entonces, que la pantalla muestre posiciones **no prueba** que esté consultando la base. En el demo se confirmó el esquema mediante las capturas del historial; la ejecución de los scripts contra MySQL aún no está confirmada.

## Documentación

- [Microsoft Learn — Configuración y ciclo de vida de `DbContext`](https://learn.microsoft.com/es-es/ef/core/dbcontext-configuration/)
- [Microsoft Learn — Configuración de ASP.NET Core y secretos de usuario](https://learn.microsoft.com/es-es/aspnet/core/security/app-secrets?view=aspnetcore-10.0)
- [NuGet — Proveedor MySql.EntityFrameworkCore 10.0.12](https://www.nuget.org/packages/MySql.EntityFrameworkCore/10.0.12)
- [MySQL Connector/NET — Code First con EF Core y `UseMySQL`](https://dev.mysql.com/doc/connector-net/en/connector-net-entityframework-core-example.html)
- [Microsoft Learn — Migraciones desde la consola de Visual Studio](https://learn.microsoft.com/es-es/ef/core/cli/powershell)
- [DBeaver — Modos de transacción y confirmación manual](https://dbeaver.com/docs/dbeaver/Auto-and-Manual-Commit-Modes/)
