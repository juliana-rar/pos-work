using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using static ultimatum.Components.Pages.Buffet;

namespace ultimatum.Data
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
    {
        public virtual DbSet<Comanda> Comanda { get; set; }
        public virtual DbSet<Taula> Taula { get; set; }
        public virtual DbSet<Carta> Carta { get; set; }
        public virtual DbSet<Detallcomanda> Detallcomanda { get; set; }
        public DbSet<Reserva> Reserva { get; set; }


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder); // Llama a la implementación base
            modelBuilder.Entity<JoinComanda>()
            .Property(j => j.preuplat)
            .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<JoinComanda>().HasNoKey();

            modelBuilder.Entity<Carta>()
                .Property(c => c.preuplat)
                .HasPrecision(18, 2);  // 18 precisio total, 2 es la escala en decimals
        }
    }
}
