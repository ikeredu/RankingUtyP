using RankingUTyP.Models;

namespace RankingUTyP.Data
{
    public static class EdicionesDemo
    {
        public static IReadOnlyList<EdicionOpcionViewModel> Disponibles { get; } =
        [
            new() { Id = 1, Nombre = "Edición", Anio = 2026 },
            new() { Id = 2, Nombre = "Edición", Anio = 2025 },
            new() { Id = 3, Nombre = "Edición", Anio = 2024 },
            new() { Id = 4, Nombre = "Edición", Anio = 2023 },
            new() { Id = 5, Nombre = "Edición", Anio = 2015 },
            new() {Id = 6, Nombre = "Edición", Anio = 2014}
        ];
    }
}
