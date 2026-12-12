using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ViskasSportui.Models;

[Table("sporto_saka")]
public class SportoSaka
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("pavadinimas")]

    // Aprašymas nebūtinas (NULL)
    [Column("aprasymas")]
}
