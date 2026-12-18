using Microsoft.EntityFrameworkCore;
using RankingUTyP.Models.Entidades;

namespace RankingUTyP.Data
{
    public class RankingUTyPDbContext : DbContext
    {
        public RankingUTyPDbContext(DbContextOptions<RankingUTyPDbContext> options)
            : base(options)
        {
        }

        public DbSet<Universidad> Universidades => Set<Universidad>();
        public DbSet<Disciplina> Disciplinas => Set<Disciplina>();
        public DbSet<Edicion> Ediciones => Set<Edicion>();
        public DbSet<ResultadoEncuentro> Resultados => Set<ResultadoEncuentro>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            var resultado = modelBuilder.Entity<ResultadoEncuentro>();

            resultado.HasOne<Edicion>()
                .WithMany()
                .HasForeignKey(registro => registro.EdicionId)
                .IsRequired()
                .OnDelete(DeleteBehavior.NoAction);

            resultado.HasOne<Disciplina>()
                .WithMany()
                .HasForeignKey(registro => registro.DisciplinaId)
                .IsRequired()
                .OnDelete(DeleteBehavior.NoAction);

            resultado.HasOne<Universidad>()
                .WithMany()
                .HasForeignKey(registro => registro.UniversidadId)
                .IsRequired()
                .OnDelete(DeleteBehavior.NoAction);

            resultado.HasIndex(registro => new { registro.EdicionId, registro.DisciplinaId, registro.UniversidadId })
                .IsUnique();

            resultado.ToTable("ResultadosEncuentro", tabla =>
                tabla.HasCheckConstraint("CK_ResultadosEncuentro_Posicion", "Posicion > 0"));
        }
    }
}
