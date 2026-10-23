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
        var history = DocumentRepository.LoadHistory();
        HistoryList.ItemsSource = history;
    }

    private void RefreshClicked(object sender, EventArgs e)
    {
        RefreshHistory();
    }

    private async void ClearHistoryClicked(object sender, EventArgs e)
    {
        var result = await DisplayAlert("Подтвердите", "Удалить все записи истории?", "Да", "Нет");
        if (!result) return;

        DocumentRepository.SaveHistory(new List<GeneratedDocumentRecord>());
        RefreshHistory();
    }
}
