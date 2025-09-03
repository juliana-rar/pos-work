using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ultimatum.Data
{
    public class Comanda
    {
        [Key]
        public int idcomanda { get; set; }
        public int numerocomanda { get; set; }
        public DateTime datacomanda{ get; set; }
        public bool estatcomanda{ get; set; }
        public int idtaulanumero { get; set; }

        public int? platscomanda { get; set; }

        //public virtual Taula? Taula { get; set; }

        //public List<Carta> PlatosSolicitados { get; set; } = new List<Carta>();



        //public Detallcomanda? Detallcomanda { get; set; }

        //public List<Detallcomanda> detallcomanda { get; set; }

    }
}
