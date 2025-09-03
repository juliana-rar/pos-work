using System.ComponentModel.DataAnnotations;
using static ultimatum.Components.Pages.Buffet;

namespace ultimatum.Data
{
    public class Carta
    {
        [Key]
        public int idcartaplat { get; set; }
        public string? nomplat { get; set; }
        public string? imatgeplat { get; set; }
        public int? quantitatplat { get; set; }
        public string? categoriaplat { get; set; }
        public string? alergenplat { get; set; }
        public decimal? preuplat { get; set; }
        public string? ingredientsplat { get; set; }
        public int? unitatplat { get; set; }






        //nvarchar es string
        // Relación con `DETALLCOMANDA`
        public List<Detallcomanda>? DetallComanda { get; set; }
    }
}
