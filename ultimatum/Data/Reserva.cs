using System.ComponentModel.DataAnnotations;
namespace ultimatum.Data
{
    public class Reserva
    {
        [Key]
        public int idreserva { get; set; }
        public required string nomreserva { get; set; }
        public string? correureserva { get; set; }

        public string? telefonreserva { get; set; }
        public DateTime datareserva { get; set; }

        public string? horarireserva { get; set; }
        [Range(1, 100)]
        public int quantitatreserva { get; set; }
        public string? observacionsreserva { get; set; }
    }
}
