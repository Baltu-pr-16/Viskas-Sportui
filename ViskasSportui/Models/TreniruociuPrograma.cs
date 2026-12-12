using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ViskasSportui.Models;

// Lentelė treniruociu_programa (esybė „Treniruočių programa“)
[Table("treniruociu_programa")]
public class TreniruociuPrograma
{
    public static readonly string[] SunkumoLygiai = { "Pradedantysis", "Vidutinis", "Pažengęs" };

    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("pavadinimas")]
    [Required(ErrorMessage = "Įveskite pavadinimą.")]
    [StringLength(150)]
    public string Pavadinimas { get; set; } = "";

    [Column("aprasymas")]
    public string? Aprasymas { get; set; }

    [Column("pratimai")]
    [Required(ErrorMessage = "Nurodykite pratimus.")]
    public string Pratimai { get; set; } = "";

    [Column("tikslas")]
    [Required(ErrorMessage = "Nurodykite tikslą.")]
    [StringLength(100)]
    public string Tikslas { get; set; } = "";

    [Column("sunkumo_lygis")]
    [Required(ErrorMessage = "Pasirinkite sunkumo lygį.")]
    [StringLength(50)]
    public string SunkumoLygis { get; set; } = "";

    [Column("trukme_savaitemis")]
    [Range(1, 104, ErrorMessage = "Trukmė turi būti 1–104 savaitės.")]
    public int TrukmeSavaitemis { get; set; }

    [Column("treniruociu_skaicius_per_savaite")]
    [Range(1, 14, ErrorMessage = "Treniruočių per savaitę turi būti 1–14.")]
    public int TreniruociuSkaiciusPerSavaite { get; set; }

    [Column("fk_sporto_saka")]
    public int FkSportoSaka { get; set; }

    [ForeignKey(nameof(FkSportoSaka))]
    public SportoSaka? SportoSaka { get; set; }

    public List<Treniruote> Treniruotes { get; set; } = new();
}
