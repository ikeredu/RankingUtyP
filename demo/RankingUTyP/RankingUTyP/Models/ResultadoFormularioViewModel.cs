using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace RankingUTyP.Models
{
    public class ResultadoFormularioViewModel
    {
        [Display(Name = "Disciplina")]
        [Required(ErrorMessage = "Seleccione una disciplina.")]
        public int? DisciplinaId { get; set; }

        [Display(Name = "Universidad")]
        [Required(ErrorMessage = "Seleccione una universidad.")]
        public int? UniversidadId { get; set; }

        [Display(Name = "Posición")]
        [Required(ErrorMessage = "Ingrese la posición.")]
        [Range(1, int.MaxValue, ErrorMessage = "La posición debe ser mayor que cero.")]
        public int? Posicion { get; set; }

        [BindNever]
        public int? ResultadoId { get; set; }

        [BindNever]
        public int? DisciplinaOriginalId { get; set; }

        [BindNever]
        public EdicionOpcionViewModel Edicion { get; set; } = new();

        [BindNever]
        public IEnumerable<SelectListItem> Disciplinas { get; set; } = [];

        [BindNever]
        public IEnumerable<SelectListItem> Universidades { get; set; } = [];
    }
}
