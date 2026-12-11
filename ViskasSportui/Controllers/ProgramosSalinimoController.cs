using Microsoft.AspNetCore.Mvc;

namespace ViskasSportui.Controllers // pakeiskite į savo projekto vardų erdvę
{
    // „Programos šalinimo valdiklis“ (4.1 pav.)
    public class ProgramosSalinimoController : Controller
    {
        public IActionResult Istrinti() => View("~/Views/TreniruociuPlanavimoPosisteme/SalinimoPatvirtinimoLangas.cshtml");
    }
}
