using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using HtmlAgilityPack;
using ViskasSportui.Models;

namespace ViskasSportui.Services;

// „Internetinės parduotuvės sistemos“ sąsaja (boundary klasė išoriniam aktoriui iš analizės diagramų).
// Surenka prekės pasiūlymus iš internetinių parduotuvių. Su DB nedirba: surinktus pasiūlymus
// į lentelę „prekes_pasiulymas“ įrašo Sporto prekių ir pasiūlymų valdiklis.
public class InternetinesParduotuvesSistemosSasaja
{
    private static readonly SemaphoreSlim DuckDuckGoSemaforas = new(1, 1);
    private static DateTime _paskutineDdgUzklausaUtc = DateTime.MinValue;

    private static readonly TimeSpan TalpyklosAtnaujinimoIntervalas = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan TalpyklosGaliojimoLaikas = TimeSpan.FromHours(24);
    private static readonly SemaphoreSlim TalpyklosSemaforas = new(1, 1);

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<InternetinesParduotuvesSistemosSasaja> _logger;

    public InternetinesParduotuvesSistemosSasaja(
        IHttpClientFactory httpClientFactory,
        ILogger<InternetinesParduotuvesSistemosSasaja> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    private static readonly string[] PalaikomiPardavejai =
 {
        "sportland.lt", "sportpoint.lt", "decathlon.lt", "pigu.lt", "varle.lt",
        "senukai.lt", "jdsports.lt", "sportsdirect.lt", "next.lt", "turizmopasaulis.lt",
        "s-sportas.lt", "insport.lt", "sil.lt", "open24.lt", "maratonas.lt", "ballzy.eu",
        "pirksportui.lt", "e-sportas.lt", "hiatus.lt", "bikko.lt", "velonova.lt",
        "sizeer.lt", "eavalyne.lt", "modivo.lt", "aboutyou.lt", "zalando.lt",
        "boozt.com", "audimas.lt", "sport4u.lt", "4fstore.lt"
    };


    private static readonly (string Domenas, string Sablonas)[] TiesioginesPaieskos =
    {
        ("sportpoint.lt", "https://www.sportpoint.lt/paieska?q={0}"),
        ("s-sportas.lt", "https://www.s-sportas.lt/paieska?controller=search&s={0}"),
        ("insport.lt", "https://www.insport.lt/paieska?controller=search&s={0}"),
        ("sil.lt", "https://www.sil.lt/catalogsearch/result/?q={0}"),
        ("open24.lt", "https://www.open24.lt/lt/paieska?q={0}"),
        ("maratonas.lt", "https://maratonas.lt/?s={0}&post_type=product"),
        ("ballzy.eu", "https://ballzy.eu/lt/catalogsearch/result/?q={0}"),
        ("varle.lt", "https://www.varle.lt/paieska/?q={0}")
    };

    // Surenka prekės pasiūlymus iš internetinių parduotuvių.
    // Neseniai (per 30 min.) surinkti pasiūlymai imami iš talpyklos, kad parduotuvės nebūtų apkraunamos.
    // Jei parduotuvės nepasiekiamos, grąžinami ne senesni nei paros talpyklos duomenys arba tuščias sąrašas.
    public async Task<List<PasiulymoRezultatas>> SurinktiPasiulymusAsync(
        SportoPreke preke,
        CancellationToken cancellationToken)
    {
        var talpyklosRaktas = GautiTalpyklosRakto(preke);
        var talpyklosIrasas = await GautiTalpyklosIrasasAsync(talpyklosRaktas, cancellationToken);
        if (talpyklosIrasas != null && DateTime.UtcNow - talpyklosIrasas.IssaugotaUtc < TalpyklosAtnaujinimoIntervalas)
        {
            return talpyklosIrasas.Pasiulymai;
        }

        var pasiulymai = await GautiVisusPasiulymusAsync(preke, cancellationToken);
        if (pasiulymai.Count > 0)
        {
            await IssaugotiTalpyklosIrasąAsync(talpyklosRaktas, pasiulymai, cancellationToken);
            return pasiulymai;
        }

        if (talpyklosIrasas != null && DateTime.UtcNow - talpyklosIrasas.IssaugotaUtc <= TalpyklosGaliojimoLaikas)
        {
            return talpyklosIrasas.Pasiulymai;
        }

        return pasiulymai;
    }

    private async Task<List<PasiulymoRezultatas>> GautiVisusPasiulymusAsync(
        SportoPreke preke,
        CancellationToken cancellationToken)
    {
        var tikslusModelis = !string.IsNullOrWhiteSpace(preke.Modelis)
            ? preke.Modelis
            : preke.Pavadinimas;
        var uzklausa = string.Join(" ", new[] { preke.Gamintojas, tikslusModelis }
            .Where(s => !string.IsNullOrWhiteSpace(s))).Trim();

        if (string.IsNullOrWhiteSpace(uzklausa))
        {
            return new List<PasiulymoRezultatas>();
        }

        var duckDuckGoTask = IeskotiPerDuckDuckGoLiteAsync(preke, cancellationToken);
        var tiesioginesTask = IeskotiTiesiogiaiParduotuveseAsync(preke, uzklausa, cancellationToken);
        var kainosLtTask = IeskotiKainosLtAsync(preke, uzklausa, cancellationToken);
        var kaina24Task = IeskotiKaina24LtAsync(preke, uzklausa, cancellationToken);

        await Task.WhenAll(duckDuckGoTask, tiesioginesTask, kainosLtTask, kaina24Task);

        var visi = new List<PasiulymoRezultatas>();
        visi.AddRange(duckDuckGoTask.Result);
        visi.AddRange(tiesioginesTask.Result);
        visi.AddRange(kainosLtTask.Result);
        visi.AddRange(kaina24Task.Result);

        return visi
            .Where(p => p.Kaina > 0)
            .GroupBy(p => p.Parduotuve, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .OrderBy(p => p.Kaina)
            .ToList();
    }

    private async Task<List<PasiulymoRezultatas>> IeskotiPerDuckDuckGoLiteAsync(
    SportoPreke preke,
    CancellationToken cancellationToken)
    {
        var rezultatai = new List<PasiulymoRezultatas>();

        // Suformuojame švarią užklausą be pasikartojančių žodžių (pvz., "Nike P-6000")
        var bazineUzklausa = !string.IsNullOrWhiteSpace(preke.Modelis)
            ? $"{preke.Gamintojas} {preke.Modelis}".Trim()
            : $"{preke.Gamintojas} {preke.Pavadinimas}".Trim();

        var unikalusZodziai = bazineUzklausa
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase);
        var svariUzklausa = string.Join(" ", unikalusZodziai);

        // Atliekame dvi paieškas: vieną konkrečiai .lt svetainėms, kitą bendrą
        var uzklausos = new[]
        {
            $"{svariUzklausa} site:.lt",
            svariUzklausa
        };

        var kandidatai = new List<PaieskosKandidatas>();
        var client = _httpClientFactory.CreateClient("ParduotuviuPuslapiai");

        foreach (var q in uzklausos)
        {
            try
            {
                await DuckDuckGoSemaforas.WaitAsync(cancellationToken);
                string html;
                try
                {
                    var praejo = DateTime.UtcNow - _paskutineDdgUzklausaUtc;
                    if (praejo < TimeSpan.FromSeconds(2))
                    {
                        await Task.Delay(TimeSpan.FromSeconds(2) - praejo, cancellationToken);
                    }

                    using var request = new HttpRequestMessage(HttpMethod.Post, "https://lite.duckduckgo.com/lite/");
                    request.Headers.TryAddWithoutValidation("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36");
                    request.Headers.TryAddWithoutValidation("Accept", "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");
                    request.Headers.TryAddWithoutValidation("Accept-Language", "lt-LT,lt;q=0.9,en-US;q=0.8,en;q=0.7");
                    request.Headers.TryAddWithoutValidation("Origin", "https://lite.duckduckgo.com");
                    request.Headers.TryAddWithoutValidation("Referer", "https://lite.duckduckgo.com/");

                    request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
                    {
                        ["q"] = q,
                        ["kl"] = "lt-lt"
                    });

                    using var atsakymas = await client.SendAsync(request, cancellationToken);
                    _paskutineDdgUzklausaUtc = DateTime.UtcNow;

                    if (!atsakymas.IsSuccessStatusCode || (int)atsakymas.StatusCode == 202)
                    {
                        _logger.LogWarning("DuckDuckGo Lite grąžino HTTP {StatusCode}.", (int)atsakymas.StatusCode);
                        continue;
                    }

                    html = await atsakymas.Content.ReadAsStringAsync(cancellationToken);
                }
                finally
                {
                    DuckDuckGoSemaforas.Release();
                }

                var dokumentas = new HtmlDocument();
                dokumentas.LoadHtml(html);
                var nuorodos = dokumentas.DocumentNode.SelectNodes("//a[contains(@class, 'result-link')]");
                if (nuorodos == null)
                {
                    continue;
                }

                foreach (var nuoroda in nuorodos)
                {
                    var href = HtmlEntity.DeEntitize(nuoroda.GetAttributeValue("href", string.Empty));
                    var tikrojiNuoroda = IstrauktiTikrajaNuoroda(href);
                    if (!Uri.TryCreate(tikrojiNuoroda, UriKind.Absolute, out var produktoUri) ||
                        (produktoUri.Scheme != Uri.UriSchemeHttps && produktoUri.Scheme != Uri.UriSchemeHttp) ||
                        !ArPalaikomasPardavejas(produktoUri.Host))
                    {
                        continue;
                    }

                    kandidatai.Add(new PaieskosKandidatas
                    {
                        Nuoroda = produktoUri,
                        Pavadinimas = HtmlEntity.DeEntitize(nuoroda.InnerText).Trim()
                    });
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                _logger.LogWarning(ex, "Nepavyko atlikti DuckDuckGo Lite paieškos.");
            }
        }

        var grupes = kandidatai
            .DistinctBy(k => k.Nuoroda.AbsoluteUri, StringComparer.OrdinalIgnoreCase)
            .Take(40)
            .GroupBy(k => NormalizuotiHost(k.Nuoroda.Host), StringComparer.OrdinalIgnoreCase);

        var uzduotys = grupes.Select(async g =>
        {
            foreach (var kandidatas in g.Take(3))
            {
                try
                {
                    var gautasPuslapis = await GautiPuslapiAsync(kandidatas.Nuoroda, cancellationToken);
                    if (gautasPuslapis == null)
                    {
                        continue;
                    }

                    var puslapis = gautasPuslapis.Value;
                    if (!BandytIstrauktiPasiulyma(puslapis.Html, out var kaina, out var prieinama, out var puslapioPavadinimas))
                    {
                        continue;
                    }

                    var patikrosTekstas = string.Join(" ", kandidatas.Pavadinimas, puslapioPavadinimas, puslapis.Nuoroda.AbsolutePath);
                    if (!AtitinkaPreke(preke, patikrosTekstas))
                    {
                        continue;
                    }

                    return new PasiulymoRezultatas
                    {
                        Parduotuve = GautiPardavejoPavadinima(puslapis.Nuoroda.Host),
                        Kaina = kaina,
                        Nuoroda = puslapis.Nuoroda.AbsoluteUri,
                        SurinkimoData = DateTime.Now,
                        Prieinama = prieinama
                    };
                }
                catch
                {
                }
            }

            return null;
        });

        rezultatai.AddRange((await Task.WhenAll(uzduotys)).Where(r => r != null)!);
        return rezultatai;
    }



    private async Task<(Uri Nuoroda, string Html)?> GautiPuslapiAsync(Uri pradziosUri, CancellationToken cancellationToken)
    {
        var uri = pradziosUri;
        var client = _httpClientFactory.CreateClient("ParduotuviuPuslapiai");
        for (var peradresavimas = 0; peradresavimas <= 5; peradresavimas++)
        {
            if (!ArPalaikomasPardavejas(uri.Host))
            {
                return null;
            }

            using var atsakymas = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

            if ((int)atsakymas.StatusCode >= 300 && (int)atsakymas.StatusCode < 400)
            {
                if (atsakymas.Headers.Location == null)
                {
                    return null;
                }

                uri = atsakymas.Headers.Location.IsAbsoluteUri
                    ? atsakymas.Headers.Location
                    : new Uri(uri, atsakymas.Headers.Location);
                continue;
            }

            if (!atsakymas.IsSuccessStatusCode)
            {
                return null;
            }

            return (uri, await atsakymas.Content.ReadAsStringAsync(cancellationToken));
        }

        return null;
    }

    private async Task<List<PasiulymoRezultatas>> IeskotiKainosLtAsync(
        SportoPreke preke,
        string uzklausa,
        CancellationToken cancellationToken)
    {
        var rezultatai = new List<PasiulymoRezultatas>();
        try
        {
            var paieskosUri = new Uri("https://www.kainos.lt/paieska?q=" + Uri.EscapeDataString(uzklausa));
            var client = _httpClientFactory.CreateClient("ParduotuviuPuslapiai");
            using var resp = await client.GetAsync(paieskosUri, cancellationToken);
            if (!resp.IsSuccessStatusCode)
            {
                return rezultatai;
            }

            var html = await resp.Content.ReadAsStringAsync(cancellationToken);
            var doc = new HtmlDocument();
            doc.LoadHtml(html);

            var nuorodos = doc.DocumentNode.SelectNodes("//a[@href]");
            if (nuorodos == null)
            {
                return rezultatai;
            }

            Uri produktoUri = null;
            foreach (var a in nuorodos)
            {
                var href = HtmlEntity.DeEntitize(a.GetAttributeValue("href", string.Empty)).Trim();
                if (!Uri.TryCreate(paieskosUri, href, out var uri) ||
                    !uri.Host.Contains("kainos.lt", StringComparison.OrdinalIgnoreCase) ||
                    uri.AbsolutePath.Contains("/paieska", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var tekstas = string.Join(" ", HtmlEntity.DeEntitize(a.InnerText), uri.AbsolutePath);
                if (AtitinkaPreke(preke, tekstas))
                {
                    produktoUri = uri;
                    break;
                }
            }

            if (produktoUri == null)
            {
                return rezultatai;
            }

            using var prodResp = await client.GetAsync(produktoUri, cancellationToken);
            if (!prodResp.IsSuccessStatusCode)
            {
                return rezultatai;
            }

            var prodHtml = await prodResp.Content.ReadAsStringAsync(cancellationToken);
            var prodDoc = new HtmlDocument();
            prodDoc.LoadHtml(prodHtml);

            var pasiulymaiMazgai = prodDoc.DocumentNode.SelectNodes(
                "//tr | //*[contains(@class, 'offer') or contains(@class, 'seller') or contains(@class, 'price-row')]");
            if (pasiulymaiMazgai == null)
            {
                return rezultatai;
            }

            foreach (var mazgas in pasiulymaiMazgai)
            {
                var eilutesTekstas = HtmlEntity.DeEntitize(mazgas.InnerText);
                if (!BandytIstrauktiKainaSuValiuta(eilutesTekstas, out var kaina))
                {
                    continue;
                }

                var parduotuve = PalaikomiPardavejai.FirstOrDefault(p =>
                    eilutesTekstas.Contains(p.Split('.')[0], StringComparison.OrdinalIgnoreCase));

                if (parduotuve == null)
                {
                    continue;
                }

                var nuoroda = mazgas.SelectSingleNode(".//a[@href]")?.GetAttributeValue("href", null);
                var galutineNuoroda = Uri.TryCreate(produktoUri, nuoroda, out var u) &&
                                      (u.Scheme == Uri.UriSchemeHttp || u.Scheme == Uri.UriSchemeHttps)
                    ? u.AbsoluteUri
                    : produktoUri.AbsoluteUri;

                rezultatai.Add(new PasiulymoRezultatas
                {
                    Parduotuve = GautiPardavejoPavadinima(parduotuve),
                    Kaina = kaina,
                    Nuoroda = galutineNuoroda,
                    SurinkimoData = DateTime.Now,
                    Prieinama = true
                });
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogDebug(ex, "Nepavyko nuskaityti kainos.lt.");
        }

        return rezultatai;
    }

    private async Task<List<PasiulymoRezultatas>> IeskotiKaina24LtAsync(
        SportoPreke preke,
        string uzklausa,
        CancellationToken cancellationToken)
    {
        var rezultatai = new List<PasiulymoRezultatas>();
        try
        {
            var paieskosUri = new Uri("https://www.kaina24.lt/search?q=" + Uri.EscapeDataString(uzklausa));
            var client = _httpClientFactory.CreateClient("ParduotuviuPuslapiai");
            using var resp = await client.GetAsync(paieskosUri, cancellationToken);
            if (!resp.IsSuccessStatusCode)
            {
                return rezultatai;
            }

            var html = await resp.Content.ReadAsStringAsync(cancellationToken);
            var doc = new HtmlDocument();
            doc.LoadHtml(html);

            var blokai = doc.DocumentNode.SelectNodes("//*[contains(@class, 'product') or contains(@class, 'item')]");
            if (blokai == null)
            {
                return rezultatai;
            }

            foreach (var blokas in blokai)
            {
                var tekstas = HtmlEntity.DeEntitize(blokas.InnerText);
                if (!AtitinkaPreke(preke, tekstas) || !BandytIstrauktiKainaSuValiuta(tekstas, out var kaina))
                {
                    continue;
                }

                var parduotuve = PalaikomiPardavejai.FirstOrDefault(p =>
                    tekstas.Contains(p.Split('.')[0], StringComparison.OrdinalIgnoreCase));
                if (parduotuve == null)
                {
                    continue;
                }

                var href = blokas.SelectSingleNode(".//a[@href]")?.GetAttributeValue("href", string.Empty);
                var galutineNuoroda = Uri.TryCreate(paieskosUri, href, out var u) &&
                                      (u.Scheme == Uri.UriSchemeHttp || u.Scheme == Uri.UriSchemeHttps)
                    ? u.AbsoluteUri
                    : paieskosUri.AbsoluteUri;

                rezultatai.Add(new PasiulymoRezultatas
                {
                    Parduotuve = GautiPardavejoPavadinima(parduotuve),
                    Kaina = kaina,
                    Nuoroda = galutineNuoroda,
                    SurinkimoData = DateTime.Now,
                    Prieinama = true
                });
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogDebug(ex, "Nepavyko nuskaityti kaina24.lt.");
        }

        return rezultatai;
    }

    private async Task<List<PasiulymoRezultatas>> IeskotiTiesiogiaiParduotuveseAsync(
        SportoPreke preke,
        string uzklausa,
        CancellationToken cancellationToken)
    {
        var uzduotys = TiesioginesPaieskos.Select(async p =>
        {
            try
            {
                var paieskosUri = new Uri(string.Format(CultureInfo.InvariantCulture, p.Sablonas, Uri.EscapeDataString(uzklausa)));
                var client = _httpClientFactory.CreateClient("ParduotuviuPuslapiai");
                using var atsakymas = await client.GetAsync(paieskosUri, cancellationToken);
                if (!atsakymas.IsSuccessStatusCode)
                {
                    return null;
                }

                var html = await atsakymas.Content.ReadAsStringAsync(cancellationToken);
                var doc = new HtmlDocument();
                doc.LoadHtml(html);
                var nuorodos = doc.DocumentNode.SelectNodes("//a[@href]");
                if (nuorodos == null)
                {
                    return null;
                }

                var kandidatai = new List<Uri>();
                foreach (var a in nuorodos)
                {
                    var href = HtmlEntity.DeEntitize(a.GetAttributeValue("href", string.Empty)).Trim();
                    if (!Uri.TryCreate(paieskosUri, href, out var produktoUri) ||
                        !ArPalaikomasPardavejas(produktoUri.Host))
                    {
                        continue;
                    }

                    var pavadinimas = HtmlEntity.DeEntitize(a.InnerText).Trim();
                    if (string.IsNullOrWhiteSpace(pavadinimas))
                    {
                        pavadinimas = a.GetAttributeValue("title", string.Empty);
                    }

                    if (AtitinkaPreke(preke, string.Join(" ", pavadinimas, produktoUri.AbsolutePath)))
                    {
                        kandidatai.Add(produktoUri);
                    }
                }

                foreach (var kandidatas in kandidatai.DistinctBy(u => u.AbsoluteUri).Take(5))
                {
                    using var prodResp = await client.GetAsync(kandidatas, cancellationToken);
                    if (!prodResp.IsSuccessStatusCode)
                    {
                        continue;
                    }

                    var prodHtml = await prodResp.Content.ReadAsStringAsync(cancellationToken);
                    if (BandytIstrauktiPasiulyma(prodHtml, out var kaina, out var prieinama, out var puslapioPavadinimas) &&
                        AtitinkaPreke(preke, string.Join(" ", puslapioPavadinimas, kandidatas.AbsolutePath)))
                    {
                        return new PasiulymoRezultatas
                        {
                            Parduotuve = GautiPardavejoPavadinima(kandidatas.Host),
                            Kaina = kaina,
                            Nuoroda = kandidatas.AbsoluteUri,
                            SurinkimoData = DateTime.Now,
                            Prieinama = prieinama
                        };
                    }
                }
            }
            catch (Exception ex) when (
                !cancellationToken.IsCancellationRequested &&
                (ex is HttpRequestException or TaskCanceledException or IOException or UriFormatException or System.Xml.XPath.XPathException))
            {
                _logger.LogDebug(ex, "Nepavyko ieškoti parduotuvėje {Parduotuve}.", p.Domenas);
            }

            return null;
        });

        var rezultatai = await Task.WhenAll(uzduotys);
        return rezultatai.Where(r => r != null).ToList();
    }

    private static string IstrauktiTikrajaNuoroda(string href)
    {
        if (href.StartsWith("//duckduckgo.com/l/", StringComparison.OrdinalIgnoreCase))
        {
            var pradzia = href.IndexOf("uddg=", StringComparison.OrdinalIgnoreCase);
            if (pradzia >= 0)
            {
                var encoded = href[(pradzia + 5)..].Split('&', 2)[0];
                return Uri.UnescapeDataString(encoded.Replace("+", "%20", StringComparison.Ordinal));
            }
        }

        return href.StartsWith("//", StringComparison.Ordinal) ? "https:" + href : href;
    }

    private static string NormalizuotiHost(string host)
    {
        return host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? host[4..] : host;
    }

    private async Task<PasiulymuTalpyklosIrasas> GautiTalpyklosIrasasAsync(
        string raktas,
        CancellationToken cancellationToken)
    {
        var kelias = GautiTalpyklosFailoKelias(raktas);
        await TalpyklosSemaforas.WaitAsync(cancellationToken);
        try
        {
            if (!File.Exists(kelias))
            {
                return null;
            }

            var turinys = await File.ReadAllTextAsync(kelias, cancellationToken);
            var irasas = JsonSerializer.Deserialize<PasiulymuTalpyklosIrasas>(turinys);
            return irasas?.Raktas == raktas && irasas.Pasiulymai != null ? irasas : null;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Nepavyko perskaityti išsaugotų prekės pasiūlymų.");
            return null;
        }
        finally
        {
            TalpyklosSemaforas.Release();
        }
    }

    private async Task IssaugotiTalpyklosIrasąAsync(
        string raktas,
        List<PasiulymoRezultatas> pasiulymai,
        CancellationToken cancellationToken)
    {
        var kelias = GautiTalpyklosFailoKelias(raktas);
        var laikinasKelias = kelias + "." + Guid.NewGuid().ToString("N") + ".tmp";
        await TalpyklosSemaforas.WaitAsync(cancellationToken);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(kelias)!);
            var irasas = new PasiulymuTalpyklosIrasas
            {
                Raktas = raktas,
                IssaugotaUtc = DateTime.UtcNow,
                Pasiulymai = pasiulymai
            };
            await File.WriteAllTextAsync(laikinasKelias, JsonSerializer.Serialize(irasas), cancellationToken);
            File.Move(laikinasKelias, kelias, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Nepavyko išsaugoti patikrintų prekės pasiūlymų.");
        }
        finally
        {
            TalpyklosSemaforas.Release();
        }
    }

    private static string GautiTalpyklosRakto(SportoPreke preke)
    {
        var reiksme = string.Join("|", preke.Gamintojas, preke.Pavadinimas, preke.Modelis);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(reiksme)));
    }

    private static string GautiTalpyklosFailoKelias(string raktas)
    {
        var vietiniuDuomenuAplankas = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var aplankas = Path.Combine(vietiniuDuomenuAplankas, "ViskasSportui", "PasiulymuTalpykla");
        return Path.Combine(aplankas, raktas + ".json");
    }

    private static bool ArPalaikomasPardavejas(string host)
    {
        return PalaikomiPardavejai.Any(d => host.Equals(d, StringComparison.OrdinalIgnoreCase) ||
                                             host.EndsWith("." + d, StringComparison.OrdinalIgnoreCase));
    }

    private static string GautiPardavejoPavadinima(string host)
    {
        var domenas = PalaikomiPardavejai.First(d => host.Equals(d, StringComparison.OrdinalIgnoreCase) ||
                                                      host.EndsWith("." + d, StringComparison.OrdinalIgnoreCase));
        return domenas.Split('.')[0] switch
        {
            "jdsports" => "JD Sports",
            "sportsdirect" => "Sports Direct",
            "turizmopasaulis" => "Turizmo pasaulis",
            "s-sportas" => "S-Sportas",
            "insport" => "InSport",
            "sil" => "SIL.lt",
            "open24" => "Open24",
            "ballzy" => "Ballzy",
            "pirksportui" => "PirkSportui",
            "e-sportas" => "E-Sportas",
            _ => char.ToUpperInvariant(domenas[0]) + domenas[1..^3]
        };
    }

    private static bool AtitinkaPreke(SportoPreke preke, string tekstas)
    {
        var tekstoZodziai = Zodziai(tekstas)
            .Select(NormalizuotiBeDiakritiku)
            .Where(z => !string.IsNullOrWhiteSpace(z))
            .ToHashSet(StringComparer.Ordinal);

        if (tekstoZodziai.Count == 0)
        {
            return false;
        }

        var gamintojasNorm = NormalizuotiBeDiakritiku(preke.Gamintojas);
        var turiGamintoja = !string.IsNullOrWhiteSpace(gamintojasNorm);
        var gamintojasSutampa = turiGamintoja && tekstoZodziai.Contains(gamintojasNorm);

        var modelioZodziai = Zodziai(preke.Modelis)
            .Select(NormalizuotiBeDiakritiku)
            .Where(z => z.Length >= 2 && !ZodziuStabdymas.Contains(z) && z != gamintojasNorm)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (modelioZodziai.Count > 0)
        {
            var visiModelioZodziaiSutampa = modelioZodziai.All(z => tekstoZodziai.Contains(z));
            if (!visiModelioZodziaiSutampa)
            {
                var modelioKodas = Regex.Replace(preke.Modelis ?? string.Empty, @"[^\p{L}\p{N}]", string.Empty);
                var turiKompaktausModelioKodoSutapima = modelioKodas.Any(char.IsDigit) &&
                    tekstoZodziai.Any(z => Regex.Replace(z, @"[^\p{L}\p{N}]", string.Empty)
                        .Equals(modelioKodas, StringComparison.OrdinalIgnoreCase));
                if (!turiKompaktausModelioKodoSutapima)
                {
                    return false;
                }
            }

            // Jei modelyje yra skaičių (pvz. TF-1000, Pegasus 41), jis pakankamai unikalus net ir be gamintojo vardo
            var modelisTuriSkaiciu = modelioZodziai.Any(z => z.Any(char.IsDigit));
            return gamintojasSutampa || modelisTuriSkaiciu;
        }

        if (turiGamintoja && !gamintojasSutampa)
        {
            return false;
        }

        var pavadinimoZodziai = Zodziai(preke.Pavadinimas)
            .Select(NormalizuotiBeDiakritiku)
            .Where(z => z.Length >= 2 && !ZodziuStabdymas.Contains(z) && z != gamintojasNorm)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var sutapimai = pavadinimoZodziai.Count(z => tekstoZodziai.Contains(z));
        return gamintojasSutampa ? sutapimai >= 1 : sutapimai >= 2;
    }



    private static readonly HashSet<string> ZodziuStabdymas = new(StringComparer.OrdinalIgnoreCase)
    {
        "krepsinio", "kamuolys", "begimo", "bateliai", "batai", "futbolo", "teniso",
        "rakete", "sporto", "preke", "sirdies", "ritmo", "dirzas", "jutiklis"
    };

    private static IEnumerable<string> Zodziai(string tekstas)
    {
        return Regex.Matches(tekstas ?? string.Empty, @"[\p{L}\p{N}]+")
            .Select(m => m.Value);
    }

    private static string NormalizuotiBeDiakritiku(string tekstas)
    {
        if (string.IsNullOrWhiteSpace(tekstas))
        {
            return string.Empty;
        }

        var normalized = tekstas.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(normalized.Length);
        foreach (var c in normalized)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(c);
            if (category != UnicodeCategory.NonSpacingMark && char.IsLetterOrDigit(c))
            {
                sb.Append(char.ToLowerInvariant(c));
            }
        }

        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    private sealed class PaieskosKandidatas
    {
        public Uri Nuoroda { get; set; }
        public string Pavadinimas { get; set; }
    }

    private sealed class PasiulymuTalpyklosIrasas
    {
        public string Raktas { get; set; }
        public DateTime IssaugotaUtc { get; set; }
        public List<PasiulymoRezultatas> Pasiulymai { get; set; }
    }

    private static bool BandytIstrauktiKainaSuValiuta(string tekstas, out decimal kaina)
    {
        kaina = 0;
        if (string.IsNullOrWhiteSpace(tekstas))
        {
            return false;
        }

        var match = Regex.Match(
            tekstas.Replace("\u00A0", " "),
            @"(?:(\d{1,4}(?:[.,]\d{1,2})?)\s*(?:€|EUR)|(?:€|EUR)\s*(\d{1,4}(?:[.,]\d{1,2})?))",
            RegexOptions.IgnoreCase);

        if (!match.Success)
        {
            return false;
        }

        var reiksme = !string.IsNullOrEmpty(match.Groups[1].Value) ? match.Groups[1].Value : match.Groups[2].Value;
        reiksme = reiksme.Replace(',', '.');
        return decimal.TryParse(reiksme, NumberStyles.Number, CultureInfo.InvariantCulture, out kaina) && kaina >= 3 && kaina <= 5000;
    }

    private static bool BandytIstrauktiPasiulyma(string html, out decimal kaina, out bool? prieinama, out string pavadinimas)
    {
        kaina = 0;
        prieinama = null;
        var dokumentas = new HtmlDocument();
        dokumentas.LoadHtml(html);
        pavadinimas = GautiPrekesPavadinima(dokumentas);

        var jsonLd = dokumentas.DocumentNode.SelectNodes("//script[contains(translate(@type, 'ABCDEFGHIJKLMNOPQRSTUVWXYZ', 'abcdefghijklmnopqrstuvwxyz'), 'application/ld+json')]");
        if (jsonLd != null)
        {
            foreach (var script in jsonLd)
            {
                try
                {
                    using var json = JsonDocument.Parse(script.InnerText);
                    if (BandytIstrauktiIsJson(json.RootElement, out kaina, out prieinama))
                    {
                        return true;
                    }
                }
                catch (JsonException)
                {
                }
            }
        }

        var kainosTekstas = dokumentas.DocumentNode
            .SelectSingleNode("//meta[@property='product:price:amount']")?
            .GetAttributeValue("content", null)
            ?? dokumentas.DocumentNode
                .SelectSingleNode("//*[@itemprop='price']")?
                .GetAttributeValue("content", null)
            ?? dokumentas.DocumentNode
                .SelectSingleNode("//*[@data-price-amount]")?
                .GetAttributeValue("data-price-amount", null)
            ?? dokumentas.DocumentNode
                .SelectSingleNode("//*[@itemprop='price' or @property='price']")?.InnerText;

        if (BandytSkaitytiKaina(kainosTekstas, out kaina))
        {
            var valiuta = dokumentas.DocumentNode
                .SelectSingleNode("//meta[@property='product:price:currency']")?
                .GetAttributeValue("content", null);
            if (!string.IsNullOrWhiteSpace(valiuta) && !valiuta.Equals("EUR", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var prieinamumoTekstas = dokumentas.DocumentNode
                .SelectSingleNode("//*[@itemprop='availability']")?
                .GetAttributeValue("href", null)
                ?? dokumentas.DocumentNode
                    .SelectSingleNode("//*[@itemprop='availability']")?
                    .GetAttributeValue("content", null);
            prieinama = NuskaitytiPrieinamuma(prieinamumoTekstas);
            return true;
        }

        var h1 = dokumentas.DocumentNode.SelectSingleNode("//h1")?.InnerText?.Trim();
        if (!string.IsNullOrWhiteSpace(h1) && h1.Length > 4)
        {
            string[] selektoriai =
            {
                "//*[@id='our_price_display']",
                "//*[contains(@class, 'current-price')]",
                "//*[contains(@class, 'product-price')]//*[contains(@class, 'price')]",
                "//*[contains(@class, 'summary')]//*[contains(@class, 'price')]"
            };

            foreach (var sel in selektoriai)
            {
                var mazgas = dokumentas.DocumentNode.SelectSingleNode(sel);
                if (mazgas != null && BandytSkaitytiKaina(mazgas.InnerText, out kaina))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static string GautiPrekesPavadinima(HtmlDocument dokumentas)
    {
        var jsonLd = dokumentas.DocumentNode.SelectNodes("//script[contains(translate(@type, 'ABCDEFGHIJKLMNOPQRSTUVWXYZ', 'abcdefghijklmnopqrstuvwxyz'), 'application/ld+json')]");
        if (jsonLd != null)
        {
            foreach (var script in jsonLd)
            {
                try
                {
                    using var json = JsonDocument.Parse(script.InnerText);
                    var pavadinimas = IstrauktiProduktoPavadinima(json.RootElement);
                    if (!string.IsNullOrWhiteSpace(pavadinimas))
                    {
                        return pavadinimas;
                    }
                }
                catch (JsonException)
                {
                }
            }
        }

        return dokumentas.DocumentNode.SelectSingleNode("//h1")?.InnerText?.Trim()
            ?? dokumentas.DocumentNode.SelectSingleNode("//meta[@property='og:title']")?.GetAttributeValue("content", null)
            ?? dokumentas.DocumentNode.SelectSingleNode("//title")?.InnerText
            ?? string.Empty;
    }

    private static string IstrauktiProduktoPavadinima(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var tipas = GautiSavybe(element, "@type");
            var yraPreke = tipas.HasValue && tipas.Value.ValueKind == JsonValueKind.String &&
                           tipas.Value.GetString()?.Equals("Product", StringComparison.OrdinalIgnoreCase) == true;
            if (yraPreke)
            {
                var pavadinimas = GautiSavybe(element, "name");
                if (pavadinimas.HasValue && pavadinimas.Value.ValueKind == JsonValueKind.String)
                {
                    return pavadinimas.Value.GetString();
                }
            }

            foreach (var property in element.EnumerateObject())
            {
                var pavadinimas = IstrauktiProduktoPavadinima(property.Value);
                if (!string.IsNullOrWhiteSpace(pavadinimas))
                {
                    return pavadinimas;
                }
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
            {
                var pavadinimas = IstrauktiProduktoPavadinima(item);
                if (!string.IsNullOrWhiteSpace(pavadinimas))
                {
                    return pavadinimas;
                }
            }
        }

        return null;
    }

    private static bool BandytIstrauktiIsJson(JsonElement element, out decimal kaina, out bool? prieinama)
    {
        kaina = 0;
        prieinama = null;

        if (element.ValueKind == JsonValueKind.Object)
        {
            var yraPasiulymas = false;
            foreach (var property in element.EnumerateObject())
            {
                if (property.Name.Equals("@type", StringComparison.OrdinalIgnoreCase))
                {
                    yraPasiulymas = TipasYraPasiulymas(property.Value);
                }
            }

            if (yraPasiulymas)
            {
                var valiuta = NuskaitytiTeksta(element, "priceCurrency");
                if (string.IsNullOrWhiteSpace(valiuta) || valiuta.Equals("EUR", StringComparison.OrdinalIgnoreCase))
                {
                    var kainosElementas = GautiSavybe(element, "price") ?? GautiSavybe(element, "lowPrice");
                    if (BandytSkaitytiKaina(kainosElementas, out kaina))
                    {
                        prieinama = NuskaitytiPrieinamuma(NuskaitytiTeksta(element, "availability"));
                        return true;
                    }
                }
            }

            foreach (var property in element.EnumerateObject())
            {
                if (BandytIstrauktiIsJson(property.Value, out kaina, out prieinama))
                {
                    return true;
                }
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
            {
                if (BandytIstrauktiIsJson(item, out kaina, out prieinama))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool TipasYraPasiulymas(JsonElement type)
    {
        if (type.ValueKind == JsonValueKind.Array)
        {
            return type.EnumerateArray().Any(TipasYraPasiulymas);
        }

        return type.ValueKind == JsonValueKind.String &&
               (type.GetString()?.Equals("Offer", StringComparison.OrdinalIgnoreCase) == true ||
                type.GetString()?.Equals("AggregateOffer", StringComparison.OrdinalIgnoreCase) == true);
    }

    private static JsonElement? GautiSavybe(JsonElement element, string pavadinimas)
    {
        foreach (var property in element.EnumerateObject())
        {
            if (property.Name.Equals(pavadinimas, StringComparison.OrdinalIgnoreCase))
            {
                return property.Value;
            }
        }

        return null;
    }

    private static string NuskaitytiTeksta(JsonElement element, string pavadinimas)
    {
        var value = GautiSavybe(element, pavadinimas);
        return value?.ValueKind switch
        {
            JsonValueKind.String => value.Value.GetString(),
            JsonValueKind.Number => value.Value.GetRawText(),
            _ => null
        };
    }

    private static bool BandytSkaitytiKaina(JsonElement? element, out decimal kaina)
    {
        if (element.HasValue)
        {
            var value = element.Value;
            if (value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out kaina))
            {
                return kaina > 0;
            }

            return BandytSkaitytiKaina(value.ValueKind == JsonValueKind.String ? value.GetString() : null, out kaina);
        }

        kaina = 0;
        return false;
    }

    private static bool BandytSkaitytiKaina(string tekstas, out decimal kaina)
    {
        kaina = 0;
        if (string.IsNullOrWhiteSpace(tekstas))
        {
            return false;
        }

        var isvalytas = Regex.Match(tekstas.Replace("\u00A0", "").Replace(" ", ""), @"\d+(?:[.,]\d{1,2})?").Value;
        if (string.IsNullOrWhiteSpace(isvalytas))
        {
            return false;
        }

        isvalytas = isvalytas.Replace(',', '.');
        return decimal.TryParse(isvalytas, NumberStyles.Number, CultureInfo.InvariantCulture, out kaina) && kaina > 0;
    }

    private static bool? NuskaitytiPrieinamuma(string tekstas)
    {
        if (string.IsNullOrWhiteSpace(tekstas))
        {
            return null;
        }

        if (tekstas.Contains("OutOfStock", StringComparison.OrdinalIgnoreCase) ||
            tekstas.Contains("SoldOut", StringComparison.OrdinalIgnoreCase) ||
            tekstas.Contains("Discontinued", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (tekstas.Contains("InStock", StringComparison.OrdinalIgnoreCase) ||
            tekstas.Contains("LimitedAvailability", StringComparison.OrdinalIgnoreCase) ||
            tekstas.Contains("OnlineOnly", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return null;
    }
}
