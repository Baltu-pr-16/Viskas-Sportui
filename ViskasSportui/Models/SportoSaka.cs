using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ViskasSportui.Models;

// Esybė „Sporto šaka“ (3.25 pav.), DB lentelė „sporto_saka“ (4.2 pav.).
// Šakos įvedamos pradiniais duomenimis, sistemoje jos tik skaitomos.
[Table("sporto_saka")]
public class SportoSaka
{
    [Column("pavadinimas")]
    public string Pavadinimas { get; set; }

    // Aprašymas nebūtinas (NULL)
    [Column("aprasymas")]
    public string Aprasymas { get; set; }

    [Key]
    [Column("id")]
    public int Id { get; set; }
}
