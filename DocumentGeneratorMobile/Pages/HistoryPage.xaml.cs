using DocumentGeneratorMobile.Models;
using DocumentGeneratorMobile.Services;

namespace DocumentGeneratorMobile.Pages;

public partial class HistoryPage : ContentPage
{
    public HistoryPage()
    {
        InitializeComponent();
        RefreshHistory();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        RefreshHistory();
    }

    private void RefreshHistory()
    {
        HistoryList.ItemsSource = DocumentRepository.LoadHistory();
    }

    private void RefreshClicked(object sender, EventArgs e) => RefreshHistory();

    private async void ClearHistoryClicked(object sender, EventArgs e)
    {
        var confirm = await DisplayAlert("Подтвердите", "Удалить все записи истории?", "Да", "Нет");
        if (!confirm) return;

        DocumentRepository.SaveHistory(new List<GeneratedDocumentRecord>());
        RefreshHistory();
    }
}
