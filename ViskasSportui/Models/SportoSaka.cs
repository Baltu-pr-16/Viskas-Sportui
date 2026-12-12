using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ViskasSportui.Models;

// DB lentelė „sporto_saka“ (DB schema). Šakas tvarko sporto renginių posistemė,
// prekių posistemė jas tik skaito (prekė priklauso sporto šakai).
[Table("sporto_saka")]
public class SportoSaka
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("pavadinimas")]
    [StringLength(100)]
    public string Pavadinimas { get; set; }

    // Aprašymas nebūtinas (NULL)
    [Column("aprasymas")]
    public string Aprasymas { get; set; }
}
