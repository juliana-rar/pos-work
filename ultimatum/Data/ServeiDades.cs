using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ultimatum.Data
{
    public class ServeiDades
    {
        private readonly ApplicationDbContext _context;
        public ServeiDades(ApplicationDbContext context)
        {
            _context = context;
        }
        public string idusuariautenticat { get; set; } = "";
        public int idtaulanumero = 0;

        public async Task<List<Carta>> ObtenirCartaAsync()
        {
            return await _context.Carta.ToListAsync();
        }
        public async Task AdminCrearPlatAsync(string nomcarta, decimal preu, string imatge, string categoriaplat, string alergenplat, string ingredientsplat, int unitatPlat)
        {
            var paramNomCarta = new SqlParameter("@nomcarta", nomcarta);
            var paramPreu = new SqlParameter("@preu", preu);
            var paramidusuari = new SqlParameter("@idusuari", idusuariautenticat);
            var paramimatge = new SqlParameter("@imatge", imatge);
            var paramcategoriaplat = new SqlParameter("@categoriaplat", categoriaplat);
            var paramalergenplat = new SqlParameter("@alergenplat", alergenplat);
            var paramingredientsplat = new SqlParameter("@ingredientsplat", ingredientsplat);
            var paramunitatplat = new SqlParameter("@unitatplat", unitatPlat);
            await _context.Database.ExecuteSqlRawAsync("EXEC AdminCrearPlat @nomcarta, @preu, @idusuari, @imatge, @categoriaplat, @alergenplat, @ingredientsplat, @unitatplat", paramNomCarta, paramPreu, paramidusuari, paramimatge, paramcategoriaplat, paramalergenplat, paramingredientsplat, paramunitatplat);
        }
        public async Task AdminEsborrarPlatAsync(int idcartaplat)
        {
            var paramIdCartaplat = new SqlParameter("@idcartaplat", idcartaplat);
            var paramidusuari = new SqlParameter("@idusuari", idusuariautenticat);

            await _context.Database.ExecuteSqlRawAsync("EXEC AdminEsborrarPlat @idcartaplat, @idusuari", paramIdCartaplat, paramidusuari);
        }
        public async Task AdminEditarPreuPlatAsync(int idcartaplat, decimal noupreu)
        {
            var paramIdCartaplat = new SqlParameter("@idcartaplat", idcartaplat);
            var paramNouPreu = new SqlParameter("@noupreu", noupreu);

            await _context.Database.ExecuteSqlRawAsync("EXEC AdminEditarPreuPlat @idcartaplat, @noupreu", paramIdCartaplat, paramNouPreu);
        }
        public async Task BorrarComandaAsync(int idcomanda)
        {
            var paramidcomanda = new SqlParameter("@idcomanda", idcomanda);

            await _context.Database.ExecuteSqlRawAsync("EXEC BorrarComanda @idcomanda", paramidcomanda);
        }
        public async Task AfegirComandaAsync(int idcartaplat, int quantitatplat, int idtaulanumero, int numeroronda)
        {
            var paramidcartaplat = new SqlParameter("@idcartaplat", idcartaplat);
            var paramquantitatplat = new SqlParameter("@quantitatplat", quantitatplat);
            var paramidtaulanumero = new SqlParameter("@idtaulanumero", idtaulanumero);

            var paramnumeroronda = new SqlParameter("@numeroronda", numeroronda);

            await _context.Database.ExecuteSqlRawAsync(
                "EXEC AfegirComanda @idcartaplat, @quantitatplat, @idtaulanumero, @numeroronda",
                paramidcartaplat, paramquantitatplat, paramidtaulanumero, paramnumeroronda
            );
        }
        public async Task<List<Comanda>> ObtenirComandaAsync()
        {
            try
            {
                var paramidusuari = "4d8bbb58-cb24-4d50-8484-34114314424d"; // new SqlParameter("@idusuari", idusuariautenticat);
                //var paramidtaulanumero = new SqlParameter("@idtaulanumero", idusuariautenticat);
                var comandas = await _context.Comanda
                    .FromSqlRaw("EXEC ObtenirComanda @idusuari", new SqlParameter("@idusuari", paramidusuari))
                    .ToListAsync();
                //.FromSqlRaw("EXEC ObtenirComanda @idusuari", paramidusuari)
                //.ToListAsync();

                return comandas;
            }
            catch (SqlException ex)
            {
                Console.WriteLine($"Error SQL en ObtenirComandaAsync: {ex.Message}");
                Console.WriteLine($"Detalles del error: {ex.StackTrace}");
                return new List<Comanda>(); // Retornar lista buida si hi ha error
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error inesperado en ObtenirComandaAsync: {ex.Message}");
                Console.WriteLine($"Detalles del error: {ex.StackTrace}");
                return new List<Comanda>();
            }
        }





        public async Task<bool> ValidarMesaAsync(int idtaulanumero)
        {
            var param = new SqlParameter("@idtaulanumero", idtaulanumero);
            var existe = await _context.Taula
                .FromSqlRaw("SELECT * FROM TAULA WHERE idtaulanumero = @idtaulanumero", param)
                .AnyAsync();
            return existe;
        }
        public async Task InsertarTaulaAsync(int idtaulanumero)
        {
            try
            {
                var paramIdTaula = new SqlParameter("@idtaulanumero", idtaulanumero);
                await _context.Database.ExecuteSqlRawAsync("EXEC InsertarTaula @idtaulanumero", paramIdTaula);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error al insertar mesa: {ex.Message}");
                throw;
            }
        }
        public async Task<Taula> ObtenirTaulaAsync(int taulanumero)
        {
            var paramtaulanumero = new SqlParameter("@idtaulanumero", taulanumero);

            var taulas = await _context.Taula
                .FromSqlRaw("EXEC ObtenirTaula @idtaulanumero", paramtaulanumero)
                .ToListAsync();

            return taulas.FirstOrDefault();
        }







    }
}

