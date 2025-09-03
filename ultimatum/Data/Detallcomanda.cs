using System.ComponentModel.DataAnnotations;

namespace ultimatum.Data
{
    public class Detallcomanda
    {
        [Key]
        public int iddetallcomanda { get; set; }
        public int idcomanda { get; set; }
        public int idcartaplat { get; set; }
        public int numeroronda { get; set; }
        public int? quantitatcomanda { get; set; }

        // Relaciones amb comanda i carta
        public Comanda? Comanda { get; set; }
        public Carta? Carta { get; set; }
    }
}
