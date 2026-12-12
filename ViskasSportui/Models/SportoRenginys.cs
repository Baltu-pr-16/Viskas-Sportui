using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ViskasSportui.Models;

// Esybė „Sporto renginys“ (3.25 pav.), DB lentelė „sporto_renginys“ (4.2 pav.)
[Table("sporto_renginys")]
public class SportoRenginys
{
    [Column("pavadinimas")]
    public string Pavadinimas { get; set; }

    [Column("aprasymas")]
    public string Aprasymas { get; set; }

    [Column("pradzios_data", TypeName = "date")]
    public DateTime PradziosData { get; set; }

    [Column("pabaigos_data", TypeName = "date")]
    public DateTime PabaigosData { get; set; }

    [Column("vieta")]
    public string Vieta { get; set; }

    [Key]
    [Column("id")]
    public int Id { get; set; }

    // Ryšys „priklauso“: sporto šaka, kuriai priklauso renginys
    [Column("fk_sporto_saka")]
    public int FkSportoSaka { get; set; }

    // Renginys jau įvyko, jei praėjo jo pabaigos data
    public bool JauIvyko()
    {
        return PabaigosData.Date < DateTime.Today;
    }

    // Renginio datos tekstu: viena data arba „pradžia – pabaiga“, jei renginys trunka kelias dienas
    public string Datos()
    {
        if (PabaigosData.Date == PradziosData.Date)
        {
            return PradziosData.ToString("yyyy-MM-dd");
        }
        return PradziosData.ToString("yyyy-MM-dd") + " – " + PabaigosData.ToString("yyyy-MM-dd");
    }
}
