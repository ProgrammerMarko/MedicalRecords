using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core.Plugins;
using System.Linq;
using Avalonia.Markup.Xaml;
using MedicalRecords.Data;
using MedicalRecords.ViewModels;
using MedicalRecords.Views;

namespace MedicalRecords;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Izbjegavamo dvostruku validaciju iz Avalonije i CommunityToolkita.
            DisableAvaloniaDataAnnotationValidation();

            var repozitorij = new MedicalRepository("medical.db");
            var viewModel = new MainWindowViewModel(repozitorij);
            var prozor = new MainWindow { DataContext = viewModel };

            // Baza i podaci ucitavaju se asinkrono nakon sto se prozor prikaze.
            prozor.Opened += async (_, _) => await viewModel.InicijalizirajAsync();

            // Pri zatvaranju zaustavljamo pozadinsku dretvu podsjetnika.
            desktop.ShutdownRequested += (_, _) => viewModel.Zaustavi();

            desktop.MainWindow = prozor;
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void DisableAvaloniaDataAnnotationValidation()
    {
        var dataValidationPluginsToRemove =
            BindingPlugins.DataValidators.OfType<DataAnnotationsValidationPlugin>().ToArray();

        foreach (var plugin in dataValidationPluginsToRemove)
        {
            BindingPlugins.DataValidators.Remove(plugin);
        }
    }
}
