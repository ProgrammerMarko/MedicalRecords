using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;
using MedicalRecords.Models;

namespace MedicalRecords.Services;

/// <summary>
/// Serijalizacija medicinske kartice u XML i spremanje u datoteku. Podrzava citljivi
/// (nesifrirani) XML te sifrirano spremanje gdje se serijalizirani XML dodatno zastiti
/// AES enkripcijom prije zapisa na disk.
/// </summary>
public class XmlStorageService
{
    private readonly EncryptionService _enkripcija;
    private readonly XmlSerializer _serializer = new(typeof(MedicalCard));

    public XmlStorageService(EncryptionService enkripcija)
    {
        _enkripcija = enkripcija;
    }

    public string Serijaliziraj(MedicalCard kartica)
    {
        using var sw = new StringWriter();
        _serializer.Serialize(sw, kartica);
        return sw.ToString();
    }

    public MedicalCard Deserijaliziraj(string xml)
    {
        using var sr = new StringReader(xml);
        return (MedicalCard)_serializer.Deserialize(sr)!;
    }

    /// <summary>Sprema citljivi (nesifrirani) XML.</summary>
    public async Task SpremiXmlAsync(MedicalCard kartica, string putanja)
    {
        await File.WriteAllTextAsync(putanja, Serijaliziraj(kartica), Encoding.UTF8);
    }

    /// <summary>Serijalizira karticu u XML, sifrira je AES-om i sprema binarno na disk.</summary>
    public async Task SpremiSifriranoAsync(MedicalCard kartica, string putanja)
    {
        byte[] otvoreno = Encoding.UTF8.GetBytes(Serijaliziraj(kartica));
        byte[] sifrirano = _enkripcija.Encrypt(otvoreno);
        await File.WriteAllBytesAsync(putanja, sifrirano);
    }

    /// <summary>Cita sifriranu datoteku, desifrira sadrzaj i deserijalizira u karticu.</summary>
    public async Task<MedicalCard> UcitajSifriranoAsync(string putanja)
    {
        byte[] sifrirano = await File.ReadAllBytesAsync(putanja);
        byte[] otvoreno = _enkripcija.Decrypt(sifrirano);
        return Deserijaliziraj(Encoding.UTF8.GetString(otvoreno));
    }
}
