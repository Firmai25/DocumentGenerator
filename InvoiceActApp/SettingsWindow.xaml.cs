using System.Diagnostics;
using System.IO;
using System.Windows;
using DocumentFormat.OpenXml.Packaging;
using Microsoft.Win32;

namespace InvoiceActApp;

public partial class SettingsWindow : Window
{
    public AppSettings Result { get; private set; } = new();

    /// <summary>После восстановления из копии программу нужно перезапустить, чтобы загрузить новые данные.</summary>
    public bool RestartRequired { get; private set; }

    public SettingsWindow(AppSettings current)
    {
        InitializeComponent();
        Fill(current);
    }

    private void Fill(AppSettings s)
    {
        FillPaths(s);

        var o = s.Own;
        OwnName.Text = o.Name;       OwnAddress.Text = o.Address;
        OwnInn.Text = o.Inn;         OwnKpp.Text = o.Kpp;        OwnOgrn.Text = o.Ogrn;
        OwnBank.Text = o.Bank;       OwnBik.Text = o.Bik;
        OwnAccount.Text = o.Account; OwnCorr.Text = o.CorrAccount;
        OwnDirector.Text = o.Director; OwnPhone.Text = o.Phone;

        AutoBackupBox.IsChecked = s.AutoBackupEnabled;
        AutoBackupDirBox.Text = s.AutoBackupDir;
        RefreshAutoInfo();
    }

    private void FillPaths(AppSettings s)
    {
        OutDir.Text = s.OutputDir;
        LayoutBox.SelectedIndex = (int)s.Layout;
        AfterBox.SelectedIndex = (int)s.AfterCreate;
        RefreshTemplateInfo();
    }

    // ---------- Шаблоны (загружаются сразу, без кнопки «Сохранить») ----------

    private void RefreshTemplateInfo()
    {
        InvoiceTplInfo.Text = Describe(TemplateStore.InvoicePath);
        ActTplInfo.Text = Describe(TemplateStore.ActPath);
    }

    private static string Describe(string path) => File.Exists(path)
        ? $"{Path.GetFileName(path)} · изменён {File.GetLastWriteTime(path):dd.MM.yyyy HH:mm}"
        : "не загружен";

    private void ReplaceInvoice_Click(object sender, RoutedEventArgs e) => ReplaceTemplate(TemplateStore.InvoicePath, "Загрузить шаблон счёта");
    private void ReplaceAct_Click(object sender, RoutedEventArgs e)     => ReplaceTemplate(TemplateStore.ActPath, "Загрузить шаблон акта");
    private void OpenInvoice_Click(object sender, RoutedEventArgs e)    => OpenTemplate(TemplateStore.InvoicePath);
    private void OpenAct_Click(object sender, RoutedEventArgs e)        => OpenTemplate(TemplateStore.ActPath);
    private void CheckInvoice_Click(object sender, RoutedEventArgs e)   => CheckTemplate(TemplateStore.InvoicePath, "счёта");
    private void CheckAct_Click(object sender, RoutedEventArgs e)       => CheckTemplate(TemplateStore.ActPath, "акта");

    private void ReplaceTemplate(string target, string title)
    {
        var dialog = new OpenFileDialog { Title = title, Filter = "Документы Word (*.docx)|*.docx" };
        if (dialog.ShowDialog(this) != true) return;

        try
        {
            using (WordprocessingDocument.Open(dialog.FileName, false)) { } // проверка, что это настоящий .docx
            TemplateStore.Import(dialog.FileName, target);
            RefreshTemplateInfo();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Не удалось загрузить шаблон. Убедитесь, что это документ Word (.docx) и он не повреждён.\n\n" + ex.Message,
                "Шаблон", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void OpenTemplate(string path)
    {
        if (!File.Exists(path))
        {
            MessageBox.Show("Шаблон ещё не загружен. Нажмите «Заменить…» и выберите файл.", "Шаблон",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Не удалось открыть шаблон", MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    /// <summary>Ищет в шаблоне метки, которых программа не знает (опечатки), и подсказывает похожие.</summary>
    private void CheckTemplate(string path, string name)
    {
        if (!File.Exists(path))
        {
            MessageBox.Show($"Шаблон {name} ещё не загружен.", "Проверка шаблона", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try
        {
            var found = DocumentGenerator.FindPlaceholders(path);
            var unknown = found.Where(p => !TemplateChecker.Known.Contains(p)).ToList();

            if (unknown.Count == 0)
            {
                MessageBox.Show(found.Count == 0
                        ? $"В шаблоне {name} не найдено ни одной метки {{{{…}}}}. Возможно, подставлять данные нечему."
                        : $"Шаблон {name}: найдено меток — {found.Count}, все распознаны.",
                    "Проверка шаблона", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var lines = unknown.Select(u => TemplateChecker.Suggest(u) is { } s ? $"• {u} — возможно, {s}" : $"• {u}");
            MessageBox.Show($"В шаблоне {name} найдены неизвестные метки (вероятно, опечатки):\n\n" +
                            string.Join("\n", lines) +
                            $"\n\nОстальных меток распознано: {found.Count - unknown.Count}. Исправьте шаблон кнопкой «Открыть».",
                "Проверка шаблона", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Не удалось проверить шаблон", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    // ---------- Папки ----------

    private void BrowseOutDir_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Папка для сохранения документов" };
        if (Directory.Exists(OutDir.Text)) dialog.InitialDirectory = OutDir.Text;
        if (dialog.ShowDialog(this) == true) OutDir.Text = dialog.FolderName;
    }

    private void BrowseAutoDir_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Папка для автоматических копий" };
        if (Directory.Exists(AutoBackupDirBox.Text)) dialog.InitialDirectory = AutoBackupDirBox.Text;
        if (dialog.ShowDialog(this) == true) AutoBackupDirBox.Text = dialog.FolderName;
    }

    private void AutoBackupDirBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e) => RefreshAutoInfo();

    private void RefreshAutoInfo()
    {
        if (AutoBackupInfo is null) return;
        AutoBackupInfo.Text = BackupService.LastAuto(AutoBackupDirBox.Text.Trim()) is { } last
            ? $"Последняя автоматическая копия: {last:dd.MM.yyyy HH:mm}"
            : "Автоматических копий в этой папке ещё нет.";
    }

    // ---------- Резервная копия вручную ----------

    private void Backup_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog
        {
            Title = "Сохранить резервную копию",
            Filter = "Резервная копия (*.zip)|*.zip",
            FileName = $"Счёт-и-акт-копия-{DateTime.Now:yyyy-MM-dd}.zip",
        };
        if (dialog.ShowDialog(this) != true) return;

        try
        {
            BackupService.Create(dialog.FileName);
            MessageBox.Show($"Резервная копия сохранена:\n{dialog.FileName}", "Готово",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Не удалось создать копию", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Restore_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Title = "Выберите резервную копию", Filter = "Резервная копия (*.zip)|*.zip" };
        if (dialog.ShowDialog(this) != true) return;

        var answer = MessageBox.Show(
            "Текущие отправители и история будут заменены данными из копии, а ваши реквизиты и шаблоны счёта и акта — обновлены.\n" +
            "Перед этим программа сохранит копию текущих данных в папку Backups.\n\nПродолжить?",
            "Восстановление", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);
        if (answer != MessageBoxResult.Yes) return;

        try
        {
            BackupService.Restore(dialog.FileName);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Не удалось восстановить данные", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        MessageBox.Show("Данные восстановлены. Программа перезапустится, чтобы применить их.", "Готово",
            MessageBoxButton.OK, MessageBoxImage.Information);
        RestartRequired = true;
        DialogResult = false; // закрываем окно без сохранения настроек поверх восстановленных
    }

    /// <summary>Сбрасывает папку сохранения, раскладку и действие после создания; реквизиты, шаблоны и автокопию не трогаем.</summary>
    private void Reset_Click(object sender, RoutedEventArgs e) => FillPaths(new AppSettings());

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var outDir = OutDir.Text.Trim();
        if (outDir == "")
        {
            MessageBox.Show("Укажите папку для сохранения документов.", "Проверьте данные",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        try { outDir = Path.GetFullPath(outDir); }
        catch
        {
            MessageBox.Show("Путь к папке указан неверно.", "Проверьте данные",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var autoDir = AutoBackupDirBox.Text.Trim();
        if (AutoBackupBox.IsChecked == true && autoDir == "")
        {
            MessageBox.Show("Укажите папку для автоматических копий или снимите галочку.", "Проверьте данные",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        Result = new AppSettings
        {
            OutputDir = outDir,
            Layout = (FolderLayout)LayoutBox.SelectedIndex,
            AfterCreate = (AfterCreate)AfterBox.SelectedIndex,
            AutoBackupEnabled = AutoBackupBox.IsChecked == true,
            AutoBackupDir = autoDir,
            Own = new OwnCompany
            {
                Name = OwnName.Text.Trim(),       Address = OwnAddress.Text.Trim(),
                Inn = OwnInn.Text.Trim(),         Kpp = OwnKpp.Text.Trim(),    Ogrn = OwnOgrn.Text.Trim(),
                Bank = OwnBank.Text.Trim(),       Bik = OwnBik.Text.Trim(),
                Account = OwnAccount.Text.Trim(), CorrAccount = OwnCorr.Text.Trim(),
                Director = OwnDirector.Text.Trim(), Phone = OwnPhone.Text.Trim(),
            },
        };
        DialogResult = true;
    }
}
