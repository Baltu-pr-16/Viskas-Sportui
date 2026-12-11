using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ViskasSportui.Models;

// Esybė „Naudotojas“ (3.25 pav.), DB lentelė „naudotojas“ (4.2 pav.)
[Table("naudotojas")]
public class Naudotojas
{
    [Column("vardas")]
    public string Vardas { get; set; }

    [Column("el_pastas")]
    public string ElPastas { get; set; }

    // Saugomas ne pats slaptažodis, o jo maiša
    [Column("slaptazodis")]
    public string Slaptazodis { get; set; }

    [Column("registracijos_data", TypeName = "date")]
    public DateTime RegistracijosData { get; set; }

    // Vieta nebūtina (NULL)
    [Column("vieta")]
    public string Vieta { get; set; }

    // Ryšys „turi rolę“: DB saugomas rolės numeris (1 arba 2)
    [Column("fk_naudotojo_role")]
    public NaudotojoRole Role { get; set; }

    [Key]
    [Column("id")]
    public int Id { get; set; }
}
