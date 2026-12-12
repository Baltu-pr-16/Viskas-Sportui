using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ViskasSportui.Models;

// Ryšys „mėgsta“ tarp esybių „Naudotojas“ ir „Sporto renginys“ (3.25 pav.):
// renginiai, kuriuos naudotojas pažymėjo kaip dominančius.
// DB tarpinė lentelė „naudotojo_megstami_renginiai“ (4.2 pav.), pirminis raktas – abu stulpeliai.
[Table("naudotojo_megstami_renginiai")]
[PrimaryKey(nameof(FkSportoRenginys), nameof(FkNaudotojas))]
public class NaudotojoMegstamasRenginys
{
    [Column("fk_sporto_renginys")]
    public int FkSportoRenginys { get; set; }

    [Column("fk_naudotojas")]
    public int FkNaudotojas { get; set; }
}
