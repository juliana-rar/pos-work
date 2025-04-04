using System.ComponentModel.DataAnnotations;

namespace ultimatum.Data
{
    public class Taula
    {
        [Key]
        public int idtaulanumero { get; set; }
        public int taulanumero { get; set; }
        public int? quantitattaula { get; set; }

        // Relación amb comanda
        public List<Comanda>? Comandas { get; set; }
    }
}
//idtaula sigui usuari!