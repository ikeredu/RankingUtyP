namespace RankingUTyP.Models.Entidades
{
    public class ResultadoEncuentro
    {
        public int Id { get; init; }
        public int EdicionId { get; init; }
        public int DisciplinaId { get; set; }
        public int UniversidadId { get; set; }
        public int Posicion { get; set; }
    }
}
