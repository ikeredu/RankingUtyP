using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MySql.Data.MySqlClient;
using RankingUTyP.Data;
using RankingUTyP.Models;
using RankingUTyP.Models.Entidades;

namespace RankingUTyP.Controllers
{
    public class ResultadoEncuentroController : Controller
    {
        private readonly RankingUTyPDbContext _contexto;

        public ResultadoEncuentroController(RankingUTyPDbContext contexto)
        {
            _contexto = contexto;
        }

        public IActionResult Index()
        {
            return View();
        }

        public async Task<IActionResult> Edicion(int id, int? disciplinaId)
        {
            var edicion = await BuscarEdicionAsync(id);

            if (edicion is null)
            {
                return NotFound();
            }

            var resultadosEdicion = _contexto.Resultados
                .Where(resultado => resultado.EdicionId == edicion.Id);

            var disciplinas = await _contexto.Disciplinas
                .Where(disciplina => resultadosEdicion.Any(resultado => resultado.DisciplinaId == disciplina.Id))
                .OrderBy(disciplina => disciplina.Id)
                .Select(disciplina => new DisciplinaOpcionViewModel
                {
                    Id = disciplina.Id,
                    Nombre = disciplina.Nombre
                })
                .ToListAsync();

            var disciplinaSeleccionada = disciplinas.FirstOrDefault(disciplina => disciplina.Id == disciplinaId);
            var posiciones = new List<PosicionEncuentroViewModel>();

            if (disciplinaSeleccionada is not null)
            {
                var resultadosDisciplina = resultadosEdicion
                    .Where(resultado => resultado.DisciplinaId == disciplinaSeleccionada.Id);

                posiciones = await (
                    from resultado in resultadosDisciplina
                    join universidad in _contexto.Universidades on resultado.UniversidadId equals universidad.Id
                    orderby resultado.Id
                    select new PosicionEncuentroViewModel
                    {
                        Id = resultado.Id,
                        Universidad = universidad.Nombre,
                        Posicion = resultado.Posicion
                    })
                    .ToListAsync();
            }

            return View(new ConsultaResultadosViewModel
            {
                Edicion = edicion,
                Disciplinas = disciplinas,
                DisciplinaSeleccionadaId = disciplinaSeleccionada?.Id,
                DisciplinaNoDisponible = disciplinaId.HasValue && disciplinaSeleccionada is null,
                Posiciones = posiciones
            });
        }

        [HttpGet]
        public async Task<IActionResult> Registrar([FromRoute] int id, int? disciplinaId)
        {
            var edicion = await BuscarEdicionAsync(id);
            if (edicion is null)
            {
                return NotFound();
            }

            return await MostrarFormularioAsync(new ResultadoFormularioViewModel
            {
                Edicion = edicion,
                DisciplinaId = disciplinaId
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Registrar([FromRoute] int id, ResultadoFormularioViewModel modelo)
        {
            var edicion = await BuscarEdicionAsync(id);
            if (edicion is null)
            {
                return NotFound();
            }

            modelo.Edicion = edicion;
            if (!await ValidarFormularioAsync(modelo))
            {
                return await MostrarFormularioAsync(modelo);
            }

            var resultado = new ResultadoEncuentro
            {
                EdicionId = edicion.Id,
                DisciplinaId = modelo.DisciplinaId!.Value,
                UniversidadId = modelo.UniversidadId!.Value,
                Posicion = modelo.Posicion!.Value
            };

            _contexto.Resultados.Add(resultado);
            return await GuardarResultadoAsync(resultado, modelo);
        }

        [HttpGet]
        public async Task<IActionResult> Editar([FromRoute] int id)
        {
            var resultado = await _contexto.Resultados.FindAsync(id);
            if (resultado is null)
            {
                return NotFound();
            }

            var edicion = await BuscarEdicionAsync(resultado.EdicionId);
            if (edicion is null)
            {
                return NotFound();
            }

            return await MostrarFormularioAsync(new ResultadoFormularioViewModel
            {
                ResultadoId = resultado.Id,
                Edicion = edicion,
                DisciplinaOriginalId = resultado.DisciplinaId,
                DisciplinaId = resultado.DisciplinaId,
                UniversidadId = resultado.UniversidadId,
                Posicion = resultado.Posicion
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Editar([FromRoute] int id, ResultadoFormularioViewModel modelo)
        {
            var resultado = await _contexto.Resultados.FindAsync(id);
            if (resultado is null)
            {
                return NotFound();
            }

            var edicion = await BuscarEdicionAsync(resultado.EdicionId);
            if (edicion is null)
            {
                return NotFound();
            }

            modelo.ResultadoId = resultado.Id;
            modelo.Edicion = edicion;
            modelo.DisciplinaOriginalId = resultado.DisciplinaId;
            if (!await ValidarFormularioAsync(modelo))
            {
                return await MostrarFormularioAsync(modelo);
            }

            resultado.DisciplinaId = modelo.DisciplinaId!.Value;
            resultado.UniversidadId = modelo.UniversidadId!.Value;
            resultado.Posicion = modelo.Posicion!.Value;

            return await GuardarResultadoAsync(resultado, modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Eliminar([FromRoute] int id)
        {
            var resultado = await _contexto.Resultados.FindAsync(id);
            if (resultado is null)
            {
                return NotFound();
            }

            _contexto.Resultados.Remove(resultado);
            await _contexto.SaveChangesAsync();

            var quedanResultados = await _contexto.Resultados.AnyAsync(registro =>
                registro.EdicionId == resultado.EdicionId && registro.DisciplinaId == resultado.DisciplinaId);

            return RedirectToAction(nameof(Edicion), new
            {
                id = resultado.EdicionId,
                disciplinaId = quedanResultados ? (int?)resultado.DisciplinaId : null
            });
        }

        private Task<EdicionOpcionViewModel?> BuscarEdicionAsync(int id)
        {
            return _contexto.Ediciones
                .Where(edicion => edicion.Id == id)
                .Select(edicion => new EdicionOpcionViewModel
                {
                    Id = edicion.Id,
                    Nombre = edicion.Nombre,
                    Anio = edicion.Anio
                })
                .FirstOrDefaultAsync();
        }

        private async Task<IActionResult> MostrarFormularioAsync(ResultadoFormularioViewModel modelo)
        {
            var disciplinas = await _contexto.Disciplinas.OrderBy(disciplina => disciplina.Nombre).ToListAsync();
            var universidades = await _contexto.Universidades.OrderBy(universidad => universidad.Nombre).ToListAsync();

            modelo.Disciplinas = new SelectList(disciplinas, nameof(Disciplina.Id), nameof(Disciplina.Nombre));
            modelo.Universidades = new SelectList(universidades, nameof(Universidad.Id), nameof(Universidad.Nombre));
            return View("Formulario", modelo);
        }

        private async Task<bool> ValidarFormularioAsync(ResultadoFormularioViewModel modelo)
        {
            if (modelo.DisciplinaId is int disciplinaId &&
                !await _contexto.Disciplinas.AnyAsync(disciplina => disciplina.Id == disciplinaId))
            {
                ModelState.AddModelError(nameof(modelo.DisciplinaId), "Seleccione una disciplina válida.");
            }

            if (modelo.UniversidadId is int universidadId &&
                !await _contexto.Universidades.AnyAsync(universidad => universidad.Id == universidadId))
            {
                ModelState.AddModelError(nameof(modelo.UniversidadId), "Seleccione una universidad válida.");
            }

            return ModelState.IsValid && !await AgregarErrorDeDuplicadoAsync(modelo);
        }

        private async Task<bool> AgregarErrorDeDuplicadoAsync(ResultadoFormularioViewModel modelo)
        {
            var resultadosDisciplina = _contexto.Resultados.Where(registro =>
                registro.EdicionId == modelo.Edicion.Id && registro.DisciplinaId == modelo.DisciplinaId);

            if (modelo.ResultadoId is int id)
            {
                resultadosDisciplina = resultadosDisciplina.Where(registro => registro.Id != id);
            }

            if (await resultadosDisciplina.AnyAsync(registro => registro.UniversidadId == modelo.UniversidadId))
            {
                ModelState.AddModelError(string.Empty, "Esta universidad ya tiene un resultado en esta disciplina y edición.");
                return true;
            }

            if (await resultadosDisciplina.AnyAsync(registro => registro.Posicion == modelo.Posicion))
            {
                ModelState.AddModelError(nameof(modelo.Posicion), "La posición ya está registrada en esta disciplina y edición.");
                return true;
            }

            return false;
        }

        private async Task<IActionResult> GuardarResultadoAsync(
            ResultadoEncuentro resultado, ResultadoFormularioViewModel modelo)
        {
            try
            {
                await _contexto.SaveChangesAsync();
                return RedirectToAction(nameof(Edicion), new { id = resultado.EdicionId, disciplinaId = resultado.DisciplinaId });
            }
            catch (DbUpdateException ex) when (ex.InnerException is MySqlException { Number: 1062 })
            {
                if (!await AgregarErrorDeDuplicadoAsync(modelo))
                {
                    throw;
                }

                return await MostrarFormularioAsync(modelo);
            }
        }
    }
}
