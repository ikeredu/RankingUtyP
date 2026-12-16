namespace RankingUTyP.Models
{
    public class ConsultaResultadosViewModel
    {
        public IReadOnlyList<EdicionOpcionViewModel> Ediciones { get; set; } = [];
        public int? EdicionSeleccionadaId { get; set; }

        public IReadOnlyList<DisciplinaOpcionViewModel> Disciplinas { get; set; } = [];
        public int? DisciplinaSeleccionadaId { get; set; }

        public IReadOnlyList<PosicionEncuentroViewModel> Posiciones { get; set; } = [];
    }
}
