using System.Globalization;
using DocumentGeneratorMobile.Models;
using DocumentGeneratorMobile.Services;
using Microsoft.Maui.Storage;

namespace DocumentGeneratorMobile.Pages;

public partial class MainPage : ContentPage
{
    public MainPage()
    {
        InitializeComponent();

        var draft = DocumentRepository.LoadDraft();
        if (draft is not null)
        {
            LoadDraft(draft);
        }

        RequestDatePicker.Date = DateTime.Today;
        LoadingDatePicker.Date = DateTime.Today;
        UnloadingDatePicker.Date = DateTime.Today.AddDays(1);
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
            Price = decimal.TryParse(PriceEntry.Text, NumberStyles.Number, CultureInfo.InvariantCulture, out var price) ? price : 0m
        };

        DocumentRepository.SaveDraft(draft);
        return draft;
    }

    private async void CreateInvoiceClicked(object sender, EventArgs e)
    {
        await GenerateAsync(GenerationMode.Invoice);
    }

    private async void CreateActClicked(object sender, EventArgs e)
    {
        await GenerateAsync(GenerationMode.Act);
    }

    private async void CreateBothClicked(object sender, EventArgs e)
    {
        await GenerateAsync(GenerationMode.Both);
    }

    private async Task GenerateAsync(GenerationMode mode)
    {
        var draft = BuildDraft();

        if (string.IsNullOrWhiteSpace(draft.DocumentNumber) || string.IsNullOrWhiteSpace(draft.Sender) ||
            string.IsNullOrWhiteSpace(draft.LegalAddress) || string.IsNullOrWhiteSpace(draft.LoadingPlace) ||
            string.IsNullOrWhiteSpace(draft.UnloadingPlace) || draft.Price <= 0)
        {
            StatusLabel.Text = "Заполните поля: номер, отправитель, адрес, места погрузки/выгрузки и цену.";
            return;
        }

        try
        {
            var generatedFiles = DocumentGeneratorService.CreateDocuments(draft, mode);
            var history = DocumentRepository.LoadHistory();

            foreach (var file in generatedFiles)
            {
                var fileType = Path.GetFileNameWithoutExtension(file).StartsWith("Акт", StringComparison.OrdinalIgnoreCase) ? "Акт" : "Счёт";
                history.Insert(0, new GeneratedDocumentRecord
                {
                    FileName = Path.GetFileName(file),
                    FilePath = file,
                    Number = draft.DocumentNumber,
                    Sender = draft.Sender,
                    Type = fileType,
                    CreatedAt = DateTime.Now
                });
            }

            DocumentRepository.SaveHistory(history);
            StatusLabel.Text = $"Создано {generatedFiles.Count} документ(а).";
            await DisplayAlert("Готово", string.Join(Environment.NewLine, generatedFiles), "OK");
        }
        catch (Exception ex)
        {
            StatusLabel.Text = ex.Message;
            await DisplayAlert("Ошибка", ex.Message, "OK");
        }
    }
}
