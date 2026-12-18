using Microsoft.AspNetCore.Mvc;
using RankingUTyP.Data;
using RankingUTyP.Models;

namespace RankingUTyP.Controllers
{
    public class ResultadoEncuentroController : Controller
    {
        public IActionResult Index()
        {
            List<ResultadoEncuentroViewModel> listaResultados = [
               new() {Universidad = "UPC", Disciplina = "Baile de Salón", Edicion = "2026", Posicion = 2},
                new() {Universidad = "UT", Disciplina = "Baile de Salón", Edicion = "2026", Posicion = 1},
                new() {Universidad = "UJAT", Disciplina = "Fútbol", Edicion = "2015", Posicion = 4}
           ];

            return View(listaResultados);
        }

        public IActionResult Edicion(int id)
        {
            var edicion = EdicionesDemo.Disponibles.FirstOrDefault(opcion => opcion.Id == id);
            if (edicion is null)
            {
                return NotFound();
            }

            return View(edicion);
        }
    }
}
