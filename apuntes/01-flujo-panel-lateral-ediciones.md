# Apunte 01 — Del panel lateral a la pantalla de una edición

**Al hacer clic, el navegador no envía el ViewModel al controlador. Solo envía el identificador de la edición como parte de la URL.** En RankingUTyP, «Edición 2026» tiene `Id = 1`: el año se muestra en pantalla, pero el identificador es el que viaja.

## 1. El servidor construye el lateral

1. [`Data/EdicionesDemo.cs`](../demo/puntos%20de%20partida/01-rankingutyp-navegacion-mvc.zip) contiene las cinco ediciones de prueba. Cada elemento es un [`EdicionOpcionViewModel`](../demo/RankingUTyP/RankingUTyP/Models/EdicionOpcionViewModel.cs) con `Id`, `Nombre` y `Anio`.
2. [`_Layout.cshtml`](../demo/RankingUTyP/RankingUTyP/Views/Shared/_Layout.cshtml) reserva el espacio del lateral e invoca el componente con `@await Component.InvokeAsync("NavegacionEncuentro")`.
3. [`NavegacionEncuentroViewComponent.cs`](../demo/RankingUTyP/RankingUTyP/ViewComponents/NavegacionEncuentroViewComponent.cs) entrega la lista a su propia vista con `return View(EdicionesDemo.Disponibles);`. No necesita un controlador aparte ni genera otra solicitud HTTP.
4. [`Default.cshtml`](../demo/RankingUTyP/RankingUTyP/Views/Shared/Components/NavegacionEncuentro/Default.cshtml) declara `@model IReadOnlyList<EdicionOpcionViewModel>` y recorre `Model` para generar un enlace por edición.

### Dónde hacer cambios en el lateral

- **Ancho, fondo, borde o ubicación del panel:** editar el `<aside>` de [`_Layout.cshtml`](../demo/RankingUTyP/RankingUTyP/Views/Shared/_Layout.cshtml). El layout define el contenedor exterior.
- **Título, marcado o apariencia de los enlaces:** editar [`Default.cshtml`](../demo/RankingUTyP/RankingUTyP/Views/Shared/Components/NavegacionEncuentro/Default.cshtml). Esta vista genera el HTML que va dentro del panel.

## 2. Los atributos `asp-*` construyen el enlace

Este es el enlace Razor del lateral, sin las clases de Bootstrap para concentrarse en la navegación:

```cshtml
<a asp-area=""
   asp-controller="ResultadoEncuentro"
   asp-action="Edicion"
   asp-route-id="@edicion.Id">@edicion.Nombre @edicion.Anio</a>
```

| Atributo | Qué hace en este proyecto |
|---|---|
| `asp-controller="ResultadoEncuentro"` | Identifica el controlador de destino, sin el sufijo `Controller`. |
| `asp-action="Edicion"` | Identifica la acción de destino. No la ejecuta mientras se dibuja el enlace. |
| `asp-route-id="@edicion.Id"` | Proporciona un valor de ruta llamado `id`. En este ejemplo es `1`. |
| `asp-area=""` | Indica que el destino está fuera de un área de MVC. No agrega un segmento vacío a la URL. |

No son etiquetas HTML nuevas: son **atributos del Anchor Tag Helper**, habilitado por [`Views/_ViewImports.cshtml`](../demo/RankingUTyP/RankingUTyP/Views/_ViewImports.cshtml). Razor los usa en el servidor para generar el `href`. El navegador recibe HTML normal; no interpreta los atributos `asp-*` ni recibe el objeto C#:

```html
<a href="/ResultadoEncuentro/Edicion/1">Edición 2026</a>
```

El texto «Edición 2026» se lee en pantalla. El `1` identifica qué edición se solicita. **`asp-controller` especifica el destino al generar el enlace; el enrutamiento selecciona el controlador cuando llega la solicitud.**

## 3. El clic inicia una nueva solicitud

El navegador hace `GET /ResultadoEncuentro/Edicion/1`. La convención de ruta de [`Program.cs`](../demo/RankingUTyP/RankingUTyP/Program.cs) es `{controller=Home}/{action=Index}/{id?}`:

| Segmento | Qué ocurre |
|---|---|
| `ResultadoEncuentro` | MVC selecciona `ResultadoEncuentroController`. |
| `Edicion` | MVC selecciona la acción `Edicion`. |
| `1` | El enlace de modelos convierte el valor de ruta en el parámetro `int id`. |

En [`ResultadoEncuentroController.cs`](../demo/RankingUTyP/RankingUTyP/Controllers/ResultadoEncuentroController.cs), la acción `Edicion(int id)` busca el identificador en `EdicionesDemo.Disponibles`. Si lo encuentra, `View(edicion)` pasa **esa edición** a [`Views/ResultadoEncuentro/Edicion.cshtml`](../demo/RankingUTyP/RankingUTyP/Views/ResultadoEncuentro/Edicion.cshtml). Si no existe, devuelve `404`. El nombre y el año se recuperan en el servidor; no vuelven desde el navegador.

## Demostración en Visual Studio

1. Ejecutar el proyecto con **F5** e inspeccionar el enlace «Edición 2026» en el navegador. Verificar que el `href` termina en `/Edicion/1`.
2. Poner un punto de interrupción en `Edicion(int id)` y hacer clic en el enlace. Verificar que `id` vale `1`.
3. Avanzar una línea para comprobar que la búsqueda devuelve la edición de 2026. Continuar y verificar que su título aparece, mientras el lateral sigue visible.

**Resumen para clase:** el ViewModel aporta los datos para construir el enlace; la URL comunica la selección; el controlador recupera la edición.

## Documentación

- [Microsoft Learn — Anchor Tag Helper](https://learn.microsoft.com/es-es/aspnet/core/mvc/views/tag-helpers/built-in/anchor-tag-helper?view=aspnetcore-10.0)
- [Microsoft Learn — Componentes de vista](https://learn.microsoft.com/es-es/aspnet/core/mvc/views/view-components?view=aspnetcore-10.0)
- [Microsoft Learn — Enrutamiento a acciones de controlador](https://learn.microsoft.com/es-es/aspnet/core/mvc/controllers/routing?view=aspnetcore-10.0)
