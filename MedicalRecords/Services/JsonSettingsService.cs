using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using MedicalRecords.Models;

namespace MedicalRecords.Services;

/// <summary>
/// Ucitavanje i spremanje korisnickih postavki u JSON datoteku pomocu System.Text.Json.
/// </summary>
public class JsonSettingsService
{
    private readonly string _putanja;
    private static readonly JsonSerializerOptions Opcije = new() { WriteIndented = true };

    public JsonSettingsService(string putanja = "settings.json")
    {
        _putanja = putanja;
    }

    public async Task<AppSettings> UcitajAsync()
    {
        if (!File.Exists(_putanja))
        {
            return new AppSettings();
        }

        string json = await File.ReadAllTextAsync(_putanja);
        return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
    }

    public async Task SpremiAsync(AppSettings postavke)
    {
        string json = JsonSerializer.Serialize(postavke, Opcije);
        await File.WriteAllTextAsync(_putanja, json);
    }
}
