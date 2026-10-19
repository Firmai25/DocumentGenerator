using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;

namespace InvoiceActApp;

public partial class HistoryWindow : Window
{
    private readonly List<HistoryEntry> _all;

    /// <summary>Запись, данные которой нужно перенести в форму (кнопка «Создать копию»).</summary>
    public HistoryEntry? EntryToCopy { get; private set; }

    public HistoryWindow(List<HistoryEntry> entries)
    {
        _all = entries; // присваиваем до InitializeComponent: поиск срабатывает при загрузке
        InitializeComponent();
        Refresh();
    }

    private HistoryEntry? Selected => Grid.SelectedItem as HistoryEntry;

    private void Refresh()
    {
        var query = SearchBox.Text.Trim();
        IEnumerable<HistoryEntry> items = _all.OrderByDescending(e => e.CreatedAt);
        if (query != "")
            items = items.Where(e =>
                e.Number.Contains(query, StringComparison.CurrentCultureIgnoreCase) ||
                e.Sender.Contains(query, StringComparison.CurrentCultureIgnoreCase));

        var list = items.ToList();
        Grid.ItemsSource = list;
        EmptyText.Text = _all.Count == 0 ? "История пока пуста" : "Ничего не найдено";
        EmptyText.Visibility = list.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        UpdateButtons();
    }

    private void UpdateButtons()
    {
        var has = Selected is not null;
        CopyBtn.IsEnabled = OpenBtn.IsEnabled = FolderBtn.IsEnabled = DeleteBtn.IsEnabled = has;
    }

    private static IEnumerable<string> ExistingFiles(HistoryEntry e) =>
        new[] { e.InvoicePath, e.ActPath }.Where(p => p != "" && File.Exists(p));

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_all is not null) Refresh();
    }

    private void Grid_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateButtons();

    private void Grid_DoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (Selected is not null) Open_Click(sender, e);
    }

    private void Copy_Click(object sender, RoutedEventArgs e)
    {
        if (Selected is not { } entry) return;
        EntryToCopy = entry;
        DialogResult = true;
    }

    private void Open_Click(object sender, RoutedEventArgs e)
    {
        if (Selected is not { } entry) return;
        var files = ExistingFiles(entry).ToList();
        if (files.Count == 0)
        {
            MessageBox.Show("Файлы не найдены: возможно, их переместили или удалили.",
                "Нет файлов", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            foreach (var path in files)
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Не удалось открыть файл", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Folder_Click(object sender, RoutedEventArgs e)
    {
        if (Selected is not { } entry) return;
        var files = ExistingFiles(entry).ToList();
        if (files.Count == 0)
        {
            MessageBox.Show("Файлы не найдены: возможно, их переместили или удалили.",
                "Нет файлов", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            ShowInFolder(files);
        }
        catch
        {
            // запасной вариант: откроется папка с выделенным первым файлом
            try { Process.Start("explorer.exe", $"/select,\"{files[0]}\""); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr ILCreateFromPathW(string path);

    [DllImport("shell32.dll")]
    private static extern void ILFree(IntPtr pidl);

    [DllImport("shell32.dll")]
    private static extern int SHOpenFolderAndSelectItems(IntPtr pidlFolder, uint cidl, IntPtr[] apidl, uint flags);

    /// <summary>Открывает папку в проводнике и выделяет сразу все указанные файлы (они лежат в одной папке).</summary>
    private static void ShowInFolder(List<string> files)
    {
        var folderPidl = ILCreateFromPathW(Path.GetDirectoryName(files[0])!);
        var itemPidls = files.Select(ILCreateFromPathW).Where(p => p != IntPtr.Zero).ToArray();
        try
        {
            if (folderPidl == IntPtr.Zero || itemPidls.Length == 0)
                throw new InvalidOperationException("Не удалось определить путь к файлам.");
            if (SHOpenFolderAndSelectItems(folderPidl, (uint)itemPidls.Length, itemPidls, 0) != 0)
                throw new InvalidOperationException("Проводник не смог выделить файлы.");
        }
        finally
        {
            if (folderPidl != IntPtr.Zero) ILFree(folderPidl);
            foreach (var pidl in itemPidls) ILFree(pidl);
        }
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (Selected is not { } entry) return;
        var answer = MessageBox.Show(
            $"Удалить запись «{entry.KindText} № {entry.Number}» из истории?\nСами файлы документов останутся на диске.",
            "Удаление из истории", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes) return;

        _all.Remove(entry);
        try { HistoryStore.Save(_all); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Не удалось сохранить историю"); }
        Refresh();
    }
}
