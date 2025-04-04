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

        //nouuu ?!?!
        //public async Task<List<Comanda>> ObtenirComandaAsync()
        //{
        //    return await Comanda.FromSqlRaw("EXEC ObtenirComanda").ToListAsync();
        //}
    }
}
