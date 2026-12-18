using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RankingUTyP.Data;
using RankingUTyP.Models;

namespace RankingUTyP.ViewComponents
{
    public class NavegacionEncuentroViewComponent : ViewComponent
    {
        private readonly RankingUTyPDbContext _contexto;

        public NavegacionEncuentroViewComponent(RankingUTyPDbContext contexto)
        {
            _contexto = contexto;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var ediciones = await _contexto.Ediciones
                .OrderBy(edicion => edicion.Id)
                .Select(edicion => new EdicionOpcionViewModel
                {
                    Id = edicion.Id,
                    Nombre = edicion.Nombre,
                    Anio = edicion.Anio
                })
                .ToListAsync();

            return View(ediciones);
        }
    }
}
