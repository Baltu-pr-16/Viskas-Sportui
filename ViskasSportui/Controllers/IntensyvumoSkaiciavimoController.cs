using Microsoft.AspNetCore.Mvc;

namespace ViskasSportui.Controllers // pakeiskite į savo projekto vardų erdvę
{
    // „Intensyvumo skaičiavimo valdiklis“ (4.1 pav.)
    public class IntensyvumoSkaiciavimoController : Controller
    {
        public IActionResult IntensyvumoSkaiciavimas() => View("~/Views/TreniruociuPlanavimoPosisteme/IntensyvumoSkaiciavimoLangas.cshtml");
        public IActionResult SkaiciavimoRezultatas() => View("~/Views/TreniruociuPlanavimoPosisteme/SkaiciavimoRezultatoLangas.cshtml");
    }
}
