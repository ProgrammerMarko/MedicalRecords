using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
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

        StatusPoruka = $"Ucitano: {_sviPosjeti.Count} posjeta, {_sviNalazi.Count} nalaza, {_lijekovi.Count} lijekova.";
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
        _dnevnik.Ucitaj(sviZapisi, _lijekovi);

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

    private void NaUpozorenje(string poruka, AlertRazina razina)
    {
        // Upozorenje stize iz pozadinske dretve pa azuriranje sucelja prebacujemo na UI dretvu.
        Dispatcher.UIThread.Post(() => StatusPoruka = $"[{razina}] {poruka}");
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
        await xml.SpremiSifriranoAsync(SastaviKarticu(), putanja);
        StatusPoruka = $"Kartica sifrirano izvezena u {putanja}.";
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

    /// <summary>Zaustavlja pozadinsku dretvu podsjetnika pri zatvaranju aplikacije.</summary>
    public void Zaustavi() => _reminder?.Zaustavi();
}
