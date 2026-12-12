using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ViskasSportui.Models;

// DB lentelė „prekes_savybe“ (DB schema)
[Table("prekes_savybe")]
public class PrekesSavybe
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("fk_sporto_preke")]
    public int PrekeId { get; set; }

    [Column("pavadinimas")]
    [StringLength(100)]
    public string Pavadinimas { get; set; }

    // Reikšmė saugoma tekstu (varchar(255)), pvz. „620“ arba „M“
    [Column("reiksme")]
    [StringLength(255)]
    public string Reiksme { get; set; }

    // Matavimo vienetas nebūtinas (NULL)
    [Column("matavimo_vienetas")]
    [StringLength(30)]
    public string MatavimoVienetas { get; set; }
}
