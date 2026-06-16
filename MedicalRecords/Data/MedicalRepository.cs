using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using MedicalRecords.Models;
using MedicalRecords.Services;

namespace MedicalRecords.Data;

/// <summary>
/// Repozitorij koji enkapsulira pristup bazi (CRUD) i odvaja ostatak aplikacije od EF Core-a.
/// Sve su operacije asinkrone kako ne bi blokirale korisnicko sucelje. Za svaku operaciju
/// stvara se novi kontekst (unit of work), sto je sigurno i kod pristupa iz vise dretvi.
/// </summary>
public class MedicalRepository
{
    private readonly string _putanjaBaze;
    private readonly EncryptionService _enkripcija;

    public MedicalRepository(string putanjaBaze = "medical.db", EncryptionService? enkripcija = null)
    {
        _putanjaBaze = putanjaBaze;
        _enkripcija = enkripcija ?? new EncryptionService("MedicalRecords-tajni-kljuc");
    }

    /// <summary>Servis enkripcije koji repozitorij koristi (dijeli se s izvozom podataka).</summary>
    public EncryptionService Enkripcija => _enkripcija;

    private MedicalDbContext Kontekst() => new MedicalDbContext(_putanjaBaze, _enkripcija);

    /// <summary>Stvara bazu ako ne postoji i upisuje pocetne podatke kada je prazna.</summary>
    public async Task InicijalizirajAsync()
    {
        await using var db = Kontekst();
        await db.Database.EnsureCreatedAsync();

        // EnsureCreated ne mijenja postojece tablice, pa stupce dodane nakon prvog
        // stvaranja baze nadoknadujemo rucno (idempotentno) kako bi stara baza i dalje radila.
        await OsigurajStupceLijekovaAsync(db);

        bool praznaBaza = !await db.Visits.AnyAsync() && !await db.LabResults.AnyAsync();
        if (praznaBaza)
        {
            await ZasijPodatkeAsync(db);
        }
    }

    /// <summary>Dodaje nove stupce tablice Medications ako jos ne postoje (za bazu stvorenu starijom verzijom).</summary>
    private static async Task OsigurajStupceLijekovaAsync(MedicalDbContext db)
    {
        var stupci = new HashSet<string>();
        var conn = db.Database.GetDbConnection();
        await conn.OpenAsync();
        try
        {
            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "PRAGMA table_info(Medications);";
                await using var citac = await cmd.ExecuteReaderAsync();
                while (await citac.ReadAsync())
                {
                    stupci.Add(citac.GetString(1)); // stupac "name" iz PRAGMA table_info
                }
            }
        }
        finally
        {
            await conn.CloseAsync();
        }

        if (!stupci.Contains("BrojUzimanja"))
        {
            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE Medications ADD COLUMN BrojUzimanja INTEGER NOT NULL DEFAULT 0;");
        }
        if (!stupci.Contains("ZadnjeUzimanje"))
        {
            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE Medications ADD COLUMN ZadnjeUzimanje TEXT NULL;");
        }
    }

    private static async Task ZasijPodatkeAsync(MedicalDbContext db)
    {
        db.Visits.AddRange(
            new DoctorVisit
            {
                Datum = DateTime.Today.AddDays(-40), Vrsta = VrstaPregleda.Opci, Lijecnik = "Dr. Horvat",
                Dijagnoza = "Redovni pregled, nalaz uredan", Simptomi = new[] { "umor" }, Napomena = "Kontrola za godinu dana"
            },
            new DoctorVisit
            {
                Datum = DateTime.Today.AddDays(-20), Vrsta = VrstaPregleda.Specijalisticki, Lijecnik = "Dr. Kovac",
                Dijagnoza = "Povisen krvni tlak", Simptomi = new[] { "glavobolja", "vrtoglavica" }
            });

        db.LabResults.AddRange(
            new LabResult { Datum = DateTime.Today.AddDays(-40), NazivPretrage = "Kolesterol", Vrijednost = 5.2, Jedinica = "mmol/L", ReferentniMin = 0, ReferentniMax = 5.0 },
            new LabResult { Datum = DateTime.Today.AddDays(-10), NazivPretrage = "Kolesterol", Vrijednost = 4.8, Jedinica = "mmol/L", ReferentniMin = 0, ReferentniMax = 5.0 },
            new LabResult { Datum = DateTime.Today.AddDays(-10), NazivPretrage = "Glukoza", Vrijednost = 5.5, Jedinica = "mmol/L", ReferentniMin = 4.0, ReferentniMax = 6.1 });

        db.Medications.AddRange(
            new Medication { Naziv = "Acetilsalicilna kiselina", Doza = "100 mg", VrijemeUzimanja = new TimeOnly(8, 0), PocetakTerapije = DateTime.Today.AddDays(-5), TrajanjeDana = 30 },
            new Medication { Naziv = "Vitamin D", Doza = "1 kapsula", VrijemeUzimanja = new TimeOnly(12, 0), PocetakTerapije = DateTime.Today.AddDays(-2), TrajanjeDana = 60 });

        db.VitalSigns.AddRange(
            new VitalSignRecord { Datum = DateTime.Today.AddDays(-30), Sistolicki = 130, Dijastolicki = 85, Puls = 72, Temperatura = 36.6, Tezina = 82.0, Kolesterol = 5.2 },
            new VitalSignRecord { Datum = DateTime.Today.AddDays(-15), Sistolicki = 135, Dijastolicki = 88, Puls = 75, Temperatura = 36.7, Tezina = 81.2, Kolesterol = 5.0 },
            new VitalSignRecord { Datum = DateTime.Today.AddDays(-2), Sistolicki = 128, Dijastolicki = 82, Puls = 70, Temperatura = 36.5, Tezina = 80.5, Kolesterol = 4.8 });

        await db.SaveChangesAsync();
    }

    public async Task<List<DoctorVisit>> DohvatiPosjeteAsync()
    {
        await using var db = Kontekst();
        return await db.Visits.OrderByDescending(v => v.Datum).ToListAsync();
    }

    public async Task<List<LabResult>> DohvatiNalazeAsync()
    {
        await using var db = Kontekst();
        return await db.LabResults.OrderByDescending(n => n.Datum).ToListAsync();
    }

    public async Task<List<Medication>> DohvatiLijekoveAsync()
    {
        await using var db = Kontekst();
        return await db.Medications.ToListAsync();
    }

    public async Task<List<VitalSignRecord>> DohvatiVitalneAsync()
    {
        await using var db = Kontekst();
        return await db.VitalSigns.OrderBy(v => v.Datum).ToListAsync();
    }

    public async Task DodajPosjetAsync(DoctorVisit posjet)
    {
        await using var db = Kontekst();
        db.Visits.Add(posjet);
        await db.SaveChangesAsync();
    }

    public async Task DodajNalazAsync(LabResult nalaz)
    {
        await using var db = Kontekst();
        db.LabResults.Add(nalaz);
        await db.SaveChangesAsync();
    }

    public async Task DodajNalazeAsync(IEnumerable<LabResult> nalazi)
    {
        await using var db = Kontekst();
        db.LabResults.AddRange(nalazi);
        await db.SaveChangesAsync();
    }

    public async Task DodajLijekAsync(Medication lijek)
    {
        await using var db = Kontekst();
        db.Medications.Add(lijek);
        await db.SaveChangesAsync();
    }

    public async Task DodajVitalneAsync(VitalSignRecord zapis)
    {
        await using var db = Kontekst();
        db.VitalSigns.Add(zapis);
        await db.SaveChangesAsync();
    }

    public async Task AzurirajPosjetAsync(DoctorVisit posjet)
    {
        await using var db = Kontekst();
        db.Visits.Update(posjet);
        await db.SaveChangesAsync();
    }

    public async Task ObrisiPosjetAsync(int id)
    {
        await using var db = Kontekst();
        DoctorVisit? posjet = await db.Visits.FindAsync(id);
        if (posjet != null)
        {
            db.Visits.Remove(posjet);
            await db.SaveChangesAsync();
        }
    }

    public async Task AzurirajLijekAsync(Medication lijek)
    {
        await using var db = Kontekst();
        db.Medications.Update(lijek);
        await db.SaveChangesAsync();
    }

    public async Task ObrisiLijekAsync(int id)
    {
        await using var db = Kontekst();
        Medication? lijek = await db.Medications.FindAsync(id);
        if (lijek != null)
        {
            db.Medications.Remove(lijek);
            await db.SaveChangesAsync();
        }
    }
}
