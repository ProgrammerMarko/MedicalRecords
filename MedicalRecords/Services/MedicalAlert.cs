namespace MedicalRecords.Services;

/// <summary>Razina ozbiljnosti medicinskog upozorenja.</summary>
public enum AlertRazina
{
    Info,
    Upozorenje,
    Hitno
}

/// <summary>
/// Delegat preko kojeg pozadinski servisi (podsjetnici, analiza trendova) salju medicinska
/// upozorenja prema korisnickom sucelju. Sucelje na njega vjesa vlastitu metodu koja poruku
/// prikazuje korisniku.
/// </summary>
public delegate void MedicalAlertHandler(string poruka, AlertRazina razina);
