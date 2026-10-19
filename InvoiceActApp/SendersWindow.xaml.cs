using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace InvoiceActApp;

/// <summary>Редактирование сохранённых отправителей: переименовать, поправить адрес и реквизиты, добавить, удалить.</summary>
public partial class SendersWindow : Window
{
    private readonly List<SenderRecord> _senders;
    private SenderRecord? _editing; // null — создаём нового
    private bool _loading;

    public SendersWindow(List<SenderRecord> senders)
    {
        _senders = senders;
        InitializeComponent();
        Refresh(_senders.OrderBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase).FirstOrDefault());
    }

    private void Refresh(SenderRecord? select)
    {
        var query = SearchBox.Text.Trim();
        var items = _senders
            .Where(s => query == "" || s.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase))
            .OrderBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        _loading = true;
        SenderList.ItemsSource = items;
        if (select is not null && items.Contains(select)) SenderList.SelectedItem = select;
        _loading = false;

        ShowRecord(SenderList.SelectedItem as SenderRecord);
    }

    private void ShowRecord(SenderRecord? rec)
    {
        _editing = rec;
        CardTitle.Text = rec is null ? "Новый отправитель" : "Редактирование";
        DeleteBtn.IsEnabled = rec is not null;
        Info.Text = "";

        NameBox.Text = rec?.Name ?? "";
        AddressBox.Text = rec?.LegalAddress ?? "";
        SetType(Req1Type, rec?.Req1Type ?? "ИНН");
        Req1Value.Text = rec?.Req1Value ?? "";
        SetType(Req2Type, rec?.Req2Type ?? "");
        Req2Value.Text = rec?.Req2Value ?? "";
    }

    private static void SetType(ComboBox box, string type) =>
        box.SelectedItem = box.Items.OfType<ComboBoxItem>().FirstOrDefault(i => (i.Content as string) == type)
                           ?? box.Items[0];

    private static string TypeOf(ComboBox box) =>
        (box.SelectedItem as ComboBoxItem)?.Content as string is { } t && t != "— нет —" ? t : "";

    private void ShowInfo(string text, bool ok)
    {
        Info.Foreground = new SolidColorBrush(ok ? Color.FromRgb(0x04, 0x78, 0x57) : Color.FromRgb(0xDC, 0x26, 0x26));
        Info.Text = text;
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_senders is not null) Refresh(_editing);
    }

    private void SenderList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        ShowRecord(SenderList.SelectedItem as SenderRecord);
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        _loading = true;
        SenderList.SelectedItem = null;
        _loading = false;
        ShowRecord(null);
        NameBox.Focus();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var name = NameBox.Text.Trim();
        if (name == "") { ShowInfo("Укажите наименование.", false); return; }
        if (_senders.Any(s => s != _editing && string.Equals(s.Name, name, StringComparison.CurrentCultureIgnoreCase)))
        {
            ShowInfo("Отправитель с таким названием уже есть в списке.", false);
            return;
        }
        if (AddressBox.Text.Trim() == "") { ShowInfo("Укажите юридический адрес.", false); return; }

        var type1 = TypeOf(Req1Type);
        var type2 = TypeOf(Req2Type);
        var value1 = Req1Value.Text.Trim();
        var value2 = Req2Value.Text.Trim();

        if (value1 == "") { ShowInfo($"Заполните значение: {type1}.", false); return; }
        if (Requisites.Check(type1, value1) is { } err1) { ShowInfo(err1 + ".", false); return; }

        if (type2 == "" && value2 != "") { ShowInfo("Выберите тип второго реквизита или очистите его значение.", false); return; }
        if (type2 != "")
        {
            if (type2 == type1) { ShowInfo("Реквизиты 1 и 2 не должны быть одного типа.", false); return; }
            if (value2 == "") { ShowInfo($"Заполните значение: {type2} (или выберите «— нет —»).", false); return; }
            if (Requisites.Check(type2, value2) is { } err2) { ShowInfo(err2 + ".", false); return; }
        }

        var rec = _editing ?? new SenderRecord();
        rec.Name = name;
        rec.LegalAddress = AddressBox.Text.Trim();
        rec.Req1Type = type1; rec.Req1Value = value1;
        rec.Req2Type = type2; rec.Req2Value = value2;
        if (_editing is null) _senders.Add(rec);

        try { SenderStore.Save(_senders); }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Не удалось сохранить список", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        Refresh(rec);
        ShowInfo("Сохранено.", true);
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (_editing is not { } rec) return;

        var answer = MessageBox.Show($"Удалить «{rec.Name}» из сохранённых отправителей?\nУже созданные документы не изменятся.",
            "Удаление", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);
        if (answer != MessageBoxResult.Yes) return;

        _senders.Remove(rec);
        try { SenderStore.Save(_senders); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Не удалось сохранить список"); }

        Refresh(_senders.OrderBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase).FirstOrDefault());
    }
}
