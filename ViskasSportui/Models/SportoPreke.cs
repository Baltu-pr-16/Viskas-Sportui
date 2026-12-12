using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ViskasSportui.Models;

// Esybė „Sporto prekė“, DB lentelė „sporto_preke“ (DB schema)
[Table("sporto_preke")]
public class SportoPreke
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("pavadinimas")]
    [Display(Name = "Pavadinimas")]
    [Required(ErrorMessage = "Nurodykite prekės pavadinimą.")]
    [StringLength(150, ErrorMessage = "Pavadinimas negali viršyti 150 simbolių.")]
    public string Pavadinimas { get; set; }

    [Column("gamintojas")]
    [Display(Name = "Gamintojas")]
    [Required(ErrorMessage = "Nurodykite gamintoją.")]
    [StringLength(100, ErrorMessage = "Gamintojas negali viršyti 100 simbolių.")]
    public string Gamintojas { get; set; }

    // Modelis nebūtinas (NULL)
    [Column("modelis")]
    [Display(Name = "Modelis")]
    [StringLength(100, ErrorMessage = "Modelis negali viršyti 100 simbolių.")]
    public string Modelis { get; set; }

    // Aprašymas nebūtinas (NULL)
    [Column("aprasymas")]
    [Display(Name = "Aprašymas")]
    public string Aprasymas { get; set; }

    [Column("kategorija")]
    [Display(Name = "Kategorija")]
    [Required(ErrorMessage = "Nurodykite kategoriją.")]
    [StringLength(100, ErrorMessage = "Kategorija negali viršyti 100 simbolių.")]
    public string Kategorija { get; set; }

    // Ryšys „priklauso_preke“ su lentele „sporto_saka“
    [Column("fk_sporto_saka")]
    [Display(Name = "Sporto šaka")]
    [Range(1, int.MaxValue, ErrorMessage = "Pasirinkite sporto šaką.")]
    public int SportoSakaId { get; set; }

    [ForeignKey(nameof(SportoSakaId))]
    public SportoSaka SportoSaka { get; set; }

    // Ryšiai „turi_savybe“ ir „turi_pasiulyma“
    public ICollection<PrekesSavybe> Savybes { get; set; } = new List<PrekesSavybe>();
    public ICollection<PrekesPasiulymas> Pasiulymai { get; set; } = new List<PrekesPasiulymas>();
}
