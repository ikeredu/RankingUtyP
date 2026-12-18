using Microsoft.AspNetCore.Mvc;
using RankingUTyP.Data;

namespace RankingUTyP.ViewComponents
{
    public class NavegacionEncuentroViewComponent : ViewComponent
    {
        public IViewComponentResult Invoke()
        {
            return View(EdicionesDemo.Disponibles);
        }
    }
}
