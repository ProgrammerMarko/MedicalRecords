using System;

namespace MedicalRecords.Models;

/// <summary>
/// Podaci koji prate dogadaj podsjetnika na uzimanje lijeka (<c>OnMedicationReminder</c>).
/// </summary>
public class MedicationReminderEventArgs : EventArgs
{
    /// <summary>Lijek za koji je nastupilo vrijeme uzimanja.</summary>
    public Medication Lijek { get; }

    /// <summary>Vrijeme kada je podsjetnik okinut.</summary>
    public DateTime Vrijeme { get; }

    public MedicationReminderEventArgs(Medication lijek, DateTime vrijeme)
    {
        Lijek = lijek;
        Vrijeme = vrijeme;
    }
}
