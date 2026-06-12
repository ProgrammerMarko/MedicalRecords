using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace MedicalRecords.Models;

/// <summary>
/// Izvozni model (DTO) cijele medicinske kartice. Namjerno je odvojen od domenskih klasa
/// i EF entiteta kako bi oblik XML/HL7 izvoza bio neovisan o internoj strukturi podataka.
/// </summary>
[XmlRoot("MedicinskaKartica")]
public class MedicalCard
{
    public string Pacijent { get; set; } = string.Empty;
    public DateTime DatumIzvoza { get; set; } = DateTime.Now;

    public List<PosjetIzvoz> Posjeti { get; set; } = new();
    public List<NalazIzvoz> Nalazi { get; set; } = new();
    public List<LijekIzvoz> Lijekovi { get; set; } = new();
    public List<VitalniIzvoz> VitalniZnakovi { get; set; } = new();

    /// <summary>Sastavlja izvoznu karticu iz domenskih objekata ucitanih iz baze.</summary>
    public static MedicalCard Sastavi(
        string pacijent,
        IEnumerable<DoctorVisit> posjeti,
        IEnumerable<LabResult> nalazi,
        IEnumerable<Medication> lijekovi,
        IEnumerable<VitalSignRecord> vitalni)
    {
        return new MedicalCard
        {
            Pacijent = pacijent,
            Posjeti = posjeti.Select(PosjetIzvoz.Od).ToList(),
            Nalazi = nalazi.Select(NalazIzvoz.Od).ToList(),
            Lijekovi = lijekovi.Select(LijekIzvoz.Od).ToList(),
            VitalniZnakovi = vitalni.Select(VitalniIzvoz.Od).ToList()
        };
    }
}

/// <summary>Izvozni oblik posjeta lijecniku.</summary>
public class PosjetIzvoz
{
    public DateTime Datum { get; set; }
    public VrstaPregleda Vrsta { get; set; }
    public string Lijecnik { get; set; } = string.Empty;
    public string Dijagnoza { get; set; } = string.Empty;
    public string Napomena { get; set; } = string.Empty;

    [XmlArray("Simptomi")]
    [XmlArrayItem("Simptom")]
    public List<string> Simptomi { get; set; } = new();

    public static PosjetIzvoz Od(DoctorVisit v) => new()
    {
        Datum = v.Datum,
        Vrsta = v.Vrsta,
        Lijecnik = v.Lijecnik,
        Dijagnoza = v.Dijagnoza,
        Napomena = v.Napomena,
        Simptomi = v.Simptomi.ToList()
    };
}

/// <summary>Izvozni oblik laboratorijskog nalaza.</summary>
public class NalazIzvoz
{
    public DateTime Datum { get; set; }
    public string NazivPretrage { get; set; } = string.Empty;
    public double Vrijednost { get; set; }
    public string Jedinica { get; set; } = string.Empty;
    public double ReferentniMin { get; set; }
    public double ReferentniMax { get; set; }

    public static NalazIzvoz Od(LabResult n) => new()
    {
        Datum = n.Datum,
        NazivPretrage = n.NazivPretrage,
        Vrijednost = n.Vrijednost,
        Jedinica = n.Jedinica,
        ReferentniMin = n.ReferentniMin,
        ReferentniMax = n.ReferentniMax
    };
}

/// <summary>Izvozni oblik lijeka. Vrijeme uzimanja sprema se kao tekst HH:mm.</summary>
public class LijekIzvoz
{
    public DateTime PocetakTerapije { get; set; }
    public string Naziv { get; set; } = string.Empty;
    public string Doza { get; set; } = string.Empty;
    public string VrijemeUzimanja { get; set; } = "00:00";
    public int TrajanjeDana { get; set; }
    public bool Aktivan { get; set; }

    public static LijekIzvoz Od(Medication l) => new()
    {
        PocetakTerapije = l.PocetakTerapije,
        Naziv = l.Naziv,
        Doza = l.Doza,
        VrijemeUzimanja = l.VrijemeUzimanja.ToString("HH:mm"),
        TrajanjeDana = l.TrajanjeDana,
        Aktivan = l.Aktivan
    };
}

/// <summary>Izvozni oblik zapisa vitalnih znakova.</summary>
public class VitalniIzvoz
{
    public DateTime Datum { get; set; }
    public int Sistolicki { get; set; }
    public int Dijastolicki { get; set; }
    public int Puls { get; set; }
    public double Temperatura { get; set; }
    public double Tezina { get; set; }
    public double Kolesterol { get; set; }

    public static VitalniIzvoz Od(VitalSignRecord v) => new()
    {
        Datum = v.Datum,
        Sistolicki = v.Sistolicki,
        Dijastolicki = v.Dijastolicki,
        Puls = v.Puls,
        Temperatura = v.Temperatura,
        Tezina = v.Tezina,
        Kolesterol = v.Kolesterol
    };
}
