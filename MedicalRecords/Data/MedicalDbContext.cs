using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using MedicalRecords.Models;
using MedicalRecords.Services;

namespace MedicalRecords.Data;

/// <summary>
/// Entity Framework Core kontekst nad SQLite bazom. Mapira cetiri tablice: Visits,
/// Medications, LabResults i VitalSigns. Osjetljivo polje (dijagnoza) sifrira se na razini
/// stupca pomocu AES converter-a, pa je u datoteci baze pohranjeno kao Base64 sifrat.
/// </summary>
public class MedicalDbContext : DbContext
{
    private readonly string _putanjaBaze;
    private readonly EncryptionService? _enkripcija;

    public DbSet<DoctorVisit> Visits => Set<DoctorVisit>();
    public DbSet<Medication> Medications => Set<Medication>();
    public DbSet<LabResult> LabResults => Set<LabResult>();
    public DbSet<VitalSignRecord> VitalSigns => Set<VitalSignRecord>();

    public MedicalDbContext(string putanjaBaze = "medical.db", EncryptionService? enkripcija = null)
    {
        _putanjaBaze = putanjaBaze;
        _enkripcija = enkripcija;
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSqlite($"Data Source={_putanjaBaze}");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Svaki konkretni tip dobiva vlastitu tablicu (apstraktni MedicalRecord se ne mapira).
        modelBuilder.Entity<DoctorVisit>().ToTable("Visits");
        modelBuilder.Entity<LabResult>().ToTable("LabResults");
        modelBuilder.Entity<Medication>().ToTable("Medications");
        modelBuilder.Entity<VitalSignRecord>().ToTable("VitalSigns");

        // Polje string[] Simptomi pohranjuje se kao jedan tekstualni stupac (vrijednosti
        // odvojene znakom |). Converter pretvara niz u tekst i natrag, a comparer omogucuje
        // EF-u da ispravno prati promjene nad poljem.
        var simptomiConverter = new ValueConverter<string[], string>(
            niz => string.Join('|', niz),
            tekst => string.IsNullOrEmpty(tekst)
                ? Array.Empty<string>()
                : tekst.Split('|', StringSplitOptions.RemoveEmptyEntries));

        var simptomiComparer = new ValueComparer<string[]>(
            (a, b) => (a == null && b == null) || (a != null && b != null && a.SequenceEqual(b)),
            niz => niz == null ? 0 : niz.Aggregate(0, (h, s) => HashCode.Combine(h, s.GetHashCode())),
            niz => niz.ToArray());

        modelBuilder.Entity<DoctorVisit>()
            .Property(v => v.Simptomi)
            .HasConversion(simptomiConverter, simptomiComparer);

        // Sifriranje osjetljivog polja na razini stupca: dijagnoza se u bazu sprema kao AES
        // sifrat, a u aplikaciji je vidljiva kao otvoreni tekst.
        if (_enkripcija != null)
        {
            EncryptionService enc = _enkripcija;
            var sifraConverter = new ValueConverter<string, string>(
                otvoreno => string.IsNullOrEmpty(otvoreno) ? otvoreno : enc.EncryptString(otvoreno),
                sifrat => string.IsNullOrEmpty(sifrat) ? sifrat : enc.DecryptString(sifrat));

            modelBuilder.Entity<DoctorVisit>()
                .Property(v => v.Dijagnoza)
                .HasConversion(sifraConverter);
        }

        base.OnModelCreating(modelBuilder);
    }
}
