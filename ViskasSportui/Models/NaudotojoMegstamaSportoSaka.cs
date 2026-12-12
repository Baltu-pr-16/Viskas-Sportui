using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ViskasSportui.Models;

// Ryšys „domisi“ tarp esybių „Naudotojas“ ir „Sporto šaka“ (3.25 pav.):
// naudotojo mėgstamos sporto šakos, naudojamos rekomendacijoms.
// DB tarpinė lentelė „naudotojo_megstamos_sporto_sakos“ (4.2 pav.), pirminis raktas – abu stulpeliai.
[Table("naudotojo_megstamos_sporto_sakos")]
[PrimaryKey(nameof(FkSportoSaka), nameof(FkNaudotojas))]
public class NaudotojoMegstamaSportoSaka
{
    [Column("fk_sporto_saka")]
    public int FkSportoSaka { get; set; }

    [Column("fk_naudotojas")]
    public int FkNaudotojas { get; set; }
}
