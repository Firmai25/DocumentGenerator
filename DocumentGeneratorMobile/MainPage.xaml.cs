using System.Globalization;
using Microsoft.Maui.Storage;

namespace DocumentGeneratorMobile;

public partial class MainPage : ContentPage
{
    private const string DraftKey = "document_draft";

    public MainPage()
    {
        InitializeComponent();

        RequestDatePicker.Date = DateTime.Today;
        LoadingDatePicker.Date = DateTime.Today;
        UnloadingDatePicker.Date = DateTime.Today.AddDays(1);

        var saved = Preferences.Get(DraftKey, string.Empty);
        if (!string.IsNullOrWhiteSpace(saved))
        {
            try
            {
                var draft = System.Text.Json.JsonSerializer.Deserialize<DocumentDraft>(saved);
                if (draft is not null)
                {
                    LoadDraft(draft);
                }
            }
            catch
            {
                // ignore invalid saved state
            }
        }
    }

    private void LoadDraft(DocumentDraft draft)
    {
        DocumentNumberEntry.Text = draft.DocumentNumber;
        SenderEntry.Text = draft.Sender;
        LegalAddressEntry.Text = draft.LegalAddress;
        RequestNumberEntry.Text = draft.RequestNumber;
        RequestDatePicker.Date = draft.RequestDate;
        LoadingDatePicker.Date = draft.LoadingDate;
        LoadingPlaceEntry.Text = draft.LoadingPlace;
        UnloadingDatePicker.Date = draft.UnloadingDate;
        UnloadingPlaceEntry.Text = draft.UnloadingPlace;
        PriceEntry.Text = draft.Price.ToString(CultureInfo.InvariantCulture);
    }

    private DocumentDraft BuildDraft()
    {
        var draft = new DocumentDraft
        {
            DocumentNumber = DocumentNumberEntry.Text?.Trim() ?? string.Empty,
            Sender = SenderEntry.Text?.Trim() ?? string.Empty,
            LegalAddress = LegalAddressEntry.Text?.Trim() ?? string.Empty,
            RequestNumber = RequestNumberEntry.Text?.Trim() ?? string.Empty,
            RequestDate = RequestDatePicker.Date,
            LoadingDate = LoadingDatePicker.Date,
            LoadingPlace = LoadingPlaceEntry.Text?.Trim() ?? string.Empty,
            UnloadingDate = UnloadingDatePicker.Date,
            UnloadingPlace = UnloadingPlaceEntry.Text?.Trim() ?? string.Empty,
            Price = decimal.TryParse(PriceEntry.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var v) ? v : 0m
        };

        Preferences.Set(DraftKey, System.Text.Json.JsonSerializer.Serialize(draft));
        return draft;
    }

    private async void CreateDocumentClicked(object sender, EventArgs e)
    {
        var draft = BuildDraft();

        if (string.IsNullOrWhiteSpace(draft.DocumentNumber) || string.IsNullOrWhiteSpace(draft.Sender) ||
            string.IsNullOrWhiteSpace(draft.LegalAddress) || string.IsNullOrWhiteSpace(draft.LoadingPlace) ||
            string.IsNullOrWhiteSpace(draft.UnloadingPlace) || draft.Price <= 0)
        {
            StatusLabel.Text = "Заполните обязательные поля: номер, отправитель, адрес, места погрузки/выгрузки и цену.";
            return;
        }

        try
        {
            var outputPath = DocumentGeneratorService.CreateDocument(draft);
            StatusLabel.Text = $"Документ создан: {outputPath}";
            await DisplayAlert("Готово", $"Файл создан:\n{outputPath}", "OK");
        }
        catch (Exception ex)
        {
            StatusLabel.Text = ex.Message;
            await DisplayAlert("Ошибка", ex.Message, "OK");
        }
    }

    private async void OpenFolderClicked(object sender, EventArgs e)
    {
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "DocumentGenerator");
        Directory.CreateDirectory(folder);

        await Launcher.OpenAsync(new OpenFileRequest
        {
            File = new ReadOnlyFile(Path.Combine(folder, "dummy.txt"))
        });
    }
}
