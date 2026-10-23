using DocumentGeneratorMobile.Models;
using DocumentGeneratorMobile.Services;

namespace DocumentGeneratorMobile.Pages;

public partial class SettingsPage : ContentPage
{
    public SettingsPage()
    {
        InitializeComponent();
        LoadSettings();
    }

    private void LoadSettings()
    {
        var settings = DocumentRepository.LoadSettings();
        CompanyNameEntry.Text = settings.CompanyName;
        CompanyAddressEntry.Text = settings.CompanyAddress;
        CompanyInnEntry.Text = settings.CompanyInn;
        CompanyPhoneEntry.Text = settings.CompanyPhone;
        OutputFolderEntry.Text = settings.OutputFolder;
    }

    private void SaveClicked(object sender, EventArgs e)
    {
        var settings = new AppSettings
        {
            CompanyName = CompanyNameEntry.Text?.Trim() ?? string.Empty,
            CompanyAddress = CompanyAddressEntry.Text?.Trim() ?? string.Empty,
            CompanyInn = CompanyInnEntry.Text?.Trim() ?? string.Empty,
            CompanyPhone = CompanyPhoneEntry.Text?.Trim() ?? string.Empty,
            OutputFolder = OutputFolderEntry.Text?.Trim() ?? string.Empty
        };

        if (string.IsNullOrWhiteSpace(settings.OutputFolder))
        {
            settings.OutputFolder = DocumentRepository.ResolveOutputFolder();
        }

        DocumentRepository.SaveSettings(settings);
        StatusLabel.Text = "Настройки сохранены";
    }

    private async void OpenFolderClicked(object sender, EventArgs e)
    {
        var folder = string.IsNullOrWhiteSpace(OutputFolderEntry.Text)
            ? DocumentRepository.ResolveOutputFolder()
            : OutputFolderEntry.Text.Trim();

        Directory.CreateDirectory(folder);
        await Launcher.OpenAsync(new OpenFolderRequest
        {
            InitialFolder = new ReadOnlyFolder(folder)
        });
    }
}
