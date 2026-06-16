using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MedicalRecords.Data;
using MedicalRecords.Models;
using MedicalRecords.Services;

namespace MedicalRecords.ViewModels;

/// <summary>
/// View model glavnog prozora. Ucitava podatke iz repozitorija, gradi kronolosku povijest i
/// stablo grupirano po vrstama, primjenjuje filtre te pokrece pozadinske podsjetnike. Datoteke
/// i otvaranje dijaloga obavlja code-behind prozora, a ovdje su asinkrone metode koje on poziva.
/// </summary>
public partial class MainWindowViewModel : ViewModelBase
{
    private readonly MedicalRepository _repo;
    private readonly JsonSettingsService _postavkeServis = new("settings.json");
    private readonly MedicalJournal _dnevnik = new();
    private readonly Mutex _mutex = new();

    private MedicationReminderService? _reminder;
    private TrendAnalysisService? _trend;
    private DispatcherTimer? _sat;
    private AppSettings _postavke = new();

    private List<DoctorVisit> _sviPosjeti = new();
    private List<LabResult> _sviNalazi = new();
    private List<Medication> _lijekovi = new();
    private List<VitalSignRecord> _vitalni = new();

    [ObservableProperty] private ObservableCollection<ZapisPrikaz> zapisi = new();
    [ObservableProperty] private ObservableCollection<StabloCvor> stablo = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DetaljiTekst))]
    private ZapisPrikaz? odabraniZapis;

    [ObservableProperty] private string statusPoruka = "Spremno.";
    [ObservableProperty] private string pretragaTekst = string.Empty;
    [ObservableProperty] private string odabranaVrsta = "Sve";
    [ObservableProperty] private DateTimeOffset? odDatuma;

    // Timer (DispatcherTimer) osvjezava ova svojstva svake sekunde na UI dretvi.
    [ObservableProperty] private string sat = string.Empty;
    [ObservableProperty] private string sljedeciPodsjetnik = "Nema aktivnih lijekova.";

    // Opcija sifriranja izvoza (vezana na checkable stavku izbornika).
    [ObservableProperty] private bool sifrirajIzvoz = true;

    /// <summary>Vrijednosti za filtar po vrsti zapisa.</summary>
    public ObservableCollection<string> VrsteFilter { get; } = new()
    {
        "Sve", "Posjet - Opci", "Posjet - Specijalisticki", "Posjet - Hitni",
        "Posjet - Kontrolni", "Posjet - Preventivni", "Nalazi"
    };

    /// <summary>Detaljno izvjesce za trenutno odabrani zapis.</summary>
    public string DetaljiTekst => OdabraniZapis?.Zapis.GenerateHealthReport() ?? "Odaberite zapis za prikaz detalja.";

    // Bezparametarski konstruktor sluzi samo dizajneru (preview); ne dira bazu.
    public MainWindowViewModel() : this(new MedicalRepository("medical.db"))
    {
    }

    public MainWindowViewModel(MedicalRepository repo)
    {
        _repo = repo;
    }

    /// <summary>Pocetno ucitavanje: postavke, baza, podaci i pokretanje podsjetnika.</summary>
    public async Task InicijalizirajAsync()
    {
        _postavke = await _postavkeServis.UcitajAsync();
        await _repo.InicijalizirajAsync();
        await UcitajPodatkeAsync();

        _trend = new TrendAnalysisService(_mutex) { Upozorenje = NaUpozorenje };
        _reminder = new MedicationReminderService(_dnevnik, _mutex, _postavke.IntervalPodsjetnikaSekunde)
        {
            Upozorenje = NaUpozorenje
        };
        _reminder.Pokreni();

        SifrirajIzvoz = _postavke.SifrirajIzvoz;

        // Timer u sucelju: svake sekunde osvjezi sat i odbrojavanje do sljedece doze.
        _sat = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _sat.Tick += (_, _) => AzurirajSat();
        _sat.Start();
        AzurirajSat();

        StatusPoruka = $"Ucitano: {_sviPosjeti.Count} posjeta, {_sviNalazi.Count} nalaza, {_lijekovi.Count} lijekova.";
    }

    /// <summary>Tick Timera: azurira prikaz trenutnog vremena i najblizeg nadolazeceg lijeka.</summary>
    private void AzurirajSat()
    {
        DateTime sada = DateTime.Now;
        Sat = sada.ToString("HH:mm:ss");

        List<Medication> aktivni = _lijekovi.Where(l => l.Aktivan).ToList();
        if (aktivni.Count == 0)
        {
            SljedeciPodsjetnik = "Nema aktivnih lijekova.";
            return;
        }

        var trenutno = TimeOnly.FromDateTime(sada);
        Medication sljedeci = aktivni.OrderBy(l => DoUzimanja(trenutno, l.VrijemeUzimanja)).First();
        TimeSpan za = DoUzimanja(trenutno, sljedeci.VrijemeUzimanja);
        string vrijemeTekst = sljedeci.VrijemeUzimanja.ToString("HH:mm");
        SljedeciPodsjetnik = $"Sljedeci lijek: {sljedeci.Naziv} u {vrijemeTekst} (za {(int)za.TotalHours} h {za.Minutes} min)";
    }

    /// <summary>Vrijeme do sljedeceg uzimanja; ako je vrijeme danas proslo, racuna se za sutra.</summary>
    private static TimeSpan DoUzimanja(TimeOnly sada, TimeOnly cilj)
    {
        TimeSpan razlika = cilj.ToTimeSpan() - sada.ToTimeSpan();
        if (razlika < TimeSpan.Zero)
        {
            razlika = razlika.Add(TimeSpan.FromDays(1));
        }
        return razlika;
    }

    private async Task UcitajPodatkeAsync()
    {
        _sviPosjeti = await _repo.DohvatiPosjeteAsync();
        _sviNalazi = await _repo.DohvatiNalazeAsync();
        _lijekovi = await _repo.DohvatiLijekoveAsync();
        _vitalni = await _repo.DohvatiVitalneAsync();

        var sviZapisi = new List<MedicalRecord>();
        sviZapisi.AddRange(_sviPosjeti);
        sviZapisi.AddRange(_sviNalazi);

        // Mutex stiti red lijekova jer ga pozadinska dretva podsjetnika cita u isto vrijeme.
        _mutex.WaitOne();
        try
        {
            _dnevnik.Ucitaj(sviZapisi, _lijekovi);
        }
        finally
        {
            _mutex.ReleaseMutex();
        }

        PrimijeniFilter();
        IzgradiStablo();
    }

    [RelayCommand]
    private async Task OsvjeziAsync()
    {
        await UcitajPodatkeAsync();
        StatusPoruka = "Podaci osvjezeni.";
    }

    [RelayCommand]
    private void OcistiFilter()
    {
        PretragaTekst = string.Empty;
        OdabranaVrsta = "Sve";
        OdDatuma = null;
    }

    // Promjena bilo kojeg filtra automatski ponovno primjenjuje filter.
    partial void OnPretragaTekstChanged(string value) => PrimijeniFilter();
    partial void OnOdabranaVrstaChanged(string value) => PrimijeniFilter();
    partial void OnOdDatumaChanged(DateTimeOffset? value) => PrimijeniFilter();

    private void PrimijeniFilter()
    {
        IEnumerable<MedicalRecord> izvor = SviZapisiKronoloski();

        if (OdabranaVrsta == "Nalazi")
        {
            izvor = izvor.Where(z => z is LabResult);
        }
        else if (OdabranaVrsta != "Sve" && OdabranaVrsta.StartsWith("Posjet - ", StringComparison.Ordinal))
        {
            string vrstaText = OdabranaVrsta.Replace("Posjet - ", string.Empty);
            if (Enum.TryParse(vrstaText, out VrstaPregleda vp))
            {
                izvor = izvor.Where(z => z is DoctorVisit dv && dv.Vrsta == vp);
            }
        }

        if (OdDatuma is DateTimeOffset od)
        {
            izvor = izvor.Where(z => z.Datum.Date >= od.Date);
        }

        if (!string.IsNullOrWhiteSpace(PretragaTekst))
        {
            string t = PretragaTekst.Trim();
            izvor = izvor.Where(z => z.GetSummary().Contains(t, StringComparison.OrdinalIgnoreCase));
        }

        Zapisi = new ObservableCollection<ZapisPrikaz>(izvor.Select(z => new ZapisPrikaz(z)));
    }

    private IEnumerable<MedicalRecord> SviZapisiKronoloski()
    {
        return _sviPosjeti.Cast<MedicalRecord>()
            .Concat(_sviNalazi)
            .OrderByDescending(z => z.Datum);
    }

    private void IzgradiStablo()
    {
        var korijen = new ObservableCollection<StabloCvor>();

        var posjetiCvor = new StabloCvor { Naslov = $"Posjeti ({_sviPosjeti.Count})" };
        foreach (IGrouping<VrstaPregleda, DoctorVisit> grupa in _sviPosjeti.GroupBy(p => p.Vrsta).OrderBy(g => g.Key.ToString()))
        {
            var vrstaCvor = new StabloCvor { Naslov = $"{grupa.Key} ({grupa.Count()})" };
            foreach (DoctorVisit p in grupa.OrderByDescending(p => p.Datum))
            {
                vrstaCvor.Djeca.Add(new StabloCvor { Naslov = $"{p.Datum:dd.MM.yyyy.} - {p.Lijecnik}", Zapis = p });
            }
            posjetiCvor.Djeca.Add(vrstaCvor);
        }
        korijen.Add(posjetiCvor);

        var nalaziCvor = new StabloCvor { Naslov = $"Nalazi ({_sviNalazi.Count})" };
        foreach (IGrouping<string, LabResult> grupa in _sviNalazi.GroupBy(n => n.NazivPretrage).OrderBy(g => g.Key))
        {
            var pretragaCvor = new StabloCvor { Naslov = $"{grupa.Key} ({grupa.Count()})" };
            foreach (LabResult n in grupa.OrderByDescending(n => n.Datum))
            {
                pretragaCvor.Djeca.Add(new StabloCvor { Naslov = $"{n.Datum:dd.MM.yyyy.} - {n.GetSummary()}", Zapis = n });
            }
            nalaziCvor.Djeca.Add(pretragaCvor);
        }
        korijen.Add(nalaziCvor);

        Stablo = korijen;
    }

    /// <summary>Postavlja odabrani zapis kada se u stablu odabere list (poziva code-behind).</summary>
    public void OdaberiIzStabla(StabloCvor? cvor)
    {
        if (cvor?.Zapis != null)
        {
            OdabraniZapis = new ZapisPrikaz(cvor.Zapis);
        }
    }

    /// <summary>Trazi od prozora da prikaze skocnu (toast) obavijest. Code-behind se pretplacuje.</summary>
    public event Action<string, AlertRazina>? ObavijestZatrazena;

    private void NaUpozorenje(string poruka, AlertRazina razina)
    {
        // Upozorenje stize iz pozadinske dretve pa azuriranje sucelja prebacujemo na UI dretvu.
        Dispatcher.UIThread.Post(() =>
        {
            StatusPoruka = $"[{razina}] {poruka}";
            ObavijestZatrazena?.Invoke(poruka, razina);
        });
    }

    // --- Metode koje poziva code-behind (dijalozi i datoteke) ---

    public async Task SpremiNoviPosjetAsync(DoctorVisit posjet)
    {
        await _repo.DodajPosjetAsync(posjet);
        await UcitajPodatkeAsync();
        StatusPoruka = "Posjet spremljen.";
    }

    public async Task AzurirajPosjetAsync(DoctorVisit posjet)
    {
        await _repo.AzurirajPosjetAsync(posjet);
        await UcitajPodatkeAsync();
        StatusPoruka = "Posjet azuriran.";
    }

    public async Task UveziCsvAsync(string putanja)
    {
        var csv = new CsvService();
        List<LabResult> nalazi = await csv.UveziNalazeAsync(putanja);
        await _repo.DodajNalazeAsync(nalazi);
        await UcitajPodatkeAsync();
        StatusPoruka = $"Uvezeno {nalazi.Count} nalaza iz CSV-a.";
    }

    public async Task IzveziXmlSifriranoAsync(string putanja)
    {
        var xml = new XmlStorageService(_repo.Enkripcija);
        if (SifrirajIzvoz)
        {
            await xml.SpremiSifriranoAsync(SastaviKarticu(), putanja);
            StatusPoruka = $"Kartica sifrirano (AES) izvezena u {putanja}.";
        }
        else
        {
            await xml.SpremiXmlAsync(SastaviKarticu(), putanja);
            StatusPoruka = $"Kartica izvezena bez sifriranja u {putanja}.";
        }
    }

    /// <summary>
    /// Salje sifriranu karticu lijecniku preko TCP-a. Radi kao lokalni (loopback) prijenos: pokrene
    /// posluzitelj, posalje kao klijent i potvrdi primljeno. Sadrzaj je vec AES-sifriran (TLS simulacija).
    /// </summary>
    [RelayCommand]
    private async Task PosaljiKarticuTcpAsync()
    {
        try
        {
            StatusPoruka = "Slanje kartice lijecniku preko TCP-a...";

            var xml = new XmlStorageService(_repo.Enkripcija);
            byte[] sifrirano = _repo.Enkripcija.Encrypt(Encoding.UTF8.GetBytes(xml.Serijaliziraj(SastaviKarticu())));

            var tcp = new TcpTransferService();
            const int port = 50777;

            Task<byte[]> prijem = tcp.PrimiJednomAsync(port);
            await Task.Delay(150);                                  // kratka stanka da posluzitelj pocne slusati
            await tcp.PosaljiAsync(sifrirano, "127.0.0.1", port);
            byte[] primljeno = await prijem;

            StatusPoruka = $"Kartica poslana lijecniku preko TCP-a i potvrdeno primljeno ({primljeno.Length} bajtova).";
        }
        catch (Exception ex)
        {
            StatusPoruka = $"Greska pri TCP prijenosu: {ex.Message}";
        }
    }

    public async Task IzveziHl7Async(string putanja)
    {
        var hl7 = new Hl7ExportService();
        await hl7.SpremiAsync(SastaviKarticu(), putanja);
        StatusPoruka = $"HL7 izvoz spremljen u {putanja}.";
    }

    public async Task IzveziCsvLijecnikAsync(string putanja)
    {
        var csv = new CsvService();
        await csv.IzveziZaLijecnikaAsync(_sviNalazi, putanja);
        StatusPoruka = $"CSV za lijecnika spremljen u {putanja}.";
    }

    private MedicalCard SastaviKarticu()
        => MedicalCard.Sastavi(_postavke.Pacijent, _sviPosjeti, _sviNalazi, _lijekovi, _vitalni);

    // --- Pristup podacima za prozor vitalnih znakova (faza 8) ---

    public IReadOnlyList<VitalSignRecord> Vitalni => _vitalni;
    public IReadOnlyList<LabResult> Nalazi => _sviNalazi;
    public IReadOnlyList<Medication> Lijekovi => _lijekovi;

    public async Task<string> AnalizirajTrendoveAsync()
    {
        if (_trend == null)
        {
            return string.Empty;
        }
        return await _trend.AnalizirajAsync(_sviNalazi, _vitalni);
    }

    public async Task DodajVitalneAsync(VitalSignRecord zapis)
    {
        await _repo.DodajVitalneAsync(zapis);
        await UcitajPodatkeAsync();
        StatusPoruka = "Vitalni znakovi spremljeni.";
    }

    public async Task SpremiNoviLijekAsync(Medication lijek)
    {
        await _repo.DodajLijekAsync(lijek);
        await UcitajPodatkeAsync();
        StatusPoruka = $"Lijek dodan: {lijek.Naziv}.";
    }

    public async Task AzurirajLijekAsync(Medication lijek)
    {
        await _repo.AzurirajLijekAsync(lijek);
        await UcitajPodatkeAsync();
        StatusPoruka = $"Lijek azuriran: {lijek.Naziv}.";
    }

    /// <summary>Biljezi da je doza popijena: dize brojac za +1 i pamti vrijeme uzimanja.</summary>
    public async Task OznaciPopijenoAsync(Medication lijek)
    {
        lijek.BrojUzimanja++;
        lijek.ZadnjeUzimanje = DateTime.Now;
        await _repo.AzurirajLijekAsync(lijek);
        await UcitajPodatkeAsync();
        StatusPoruka = $"Zabiljezeno uzimanje: {lijek.Naziv} (ukupno {lijek.BrojUzimanja}x).";
    }

    public async Task ObrisiLijekAsync(Medication lijek)
    {
        await _repo.ObrisiLijekAsync(lijek.Id);
        await UcitajPodatkeAsync();
        StatusPoruka = $"Lijek obrisan: {lijek.Naziv}.";
    }

    /// <summary>Zaustavlja pozadinsku dretvu podsjetnika i Timer pri zatvaranju aplikacije.</summary>
    public void Zaustavi()
    {
        _reminder?.Zaustavi();
        _sat?.Stop();
    }
}
