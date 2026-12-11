using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ViskasSportui.Models;

// Esybė „Maršrutas“ (3.25 pav.), DB lentelė „marsrutas“ (4.2 pav.).
// Iš kurių kelio atkarpų sudarytas maršrutas, saugo tarpinė lentelė „marsruto_kelio_atkarpos“.
[Table("marsrutas")]
public class Marsrutas
{
    [Column("pradzios_platuma")]
    public double PradziosPlatuma { get; set; }

    [Column("pradzios_ilguma")]
    public double PradziosIlguma { get; set; }

    // Bendras maršruto ilgis kilometrais
    [Column("bendras_atstumas")]
    public double BendrasAtstumas { get; set; }

    [Column("sudarymo_data", TypeName = "date")]
    public DateTime SudarymoData { get; set; }

    [Key]
    [Column("id")]
    public int Id { get; set; }

    // Ryšys „veda į“: sporto vieta, iki kurios sudarytas maršrutas
    [Column("fk_sporto_vieta")]
    public int FkSportoVieta { get; set; }
}
