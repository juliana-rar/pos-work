using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace ultimatum.Data
{
    /// <summary>
    /// Runs the embedded <c>seed_tpv.sql</c> at startup. That script creates the
    /// stored procedures the app calls via FromSqlRaw/ExecuteSqlRaw (ObtenirComanda,
    /// AfegirComanda, ObtenirReserva, CrearReserva) — which EnsureCreated does not
    /// generate — and seeds demo data.
    ///
    /// The script is idempotent (CREATE OR ALTER for procedures; demo data guarded
    /// by IF NOT EXISTS), so running it on every boot is safe.
    /// </summary>
    public static class DatabaseSeed
    {
        // sqlcmd batch separator: a line containing only "GO" (case-insensitive).
        // It is a client directive, not T-SQL, so we split on it and send each
        // batch as its own command.
        private static readonly Regex BatchSeparator =
            new(@"^\s*GO\s*$", RegexOptions.IgnoreCase | RegexOptions.Multiline);

        public static async Task EnsureAsync(IServiceProvider services)
        {
            var db = services.GetRequiredService<ApplicationDbContext>();
            var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DatabaseSeed");

            var script = ReadEmbeddedScript();
            if (string.IsNullOrWhiteSpace(script))
            {
                logger.LogWarning("Embedded SQL seed 'seed_tpv.sql' not found; skipping database seeding.");
                return;
            }

            var batches = BatchSeparator.Split(script)
                .Where(b => !string.IsNullOrWhiteSpace(b));

            try
            {
                foreach (var batch in batches)
                {
                    await db.Database.ExecuteSqlRawAsync(batch);
                }
                logger.LogInformation("Applied embedded SQL seed (stored procedures + demo data).");
            }
            catch (Exception ex)
            {
                // Non-fatal: the app can still start; log so the cause is visible.
                logger.LogError(ex, "Failed to apply embedded SQL seed 'seed_tpv.sql'.");
            }
        }

        private static string? ReadEmbeddedScript()
        {
            var assembly = Assembly.GetExecutingAssembly();
            var resourceName = assembly.GetManifestResourceNames()
                .FirstOrDefault(n => n.EndsWith("seed_tpv.sql", StringComparison.OrdinalIgnoreCase));

            if (resourceName is null)
                return null;

            using var stream = assembly.GetManifestResourceStream(resourceName);
            if (stream is null)
                return null;

            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
    }
}
