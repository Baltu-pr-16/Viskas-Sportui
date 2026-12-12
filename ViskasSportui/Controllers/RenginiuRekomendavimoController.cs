using Microsoft.AspNetCore.Mvc;
using ViskasSportui.Models;

namespace ViskasSportui.Controllers;

// „Renginių rekomendavimo valdiklis“ (panaudojimo atvejis „Rekomenduoti renginį“, architektūra 4.1 pav.).
// Veiksmai eina kaip rekomendavimo sekų diagramoje:
//   2. gaunami naudotojo profilio nustatymai (mėgstamos sporto šakos ir vieta);
//   3. gaunama renginių peržiūros istorija (peržiūrėti ir dominantys renginiai);
//   4. atrenkami renginiai pagal naudotojo nustatymus;
//   5–7. žemėlapių sistemos užklausiama atstumų (jei ji nepasiekiama – renginiai pateikiami be atstumų);
//   8–9. renginiai surikiuojami pagal atitikimą ir pateikiami;
//   10. jei tinkamų renginių nėra – pateikiamas pranešimas.
// Funkcija prieinama registruotam naudotojui ir administratoriui (jis taip pat registruotas naudotojas).
public class RenginiuRekomendavimoController : Controller
{
    private ViskasSportuiDb db;

    // Atitikimo taškai: kuo daugiau taškų, tuo renginys rekomendacijų sąraše aukščiau
    private const int MegstamosSakosTaskai = 3;
    private const int DominanciuRenginiuSakosTaskai = 2;
    private const int PerziuretuRenginiuSakosTaskai = 1;
    private const int ArtimoRenginioTaskai = 1;

    // Renginys laikomas netoliese, jei iki jo ne daugiau kaip tiek kilometrų
    private const double ArtimoRenginioAtstumasKm = 20;

    // DB objektą valdikliui perduoda ASP.NET (užregistruotas Program.cs)
    public RenginiuRekomendavimoController(ViskasSportuiDb db)
    {
        this.db = db;
    }

    // 1. Renginių rekomendacijų langas.
    // zemelapiai = "nepasiekiama" leidžia parodyti atvejį, kai žemėlapių sistema neatsako.
    // Langas pats parodo, kad funkcija prieinama tik prisijungusiam naudotojui.
    public IActionResult Rekomendacijos(string zemelapiai)
    {
        return RekomendacijuLangas(zemelapiai != "nepasiekiama");
    }

    // Naudotojo profilio nustatymų (mėgstamų sporto šakų) išsaugojimas rekomendacijų lange.
    // Atžymėtos šakos pašalinamos, naujai pažymėtos įrašomos.
    [HttpPost]
    public IActionResult IssaugotiMegstamasSakas(List<int> sakos)
    {
        if (!Prisijunges())
        {
            return RekomendacijuLangas(true);
        }

        int naudotojoId = NaudotojoId();
        if (db.Naudotojai.Find(naudotojoId) == null)
        {
            ViewBag.Klaida = "Naudotojo duomenų rasti nepavyko.";
            return RekomendacijuLangas(true);
        }

        if (sakos == null)
        {
            sakos = new List<int>();
        }

        // Pašalinamos šakos, kurių naudotojas nebepažymėjo
        List<int> esamos = new List<int>();
        foreach (NaudotojoMegstamaSportoSaka megstama in db.NaudotojoMegstamosSportoSakos.Where(m => m.FkNaudotojas == naudotojoId).ToList())
        {
            if (sakos.Contains(megstama.FkSportoSaka))
            {
                esamos.Add(megstama.FkSportoSaka);
            }
            else
            {
                db.NaudotojoMegstamosSportoSakos.Remove(megstama);
            }
        }

        // Įrašomos naujai pažymėtos šakos (tik tos, kurios yra DB)
        foreach (int sakosId in sakos)
        {
            if (!esamos.Contains(sakosId) && db.SportoSakos.Find(sakosId) != null)
            {
                NaudotojoMegstamaSportoSaka megstama = new NaudotojoMegstamaSportoSaka();
                megstama.FkSportoSaka = sakosId;
                megstama.FkNaudotojas = naudotojoId;
                db.NaudotojoMegstamosSportoSakos.Add(megstama);
                esamos.Add(sakosId);
            }
        }

        db.SaveChanges();
        ViewBag.Sekme = "Mėgstamos sporto šakos išsaugotos, rekomendacijos atnaujintos.";
        return RekomendacijuLangas(true);
    }

    // ---------- Pagalbiniai metodai ----------

    private IActionResult RekomendacijuLangas(bool sistemaPasiekiama)
    {
        List<RenginioRekomendacija> rekomendacijos = new List<RenginioRekomendacija>();
        ViewBag.SistemaPasiekiama = true;
        if (!Prisijunges())
        {
            return View("~/Views/SportoRenginiuPosisteme/RenginiuRekomendacijuLangas.cshtml", rekomendacijos);
        }

        Naudotojas naudotojas = db.Naudotojai.Find(NaudotojoId());
        if (naudotojas == null)
        {
            ViewBag.Klaida = "Naudotojo duomenų rasti nepavyko.";
            return View("~/Views/SportoRenginiuPosisteme/RenginiuRekomendacijuLangas.cshtml", rekomendacijos);
        }

        // 2. Naudotojo profilio nustatymai: mėgstamos sporto šakos (vieta yra pačiame naudotojo įraše)
        List<int> megstamosSakos = MegstamosSakos(naudotojas.Id);

        // 3–4. Peržiūros istorija ir renginių atranka pagal nustatymus
        rekomendacijos = AtrinktiRenginius(naudotojas, megstamosSakos);

        if (rekomendacijos.Count > 0)
        {
            // 5. Žemėlapių sistemos užklausiama atstumų tarp naudotojo ir kiekvieno renginio
            try
            {
                foreach (RenginioRekomendacija rekomendacija in rekomendacijos)
                {
                    rekomendacija.Kelione = ZemelapiuSistemosSasaja.UzklaustiAtstumo(
                        naudotojas.Vieta, rekomendacija.Renginys.Vieta, sistemaPasiekiama);

                    // Netoliese vykstantis renginys naudotojui tinka labiau
                    if (rekomendacija.Kelione != null && rekomendacija.Kelione.AtstumasKm <= ArtimoRenginioAtstumasKm)
                    {
                        rekomendacija.Taskai = rekomendacija.Taskai + ArtimoRenginioTaskai;
                        rekomendacija.Priezastys.Add("netoli jūsų");
                    }
                }
            }
            catch (InvalidOperationException)
            {
                // 7. Žemėlapių sistema nepasiekiama: renginiai pateikiami be atstumų
                sistemaPasiekiama = false;
                foreach (RenginioRekomendacija rekomendacija in rekomendacijos)
                {
                    rekomendacija.Kelione = null;
                }
            }

            // 8. Surikiuojama pagal atitikimą
            Rikiuoti(rekomendacijos);
        }

        ViewBag.SistemaPasiekiama = sistemaPasiekiama;
        ViewBag.Sakos = db.SportoSakos.OrderBy(s => s.Pavadinimas).ToList();
        ViewBag.MegstamosSakos = megstamosSakos;
        ViewBag.SakuPavadinimai = SakuPavadinimai();
        ViewBag.NaudotojoVieta = naudotojas.Vieta;

        // 9. Pateikiamas surikiuotas sąrašas (10. jei jis tuščias – langas parodo, kad renginių nerasta)
        return View("~/Views/SportoRenginiuPosisteme/RenginiuRekomendacijuLangas.cshtml", rekomendacijos);
    }

    // 3–4. Atrenka artėjančius renginius, kurių sporto šaka naudotoją domina:
    // mėgstama, arba tokia pati kaip dominančių ar peržiūrėtų renginių.
    private List<RenginioRekomendacija> AtrinktiRenginius(Naudotojas naudotojas, List<int> megstamosSakos)
    {
        int naudotojoId = naudotojas.Id;
        List<SportoRenginys> visiRenginiai = db.SportoRenginiai.ToList();

        // 3. Renginių peržiūros istorija: dominantys ir peržiūrėti renginiai
        List<int> dominantys = new List<int>();
        foreach (NaudotojoMegstamasRenginys megstamas in db.NaudotojoMegstamiRenginiai.Where(m => m.FkNaudotojas == naudotojoId).ToList())
        {
            dominantys.Add(megstamas.FkSportoRenginys);
        }

        List<int> perziureti = new List<int>();
        foreach (NaudotojoPerziuretasRenginys perziura in db.NaudotojoPerziuretiRenginiai.Where(p => p.FkNaudotojas == naudotojoId).ToList())
        {
            perziureti.Add(perziura.FkSportoRenginys);
        }

        // Kokioms sporto šakoms priklauso dominantys ir peržiūrėti renginiai
        List<int> dominanciuSakos = new List<int>();
        List<int> perziuretuSakos = new List<int>();
        foreach (SportoRenginys renginys in visiRenginiai)
        {
            if (dominantys.Contains(renginys.Id))
            {
                dominanciuSakos.Add(renginys.FkSportoSaka);
            }
            if (perziureti.Contains(renginys.Id))
            {
                perziuretuSakos.Add(renginys.FkSportoSaka);
            }
        }

        // 4. Kiekvienam artėjančiam renginiui skaičiuojami atitikimo taškai.
        //    Įvykę ir jau dominantys renginiai nerekomenduojami.
        List<RenginioRekomendacija> rekomendacijos = new List<RenginioRekomendacija>();
        foreach (SportoRenginys renginys in visiRenginiai)
        {
            if (renginys.JauIvyko() || dominantys.Contains(renginys.Id))
            {
                continue;
            }

            RenginioRekomendacija rekomendacija = new RenginioRekomendacija();
            rekomendacija.Renginys = renginys;

            if (megstamosSakos.Contains(renginys.FkSportoSaka))
            {
                rekomendacija.Taskai = rekomendacija.Taskai + MegstamosSakosTaskai;
                rekomendacija.Priezastys.Add("mėgstama sporto šaka");
            }
            if (dominanciuSakos.Contains(renginys.FkSportoSaka))
            {
                rekomendacija.Taskai = rekomendacija.Taskai + DominanciuRenginiuSakosTaskai;
                rekomendacija.Priezastys.Add("panašus į dominančius renginius");
            }
            if (perziuretuSakos.Contains(renginys.FkSportoSaka))
            {
                rekomendacija.Taskai = rekomendacija.Taskai + PerziuretuRenginiuSakosTaskai;
                rekomendacija.Priezastys.Add("panašus į peržiūrėtus renginius");
            }

            if (rekomendacija.Taskai > 0)
            {
                rekomendacijos.Add(rekomendacija);
            }
        }
        return rekomendacijos;
    }

    // 8. Rikiavimas pagal atitikimą: daugiau taškų – aukščiau;
    // kai taškų vienodai – artimesnis renginys (jei atstumai žinomi), paskui – ankstesnis.
    private void Rikiuoti(List<RenginioRekomendacija> rekomendacijos)
    {
        rekomendacijos.Sort((a, b) =>
        {
            if (a.Taskai != b.Taskai)
            {
                return b.Taskai.CompareTo(a.Taskai);
            }
            if (a.Kelione != null && b.Kelione != null && a.Kelione.AtstumasKm != b.Kelione.AtstumasKm)
            {
                return a.Kelione.AtstumasKm.CompareTo(b.Kelione.AtstumasKm);
            }
            return a.Renginys.PradziosData.CompareTo(b.Renginys.PradziosData);
        });
    }

    private List<int> MegstamosSakos(int naudotojoId)
    {
        List<int> sakos = new List<int>();
        foreach (NaudotojoMegstamaSportoSaka megstama in db.NaudotojoMegstamosSportoSakos.Where(m => m.FkNaudotojas == naudotojoId).ToList())
        {
            sakos.Add(megstama.FkSportoSaka);
        }
        return sakos;
    }

    // Sporto šakų pavadinimai pagal id, kad sąraše būtų rodomas šakos pavadinimas, o ne numeris
    private Dictionary<int, string> SakuPavadinimai()
    {
        Dictionary<int, string> pavadinimai = new Dictionary<int, string>();
        foreach (SportoSaka saka in db.SportoSakos.ToList())
        {
            pavadinimai[saka.Id] = saka.Pavadinimas;
        }
        return pavadinimai;
    }

    // Registruotas naudotojas arba administratorius (sesijoje yra rolė)
    private bool Prisijunges()
    {
        return HttpContext.Session.GetString("Role") != null;
    }

    // Prisijungusio naudotojo id iš sesijos (įrašomas prisijungiant)
    private int NaudotojoId()
    {
        return HttpContext.Session.GetInt32("NaudotojoId") ?? 0;
    }
}
