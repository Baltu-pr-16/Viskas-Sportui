using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ViskasSportui.Models;

// Lentelė treniruote (esybė „Treniruotė“)
[Table("treniruote")]
public class Treniruote
{
    public static readonly string[] IntensyvumoLygiai = { "Žemas", "Vidutinis", "Aukštas" };

    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("pavadinimas")]
    [Required(ErrorMessage = "Įveskite pavadinimą.")]
    [StringLength(150)]
    public string Pavadinimas { get; set; } = "";

    [Column("tikslas")]
    [StringLength(100)]
    public string? Tikslas { get; set; }

    [Column("trukme_minutemis")]
    [Range(1, 600, ErrorMessage = "Trukmė turi būti 1–600 minučių.")]
    public int TrukmeMinutemis { get; set; }

    [Column("aprasymas")]
    public string? Aprasymas { get; set; }

    [Column("intensyvumas")]
    [Required(ErrorMessage = "Pasirinkite intensyvumą.")]
    [StringLength(50)]
    public string Intensyvumas { get; set; } = "";

    [Column("sudarymo_data")]
    public DateTime SudarymoData { get; set; }

    // Naudotojo (lentelė naudotojas) id. Be navigacinės savybės, kad nepriklausytume nuo Naudotojas klasės detalių.
    [Column("fk_naudotojas")]
    public int FkNaudotojas { get; set; }

    [Column("fk_treniruociu_programa")]
    public int? FkTreniruociuPrograma { get; set; }

    [ForeignKey(nameof(FkTreniruociuPrograma))]
    public TreniruociuPrograma? TreniruociuPrograma { get; set; }
}
