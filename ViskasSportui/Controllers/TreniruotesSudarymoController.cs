using Microsoft.AspNetCore.Mvc;

namespace ViskasSportui.Controllers // pakeiskite į savo projekto vardų erdvę
{
    // „Treniruotės sudarymo valdiklis“ (4.1 pav.)
    public class TreniruotesSudarymoController : Controller
    {
        public IActionResult Sudaryti() => View("~/Views/TreniruociuPlanavimoPosisteme/TreniruotesSudarymoLangas.cshtml");
        public IActionResult TreniruotesPlanas() => View("~/Views/TreniruociuPlanavimoPosisteme/TreniruotesPlanoLangas.cshtml");
    }
}
