namespace ViskasSportui.Models;

// „Žemėlapių sistemos sąsaja“ – išorinė žemėlapių sistema iš renginių rekomendavimo sekų diagramos
// (5 žingsnis „Užklausti atstumų tarp naudotojo ir renginio“).
//
// Kaip ir sporto vietų posistemėje, sistema į internetą nesikreipia: žemėlapių sistema imituojama.
// Žinomų vietų koordinatės laikomos lentelėje, atstumas skaičiuojamas tiesia linija ir padauginamas
// iš kelio koeficiento, o trukmė – pagal vidutinį važiavimo greitį.
// Jei vieta nežinoma, atstumas grąžinamas null (sąraše rodomas „–“).
public static class ZemelapiuSistemosSasaja
{
    // Keliai nėra tiesūs, todėl kelio atstumas imamas apie 1,3 karto ilgesnis už tiesią liniją
    private const double KelioKoeficientas = 1.3;

    // Žinomos vietos ir jų koordinatės (platuma, ilguma).
    // Konkrečios vietos (arenos, parkai) tikrinamos prieš miestus, nes jos tikslesnės.
    private static List<ZinomaVieta> vietos = new List<ZinomaVieta>
    {
        new ZinomaVieta("Žalgirio arena", 54.89032, 23.91447),
        new ZinomaVieta("Dariaus ir S. Girėno stadionas", 54.89743, 23.93733),
        new ZinomaVieta("Santakos parkas", 54.89741, 23.87776),
        new ZinomaVieta("Ąžuolyno parkas", 54.89909, 23.94393),
        new ZinomaVieta("Girstučio baseinas", 54.90072, 23.87055),
        new ZinomaVieta("Kauno sporto halė", 54.89810, 23.93500),
        new ZinomaVieta("Kauno marių", 54.88800, 24.03000),
        new ZinomaVieta("Rotušės aikštė, Kaunas", 54.89683, 23.88545),
        new ZinomaVieta("Katedros aikštė", 54.68588, 25.28763),
        new ZinomaVieta("SEB arena", 54.73226, 25.26271),
        new ZinomaVieta("Kaunas", 54.89685, 23.89236),
        new ZinomaVieta("Vilnius", 54.68716, 25.27965),
        new ZinomaVieta("Klaipėda", 55.70329, 21.14427),
        new ZinomaVieta("Šiauliai", 55.93490, 23.31370),
        new ZinomaVieta("Panevėžys", 55.73478, 24.35745),
    };

    // Grąžina kelionės atstumą ir trukmę nuo naudotojo vietos iki renginio vietos.
    // Jei žemėlapių sistema nepasiekiama, išmetama išimtis (ją sugauna valdiklis).
    // Jei kuri nors vieta nežinoma, grąžinama null.
    public static KelionesDuomenys UzklaustiAtstumo(string naudotojoVieta, string renginioVieta, bool sistemaPasiekiama)
    {
        if (!sistemaPasiekiama)
        {
            throw new InvalidOperationException("Žemėlapių sistema nepasiekiama.");
        }

        ZinomaVieta nuo = RastiVieta(naudotojoVieta);
        ZinomaVieta iki = RastiVieta(renginioVieta);
        if (nuo == null || iki == null)
        {
            return null;
        }

        double atstumasKm = AtstumasTiesiaLinija(nuo, iki) * KelioKoeficientas;

        // Mieste važiuojama vidutiniškai 30 km/h, tarp miestų – 80 km/h
        double greitis = 30;
        if (atstumasKm > 30)
        {
            greitis = 80;
        }

        KelionesDuomenys kelione = new KelionesDuomenys();
        kelione.AtstumasKm = Math.Round(atstumasKm, 1);
        kelione.TrukmeMin = (int)Math.Ceiling(atstumasKm / greitis * 60);
        return kelione;
    }

    // Randama žinoma vieta, kurios pavadinimas minimas tekste (didžiosios ir mažosios raidės nesvarbu)
    private static ZinomaVieta RastiVieta(string tekstas)
    {
        if (string.IsNullOrWhiteSpace(tekstas))
        {
            return null;
        }
        foreach (ZinomaVieta vieta in vietos)
        {
            if (tekstas.ToLower().Contains(vieta.Pavadinimas.ToLower()))
            {
                return vieta;
            }
        }
        return null;
    }

    // Atstumas (km) tarp dviejų taškų Žemės paviršiuje (haversinuso formulė)
    private static double AtstumasTiesiaLinija(ZinomaVieta a, ZinomaVieta b)
    {
        double zemesSpindulys = 6371;
        double platumuSkirtumas = (b.Platuma - a.Platuma) * Math.PI / 180;
        double ilgumuSkirtumas = (b.Ilguma - a.Ilguma) * Math.PI / 180;
        double h = Math.Sin(platumuSkirtumas / 2) * Math.Sin(platumuSkirtumas / 2)
                   + Math.Cos(a.Platuma * Math.PI / 180) * Math.Cos(b.Platuma * Math.PI / 180)
                   * Math.Sin(ilgumuSkirtumas / 2) * Math.Sin(ilgumuSkirtumas / 2);
        return 2 * zemesSpindulys * Math.Asin(Math.Sqrt(h));
    }

    private class ZinomaVieta
    {
        public string Pavadinimas { get; }
        public double Platuma { get; }
        public double Ilguma { get; }

        public ZinomaVieta(string pavadinimas, double platuma, double ilguma)
        {
            Pavadinimas = pavadinimas;
            Platuma = platuma;
            Ilguma = ilguma;
        }
    }
}

// Žemėlapių sistemos atsakymas: kelionės atstumas ir trukmė
public class KelionesDuomenys
{
    public double AtstumasKm { get; set; }
    public int TrukmeMin { get; set; }
}
