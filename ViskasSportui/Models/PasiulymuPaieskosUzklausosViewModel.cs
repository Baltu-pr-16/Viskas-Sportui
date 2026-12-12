using System.ComponentModel.DataAnnotations;

namespace ViskasSportui.Models;

// Prekės pasirinkimo ir palyginimo kriterijai, įvedami Prekės pasirinkimo formos lange
public class PasiulymuPaieskosUzklausosViewModel
{
    // Pasirenkama esama katalogo prekė (pasiūlymų surinkimas prekių nekuria)
    [Display(Name = "Sporto prekė")]
    [Range(1, int.MaxValue, ErrorMessage = "Pasirinkite sporto prekę.")]
    public int PrekeId { get; set; }

    [Display(Name = "Rodyti tik prieinamas prekes")]
    public bool TikPrieinamos { get; set; }

    [Display(Name = "Didžiausia kaina (€)")]
    [Range(0, 99999999, ErrorMessage = "Kaina turi būti teigiamas skaičius.")]
    public decimal? DidziausiaKaina { get; set; }

    // „didejanciai“ – pigiausi pirmi, „mazejanciai“ – brangiausi pirmi
    [Display(Name = "Rikiuoti pagal kainą")]
    public string Rikiavimas { get; set; } = "didejanciai";
}
