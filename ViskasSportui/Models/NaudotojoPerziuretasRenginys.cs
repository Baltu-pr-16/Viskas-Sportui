using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ViskasSportui.Models;

// Ryšys „peržiūri“ tarp esybių „Naudotojas“ ir „Sporto renginys“ (3.25 pav.):
// naudotojo peržiūrėtų renginių istorija, naudojama rekomendacijoms.
// DB tarpinė lentelė „naudotojo_perziureti_renginiai“ (4.2 pav.), pirminis raktas – abu stulpeliai.
[Table("naudotojo_perziureti_renginiai")]
[PrimaryKey(nameof(FkSportoRenginys), nameof(FkNaudotojas))]
public class NaudotojoPerziuretasRenginys
{
    [Column("fk_sporto_renginys")]
    public int FkSportoRenginys { get; set; }

    [Column("fk_naudotojas")]
    public int FkNaudotojas { get; set; }
}
