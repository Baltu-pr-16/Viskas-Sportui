#nullable enable
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ViskasSportui.Models;

// Lentelė sporto_saka. Jei šią klasę jau turi kolega (Pijus) – ištrink šį failą ir naudok jo.
[Table("sporto_saka")]
public class SportoSaka
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("pavadinimas")]
    public string Pavadinimas { get; set; } = "";

    [Column("aprasymas")]
    public string? Aprasymas { get; set; }
}