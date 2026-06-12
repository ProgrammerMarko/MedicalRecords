using System;
using System.Security.Cryptography;
using System.Text;

namespace MedicalRecords.Services;

/// <summary>
/// Servis za simetricnu enkripciju osjetljivih medicinskih podataka pomocu AES-128.
/// Kljuc se izvodi iz lozinke funkcijom PBKDF2, a inicijalizacijski vektor (IV) generira
/// se nasumicno za svaku enkripciju i sprema na pocetak rezultata kako bi desifriranje
/// bilo moguce. Koristi se i za sifriranje izvoza (XML) i za osjetljiva polja u bazi.
/// </summary>
public class EncryptionService
{
    private const int VelicinaKljucaBitovi = 128;
    private const int VelicinaIvBajtovi = 16;
    private const int BrojIteracija = 100_000;

    // Fiksna sol za izvod kljuca iz lozinke. U stvarnoj primjeni bila bi tajna i jedinstvena.
    private static readonly byte[] Sol = Encoding.UTF8.GetBytes("MedicalRecords-sol-2026");

    private readonly byte[] _kljuc;

    public EncryptionService(string lozinka)
    {
        // PBKDF2 izvodi 128-bitni (16-bajtni) kljuc iz korisnicke lozinke.
        using var derivacija = new Rfc2898DeriveBytes(lozinka, Sol, BrojIteracija, HashAlgorithmName.SHA256);
        _kljuc = derivacija.GetBytes(VelicinaKljucaBitovi / 8);
    }

    /// <summary>Sifrira niz bajtova. Rezultat sadrzi IV na pocetku, zatim sifrirani sadrzaj.</summary>
    public byte[] Encrypt(byte[] otvoreniTekst)
    {
        using var aes = Aes.Create();
        aes.KeySize = VelicinaKljucaBitovi;
        aes.Key = _kljuc;
        aes.GenerateIV();

        using var encryptor = aes.CreateEncryptor();
        byte[] sifrirano = encryptor.TransformFinalBlock(otvoreniTekst, 0, otvoreniTekst.Length);

        byte[] rezultat = new byte[aes.IV.Length + sifrirano.Length];
        Buffer.BlockCopy(aes.IV, 0, rezultat, 0, aes.IV.Length);
        Buffer.BlockCopy(sifrirano, 0, rezultat, aes.IV.Length, sifrirano.Length);
        return rezultat;
    }

    /// <summary>Desifrira niz bajtova koji na pocetku sadrzi IV.</summary>
    public byte[] Decrypt(byte[] sifriraniTekst)
    {
        using var aes = Aes.Create();
        aes.KeySize = VelicinaKljucaBitovi;
        aes.Key = _kljuc;

        byte[] iv = new byte[VelicinaIvBajtovi];
        Buffer.BlockCopy(sifriraniTekst, 0, iv, 0, iv.Length);
        aes.IV = iv;

        using var decryptor = aes.CreateDecryptor();
        return decryptor.TransformFinalBlock(sifriraniTekst, iv.Length, sifriraniTekst.Length - iv.Length);
    }

    /// <summary>Sifrira tekst i vraca ga kao Base64 niz.</summary>
    public string EncryptString(string tekst)
    {
        byte[] sifrirano = Encrypt(Encoding.UTF8.GetBytes(tekst));
        return Convert.ToBase64String(sifrirano);
    }

    /// <summary>Desifrira Base64 niz natrag u izvorni tekst.</summary>
    public string DecryptString(string base64)
    {
        byte[] desifrirano = Decrypt(Convert.FromBase64String(base64));
        return Encoding.UTF8.GetString(desifrirano);
    }
}
