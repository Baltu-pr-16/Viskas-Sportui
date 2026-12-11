using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ViskasSportui.Models;

// Esybė „Sporto vieta“ (3.25 pav.), DB lentelė „sporto_vieta“ (4.2 pav.)
[Table("sporto_vieta")]
public class SportoVieta
{
    [Column("pavadinimas")]
    public string Pavadinimas { get; set; }

    // Aprašymas nebūtinas (NULL)
    [Column("aprasymas")]
    public string Aprasymas { get; set; }

    [Column("adresas")]
    public string Adresas { get; set; }

    [Column("platuma")]
    public double Platuma { get; set; }

    [Column("ilguma")]
    public double Ilguma { get; set; }

    [Column("tipas")]
    public string Tipas { get; set; }

    [Key]
    [Column("id")]
    public int Id { get; set; }
}
