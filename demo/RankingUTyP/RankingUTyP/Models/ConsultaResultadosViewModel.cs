namespace RankingUTyP.Models
{
    public class ConsultaResultadosViewModel
    {
        public required EdicionOpcionViewModel Edicion { get; init; }
        public IReadOnlyList<DisciplinaOpcionViewModel> Disciplinas { get; init; } = [];
        public int? DisciplinaSeleccionadaId { get; init; }
        public bool DisciplinaNoDisponible { get; init; }
        public IReadOnlyList<PosicionEncuentroViewModel> Posiciones { get; init; } = [];
    }
}
