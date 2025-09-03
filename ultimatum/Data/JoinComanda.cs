namespace ultimatum.Data
{
    public class JoinComanda
    {
        /*Entity Framework no pot executar la consulta amb FromSqlRaw<JoinComanda>() perquè JoinComanda no està registrat com a entitat al teu DbContext (ApplicationDbContext).

Però com que JoinComanda no és una taula real, no cal (ni vols) que sigui un DbSet. És només una classe per mapejar el resultat d’un JOIN o Stored Procedure.*/
        //Comanda
        public int idcomanda { get; set; }
        public int numerocomanda { get; set; }
        public DateTime datacomanda { get; set; }
        public bool estatcomanda { get; set; }
        public int? platscomanda { get; set; }

        //Detallcomanda
        public int iddetallcomanda { get; set; }
        public int? quantitatcomanda { get; set; }
        public int numeroronda { get; set; }


        //Carta
        public int idcartaplat { get; set; }

        public string? nomplat { get; set; }
        public string? imatgeplat { get; set; }
        public int? quantitatplat { get; set; }
        public string? categoriaplat { get; set; }
        public string? alergenplat { get; set; }
        public decimal? preuplat { get; set; }
        public string? ingredientsplat { get; set; }
        public int? unitatplat { get; set; }

        //Taula
        public int? idtaulanumero { get; set; }
        public decimal totalplat => (quantitatcomanda ?? 0) * (preuplat ?? 0);


    }
}
