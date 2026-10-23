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

        Directory.CreateDirectory(settings.OutputFolder);
        DocumentRepository.SaveSettings(settings);
        StatusLabel.Text = "Настройки сохранены";
    }

    private async void SelectInvoiceTemplateClicked(object sender, EventArgs e)
    {
        await SelectTemplateAsync("invoice");
    }

    private async void SelectActTemplateClicked(object sender, EventArgs e)
    {
        await SelectTemplateAsync("act");
    }

    private async Task SelectTemplateAsync(string kind)
    {
        try
        {
            var result = await FilePicker.PickAsync(new PickOptions
            {
                PickerTitle = kind == "act" ? "Выберите шаблон акта (.docx)" : "Выберите шаблон счёта (.docx)"
            });

            if (result is null) return;
            TemplateManager.ImportCustomTemplate(result.FullPath, kind);
            StatusLabel.Text = kind == "act" ? "Шаблон акта обновлён" : "Шаблон счёта обновлён";
        }
        catch (Exception ex)
        {
            StatusLabel.Text = ex.Message;
        }
    }

    private void ResetTemplatesClicked(object sender, EventArgs e)
    {
        TemplateManager.EnsureDefaultTemplates();
        StatusLabel.Text = "Шаблоны восстановлены";
    }
}
