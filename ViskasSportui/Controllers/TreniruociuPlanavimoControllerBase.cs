using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ViskasSportui.Controllers;

// Bendra treniruočių planavimo posistemės valdiklių bazė: aktoriaus „Registruotas naudotojas“ patikra
// ir langų (View) kelių sudarymas. Visus priklausomus nuo prisijungimo būdo dalykus keisk tik čia.
public abstract class TreniruociuPlanavimoControllerBase : Controller
{
    protected static string Vaizdas(string pavadinimas) =>
        $"~/Views/TreniruociuPlanavimoPosisteme/{pavadinimas}.cshtml";

    // Prisijungusio naudotojo id: iš Claims (cookie autentifikacija), jei nėra – iš Session["NaudotojoId"].
    protected int? NaudotojoId()
    {
        if (int.TryParse(User?.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
            return id;
        try { return HttpContext.Session.GetInt32("NaudotojoId"); }
        catch (InvalidOperationException) { return null; } // Session nesukonfigūruota
    }

    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (NaudotojoId() == null)
            // Pakeisk veiksmo/valdiklio pavadinimus pagal NaudotojuPaskyruController prisijungimo metodą
            context.Result = RedirectToAction("Prisijungti", "NaudotojuPaskyru");
        base.OnActionExecuting(context);
    }
}
