using System.ComponentModel.DataAnnotations;

namespace ultimatum.Data
{
    public class Taula
    {
        [Key]
        public int idtaulanumero { get; set; }
        public int? taulanumero { get; set; }
        
        public int? quantitattaula { get; set; }
        public decimal? totalpagartaula { get; set; }
        public int? capacitattaula { get; set; }
        public int? formataula { get; set; }


        public decimal? pagamenttaula { get; set; }
        public decimal? Canvi => pagamenttaula - totalpagartaula;


        // Relación amb comanda
        public List<Comanda>? Comandas { get; set; }
    }
}
//idtaula sigui usuari!