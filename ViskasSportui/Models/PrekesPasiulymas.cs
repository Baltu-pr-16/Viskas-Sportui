using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ViskasSportui.Models;

// Esybė „Prekės pasiūlymas“, DB lentelė „prekes_pasiulymas“ (DB schema)
[Table("prekes_pasiulymas")]
public class PrekesPasiulymas
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("kaina", TypeName = "decimal(10,2)")]
    public decimal Kaina { get; set; }

    [Column("nuoroda")]
    [StringLength(2048)]
    public string Nuoroda { get; set; }

    // Stulpelio tipas „date“: saugoma tik surinkimo diena
    [Column("surinkimo_data", TypeName = "date")]
    public DateTime SurinkimoData { get; set; }

    [Column("prieinamumas")]
    public bool Prieinama { get; set; }

    // Ryšys „pateikia“ su lentele „internetine_parduotuve“
    [Column("fk_internetine_parduotuve")]
    public int ParduotuveId { get; set; }

    // Ryšys „turi_pasiulyma“ su lentele „sporto_preke“
    [Column("fk_sporto_preke")]
    public int PrekeId { get; set; }

    public InternetineParduotuve Parduotuve { get; set; }
    public SportoPreke Preke { get; set; }
}
