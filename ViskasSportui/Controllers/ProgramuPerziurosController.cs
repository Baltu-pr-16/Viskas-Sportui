using Microsoft.AspNetCore.Mvc;

namespace ViskasSportui.Controllers // pakeiskite į savo projekto vardų erdvę
{
    // „Programų peržiūros valdiklis“ (4.1 pav.)
    public class ProgramuPerziurosController : Controller
    {
        public IActionResult Perziura() => View("~/Views/TreniruociuPlanavimoPosisteme/ProgramuSarasoLangas.cshtml");
        public IActionResult ProgramosInfo() => View("~/Views/TreniruociuPlanavimoPosisteme/ProgramosInformacijosLangas.cshtml");
    }
}
