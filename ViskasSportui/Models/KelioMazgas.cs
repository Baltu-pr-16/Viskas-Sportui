using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ViskasSportui.Models;

// Esybė „Kelio mazgas“ (3.25 pav.), DB lentelė „kelio_mazgas“ (4.2 pav.).
// Kelių grafo taškas, naudojamas maršrutų paieškai.
[Table("kelio_mazgas")]
public class KelioMazgas
{
    [Column("platuma")]
    public double Platuma { get; set; }

    [Column("ilguma")]
    public double Ilguma { get; set; }

    [Key]
    [Column("id")]
    public int Id { get; set; }
}
