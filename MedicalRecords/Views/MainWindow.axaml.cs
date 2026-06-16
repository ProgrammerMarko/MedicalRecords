using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Notifications;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using MedicalRecords.Models;
using MedicalRecords.Services;
using MedicalRecords.ViewModels;

namespace MedicalRecords.Views;

public partial class MainWindow : Window
{
    private readonly WindowNotificationManager _obavijesti;

    public MainWindow()
    {
        InitializeComponent();

        // Upravitelj skocnih (toast) obavijesti vezan uz ovaj prozor.
        _obavijesti = new WindowNotificationManager(this)
        {
            Position = NotificationPosition.BottomRight,
            MaxItems = 3
        };

        // DataContext se postavlja izvana (App.axaml.cs), pa se na dogadaj pretplacujemo kad stigne.
        DataContextChanged += (_, _) =>
        {
            if (Model != null)
            {
                Model.ObavijestZatrazena -= PrikaziObavijest;
                Model.ObavijestZatrazena += PrikaziObavijest;
            }
        };
    }

    private MainWindowViewModel? Model => DataContext as MainWindowViewModel;

    /// <summary>Prikazuje podsjetnik na lijek kao skocnu obavijest (poziva se na UI dretvi).</summary>
    private void PrikaziObavijest(string poruka, AlertRazina razina)
    {
        NotificationType tip = razina switch
        {
            AlertRazina.Hitno => NotificationType.Error,
            AlertRazina.Upozorenje => NotificationType.Warning,
            _ => NotificationType.Information
        };

        _obavijesti.Show(new Notification("Podsjetnik na lijek", poruka, tip));
    }

    // --- Izbornik: Datoteka ---

    private async void UvozCsv_Click(object? sender, RoutedEventArgs e)
    {
        TopLevel? top = TopLevel.GetTopLevel(this);
        if (top is null || Model is null)
        {
            return;
        }

        var datoteke = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Odaberi CSV datoteku s nalazima",
            AllowMultiple = false,
            FileTypeFilter = new[] { new FilePickerFileType("CSV datoteke") { Patterns = new[] { "*.csv" } } }
        });

        IStorageFile? datoteka = datoteke.FirstOrDefault();
        string? putanja = datoteka?.TryGetLocalPath();
        if (putanja != null)
        {
            await Model.UveziCsvAsync(putanja);
        }
    }

    private async void IzvozXml_Click(object? sender, RoutedEventArgs e)
    {
        string? putanja = await OdaberiSpremanjeAsync("kartica.aes", "Sifrirana kartica", "*.aes");
        if (putanja != null && Model != null)
        {
            await Model.IzveziXmlSifriranoAsync(putanja);
        }
    }

    private async void IzvozCsv_Click(object? sender, RoutedEventArgs e)
    {
        string? putanja = await OdaberiSpremanjeAsync("nalazi_za_lijecnika.csv", "CSV datoteke", "*.csv");
        if (putanja != null && Model != null)
        {
            await Model.IzveziCsvLijecnikAsync(putanja);
        }
    }

    private async void IzvozHl7_Click(object? sender, RoutedEventArgs e)
    {
        string? putanja = await OdaberiSpremanjeAsync("kartica_hl7.xml", "XML datoteke", "*.xml");
        if (putanja != null && Model != null)
        {
            await Model.IzveziHl7Async(putanja);
        }
    }

    private void Izlaz_Click(object? sender, RoutedEventArgs e) => Close();

    // --- Izbornik: Pogled ---

    private async void Vitalni_Click(object? sender, RoutedEventArgs e)
    {
        if (Model is null)
        {
            return;
        }

        var prozor = new VitalSignsWindow(Model);
        await prozor.ShowDialog(this);
    }

    private async void DodajLijek_Click(object? sender, RoutedEventArgs e)
    {
        if (Model is null)
        {
            return;
        }

        var dijalog = new LijekWindow();
        Medication? rezultat = await dijalog.ShowDialog<Medication?>(this);
        if (rezultat != null)
        {
            await Model.SpremiNoviLijekAsync(rezultat);
        }
    }

    // --- Izbornik: Uredi ---

    private async void DodajPosjet_Click(object? sender, RoutedEventArgs e)
    {
        if (Model is null)
        {
            return;
        }

        var dijalog = new PosjetWindow();
        DoctorVisit? rezultat = await dijalog.ShowDialog<DoctorVisit?>(this);
        if (rezultat != null)
        {
            await Model.SpremiNoviPosjetAsync(rezultat);
        }
    }

    private async void Detalji_Click(object? sender, RoutedEventArgs e) => await OtvoriDetaljeAsync();

    private async void Tablica_DoubleTapped(object? sender, TappedEventArgs e) => await OtvoriDetaljeAsync();

    private async Task OtvoriDetaljeAsync()
    {
        if (Model is null)
        {
            return;
        }

        if (Model.OdabraniZapis?.Zapis is DoctorVisit posjet)
        {
            var dijalog = new PosjetWindow(posjet);
            DoctorVisit? rezultat = await dijalog.ShowDialog<DoctorVisit?>(this);
            if (rezultat != null)
            {
                await Model.AzurirajPosjetAsync(rezultat);
            }
        }
        else
        {
            Model.StatusPoruka = "Uredivanje je dostupno za posjete; nalaz je prikazan u donjem panelu.";
        }
    }

    // --- Izbornik: Pomoc ---

    private async void OProgramu_Click(object? sender, RoutedEventArgs e)
    {
        var prozor = new Window
        {
            Title = "O aplikaciji",
            Width = 440,
            Height = 220,
            CanResize = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = new TextBlock
            {
                Margin = new Thickness(20),
                TextWrapping = TextWrapping.Wrap,
                Text = "MedicalRecords - osobna medicinska kartica i zdravstveni dnevnik.\n\n" +
                       "Projektni zadatak iz predmeta Desktop aplikacije (tema 33).\n" +
                       "Tehnologije: Avalonia UI, .NET 8, Entity Framework Core, SQLite."
            }
        };

        await prozor.ShowDialog(this);
    }

    // --- Stablo ---

    private void Stablo_SelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (Model != null && StabloPrikaz.SelectedItem is StabloCvor cvor)
        {
            Model.OdaberiIzStabla(cvor);
        }
    }

    private async Task<string?> OdaberiSpremanjeAsync(string predlozenoIme, string nazivVrste, string uzorak)
    {
        TopLevel? top = TopLevel.GetTopLevel(this);
        if (top is null)
        {
            return null;
        }

        IStorageFile? datoteka = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Spremi datoteku",
            SuggestedFileName = predlozenoIme,
            FileTypeChoices = new[] { new FilePickerFileType(nazivVrste) { Patterns = new[] { uzorak } } }
        });

        return datoteka?.TryGetLocalPath();
    }
}
