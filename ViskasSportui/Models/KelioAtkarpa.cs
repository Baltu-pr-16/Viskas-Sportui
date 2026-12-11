using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ViskasSportui.Models;

// Esybė „Kelio atkarpa“ (3.25 pav.), DB lentelė „kelio_atkarpa“ (4.2 pav.).
// Kelių grafo jungtis tarp dviejų mazgų ir jos ilgis kilometrais.
[Table("kelio_atkarpa")]
public class KelioAtkarpa
{
    [Column("atstumas")]
    public double Atstumas { get; set; }

    [Key]
    [Column("id")]
    public int Id { get; set; }

    // Ryšys „prasideda“: mazgas, kuriame atkarpa prasideda
    [Column("fk_pradzios_mazgas")]
    public int FkPradziosMazgas { get; set; }

    // Ryšys „baigiasi“: mazgas, kuriame atkarpa baigiasi
    [Column("fk_pabaigos_mazgas")]
    public int FkPabaigosMazgas { get; set; }
}
