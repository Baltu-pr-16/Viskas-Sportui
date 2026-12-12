using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ViskasSportui.Models;

// DB lentelė „internetine_parduotuve“ (DB schema)
[Table("internetine_parduotuve")]
public class InternetineParduotuve
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("pavadinimas")]
    [StringLength(100)]
    public string Pavadinimas { get; set; }

    [Column("svetaines_adresas")]
    [StringLength(2048)]
    public string SvetainesAdresas { get; set; }

    // Aprašymas nebūtinas (NULL)
    [Column("aprasymas")]
    public string Aprasymas { get; set; }

    public ICollection<PrekesPasiulymas> Pasiulymai { get; set; } = new List<PrekesPasiulymas>();
}
