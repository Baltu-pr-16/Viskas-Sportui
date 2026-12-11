using Microsoft.AspNetCore.Mvc;

namespace ViskasSportui.Controllers // pakeiskite į savo projekto vardų erdvę
{
    // „Programos redagavimo valdiklis“ (4.1 pav.)
    public class ProgramosRedagavimoController : Controller
    {
        public IActionResult Redaguoti() => View("~/Views/TreniruociuPlanavimoPosisteme/ProgramosRedagavimoLangas.cshtml");
        public IActionResult RedagavimoPatvirtinimas() => View("~/Views/TreniruociuPlanavimoPosisteme/RedagavimoPatvirtinimoLangas.cshtml");
    }
}
