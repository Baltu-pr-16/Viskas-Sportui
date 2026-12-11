using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ViskasSportui.Models;

namespace ViskasSportui.Controllers;

// „Naudotojų paskyrų valdiklis“ (analizės diagramos 3.36–3.38, architektūra 4.1 pav.).
// Naudotojai saugomi DB lentelėje „naudotojas“, prisijungęs naudotojas – sesijoje.
public class NaudotojuPaskyruController : Controller
{
    private ViskasSportuiDb db;

    // Slaptažodžiai DB saugomi ne atviru tekstu, o maiša (standartinė ASP.NET klasė)
    private PasswordHasher<Naudotojas> slaptazodziuMaisa = new PasswordHasher<Naudotojas>();

    public NaudotojuPaskyruController(ViskasSportuiDb db)
    {
        this.db = db;
    }

    // Pagrindinis langas
    public IActionResult Pagrindinis()
    {
        return View("~/Views/SisteminiuFunkcijuPosisteme/PagrindinisLangas.cshtml");
    }

    // Registracijos langas (3.12 pav.).
    // Langas pats parodo, kad funkcija prieinama tik svečiui.
    public IActionResult Registracija()
    {
        return View("~/Views/SisteminiuFunkcijuPosisteme/RegistracijosLangas.cshtml");
    }

    [HttpPost]
    public IActionResult Registracija(string vardas, string elPastas, string vieta, string slaptazodis, string slaptazodisPakartoti)
    {
        // Registruotis gali tik svečias
        if (HttpContext.Session.GetString("Role") != null)
        {
            return View("~/Views/SisteminiuFunkcijuPosisteme/RegistracijosLangas.cshtml");
        }

        // Tikrinami registracijos duomenys
        if (string.IsNullOrWhiteSpace(vardas) || string.IsNullOrWhiteSpace(elPastas) || string.IsNullOrWhiteSpace(slaptazodis))
        {
            ViewBag.Klaida = "Registracija nepavyko: įveskite vardą, el. paštą ir slaptažodį.";
        }
        else if (slaptazodis != slaptazodisPakartoti)
        {
            ViewBag.Klaida = "Registracija nepavyko: slaptažodžiai nesutampa.";
        }
        else if (vardas.Length > 100 || elPastas.Length > 255 || (vieta != null && vieta.Length > 255))
        {
            ViewBag.Klaida = "Registracija nepavyko: per ilgas vardas, el. paštas arba vieta.";
        }
        else if (RastiPagalElPasta(elPastas) != null)
        {
            ViewBag.Klaida = "Registracija nepavyko: naudotojas su tokiu el. paštu jau yra.";
        }
        else
        {
            // Sukuriama naudotojo paskyra
            Naudotojas naudotojas = new Naudotojas();
            naudotojas.Vardas = vardas;
            naudotojas.ElPastas = elPastas;
            naudotojas.Vieta = vieta;
            naudotojas.RegistracijosData = DateTime.Today;
            naudotojas.Role = NaudotojoRole.Registruotas;
            naudotojas.Slaptazodis = slaptazodziuMaisa.HashPassword(naudotojas, slaptazodis);

            db.Naudotojai.Add(naudotojas);
            db.SaveChanges();
            ViewBag.Sekme = "Registracija sėkminga. Dabar galite prisijungti.";
        }

        // Po registracijos liekama registracijos lange
        return View("~/Views/SisteminiuFunkcijuPosisteme/RegistracijosLangas.cshtml");
    }

    // Prisijungimo langas (3.13 pav.)
    public IActionResult Prisijungimas()
    {
        return View("~/Views/SisteminiuFunkcijuPosisteme/PrisijungimoLangas.cshtml");
    }

    [HttpPost]
    public IActionResult Prisijungimas(string elPastas, string slaptazodis)
    {
        // Prisijungti gali tik svečias. Prisijungusiam langas parodo, kad funkcija neprieinama.
        if (HttpContext.Session.GetString("Role") != null)
        {
            return View("~/Views/SisteminiuFunkcijuPosisteme/PrisijungimoLangas.cshtml");
        }

        // Tikrinami prisijungimo duomenys pagal naudotojo paskyrą DB
        Naudotojas naudotojas = RastiPagalElPasta(elPastas);
        if (!SlaptazodisTeisingas(naudotojas, slaptazodis))
        {
            ViewBag.Klaida = "Prisijungti nepavyko: neteisingas el. paštas arba slaptažodis.";
            return View("~/Views/SisteminiuFunkcijuPosisteme/PrisijungimoLangas.cshtml");
        }

        // Naudotojas prijungiamas: jo id ir rolė įrašomi į sesiją ir pateikiamas pagrindinis langas.
        // Rolė įrašoma tekstu „Registruotas“ arba „Administratorius“ – ją tikrina valdikliai ir langai.
        HttpContext.Session.SetInt32("NaudotojoId", naudotojas.Id);
        HttpContext.Session.SetString("Role", naudotojas.Role.ToString());
        return RedirectToAction("Pagrindinis");
    }

    // Atsijungimas (3.14 pav.): sesija užbaigiama ir pateikiamas viešas pagrindinis langas
    [HttpPost]
    public IActionResult Atsijungti()
    {
        HttpContext.Session.Clear();
        return RedirectToAction("Pagrindinis");
    }

    // Tikrina, ar įvestas slaptažodis atitinka DB saugomą maišą.
    // Maišos atgal į slaptažodį paversti negalima, todėl PasswordHasher
    // įvestą slaptažodį užkoduoja tuo pačiu būdu ir palygina rezultatus.
    private bool SlaptazodisTeisingas(Naudotojas naudotojas, string slaptazodis)
    {
        if (naudotojas == null)
        {
            return false;
        }
        if (string.IsNullOrEmpty(slaptazodis))
        {
            return false;
        }

        PasswordVerificationResult patikra = slaptazodziuMaisa.VerifyHashedPassword(naudotojas, naudotojas.Slaptazodis, slaptazodis);
        if (patikra == PasswordVerificationResult.Success)
        {
            return true;
        }
        return false;
    }

    // Suranda naudotoją pagal el. paštą. Jei tokio nėra, grąžina null.
    private Naudotojas RastiPagalElPasta(string elPastas)
    {
        foreach (Naudotojas naudotojas in db.Naudotojai.ToList())
        {
            if (string.Equals(naudotojas.ElPastas, elPastas, StringComparison.OrdinalIgnoreCase))
            {
                return naudotojas;
            }
        }
        return null;
    }
}
