using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;

namespace InvoiceActApp;

public partial class MainWindow : Window
{
    private static readonly CultureInfo Ru = CultureInfo.GetCultureInfo("ru-RU");
    private static readonly Brush ErrorBrush = MakeBrush(0xDC, 0x26, 0x26);

    private AppSettings _settings;
    private readonly List<HistoryEntry> _history;
    private readonly List<SenderRecord> _senders;
    private readonly ObservableCollection<string> _senderNames = new();
    private readonly HashSet<FrameworkElement> _errorFields = new();
    private readonly DispatcherTimer _draftTimer;
    private bool _suppress;               // не подтягивать данные отправителя, пока форма меняется программно
    private bool _formattingPrice;        // защита от повторного форматирования цены
    private bool _skipDraftOnClose;       // при перезапуске черновик уже сохранён
    private string? _lastCreatedSnapshot; // форма в момент создания документов — такой черновик не храним
    private string _suggestedNumber = ""; // номер, подставленный автоматически

    private static Brush MakeBrush(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }

    public MainWindow()
    {
        InitializeComponent();
        RestorePlacement();

        _settings = AppSettings.Load();
        if (TemplateStore.MigrateFrom(_settings))
        {
            try { _settings.Save(); } catch { /* перенос шаблонов повторится при следующем запуске */ }
        }
        _history = HistoryStore.Load();
        _senders = SenderStore.Load();

        foreach (var r in _senders.OrderBy(r => r.Name, StringComparer.CurrentCultureIgnoreCase))
            _senderNames.Add(r.Name);
        Sender.ItemsSource = _senderNames;

        // Красная подсветка поля снимается, как только его начали исправлять
        AddHandler(TextBoxBase.TextChangedEvent, new TextChangedEventHandler(AnyText_Changed));
        AddHandler(Selector.SelectionChangedEvent, new SelectionChangedEventHandler(AnySelection_Changed));

        RestoreDraft();
        ApplySuggestedNumber();
        _draftTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        _draftTimer.Tick += (_, _) => SaveDraft();
        _draftTimer.Start();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        _draftTimer.Stop();
        if (!_skipDraftOnClose) SaveDraft();
        SavePlacement();

        if (_settings.AutoBackupEnabled)
        {
            try { BackupService.RunAuto(_settings.AutoBackupDir); }
            catch { /* папка может быть недоступна — это не повод мешать закрытию */ }
        }

        base.OnClosing(e);
    }

    // ================= Размер и положение окна =================

    private void RestorePlacement()
    {
        var p = AppData.Load<WindowPlacement>("window.json");
        if (p.Width <= 0 || p.Height <= 0) return; // ничего не сохранено

        // Окно должно хотя бы частично попадать на экран: монитор могли отключить
        var screen = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
                              SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        var visible = Rect.Intersect(new Rect(p.Left, p.Top, p.Width, p.Height), screen);
        if (visible.IsEmpty || visible.Width < 120 || visible.Height < 80) return;

        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = p.Left;
        Top = p.Top;
        Width = Math.Max(p.Width, MinWidth);
        Height = Math.Max(p.Height, MinHeight);
        if (p.Maximized) WindowState = WindowState.Maximized;
    }

    private void SavePlacement()
    {
        try
        {
            var bounds = WindowState == WindowState.Normal ? new Rect(Left, Top, Width, Height) : RestoreBounds;
            AppData.Save("window.json", new WindowPlacement
            {
                Left = bounds.Left, Top = bounds.Top, Width = bounds.Width, Height = bounds.Height,
                Maximized = WindowState == WindowState.Maximized,
            });
        }
        catch { /* не критично */ }
    }

    // ================= Черновик формы =================

    private FormDraft ReadDraft() => new()
    {
        DocNumber = DocNumber.Text, Sender = Sender.Text, LegalAddress = LegalAddress.Text,
        Req1Type = TypeOf(Req1Type) is { Length: > 0 } t1 ? t1 : "ИНН", Req1Value = Req1Value.Text,
        Req2Type = TypeOf(Req2Type), Req2Value = Req2Value.Text,
        RequestNumber = RequestNumber.Text, RequestDate = RequestDate.SelectedDate,
        LoadingDate = LoadingDate.SelectedDate, LoadingPlace = LoadingPlace.Text,
        UnloadingDate = UnloadingDate.SelectedDate, UnloadingPlace = UnloadingPlace.Text,
        Price = Price.Text,
    };

    /// <summary>Сохраняет форму; пустую форму и только что созданный документ черновиком не считаем.</summary>
    private void SaveDraft()
    {
        try
        {
            var draft = ReadDraft();
            var probe = ReadDraft();
            if (probe.DocNumber.Trim() == _suggestedNumber) probe.DocNumber = ""; // один лишь автономер — не черновик
            if (probe.IsEmpty || JsonSerializer.Serialize(draft) == _lastCreatedSnapshot)
                AppData.Delete("draft.json");
            else
                AppData.Save("draft.json", draft);
        }
        catch { /* черновик — удобство, а не необходимость */ }
    }

    private void RestoreDraft()
    {
        var draft = AppData.Load<FormDraft>("draft.json");
        if (draft.IsEmpty) return;

        _suppress = true;
        Sender.Text = draft.Sender;
        LegalAddress.Text = draft.LegalAddress;
        SetType(Req1Type, draft.Req1Type);
        Req1Value.Text = draft.Req1Value;
        SetType(Req2Type, draft.Req2Type);
        Req2Value.Text = draft.Req2Value;
        DocNumber.Text = draft.DocNumber;
        RequestNumber.Text = draft.RequestNumber;
        RequestDate.SelectedDate = draft.RequestDate;
        LoadingDate.SelectedDate = draft.LoadingDate;
        LoadingPlace.Text = draft.LoadingPlace;
        UnloadingDate.SelectedDate = draft.UnloadingDate;
        UnloadingPlace.Text = draft.UnloadingPlace;
        Price.Text = draft.Price;
        _suppress = false;

        ShowStatus("Восстановлен черновик прошлого сеанса. Очистить форму можно кнопкой в шапке.", ok: true);
    }

    // ================= Кнопки создания =================

    private void CreateInvoice_Click(object sender, RoutedEventArgs e) => Generate(invoice: true,  act: false);
    private void CreateAct_Click(object sender, RoutedEventArgs e)     => Generate(invoice: false, act: true);
    private void CreateBoth_Click(object sender, RoutedEventArgs e)    => Generate(invoice: true,  act: true);

    private void Generate(bool invoice, bool act)
    {
        Status.Text = "";
        if (!TryReadForm(out var data)) return;

        var missing = new List<string>();
        if (invoice && !File.Exists(TemplateStore.InvoicePath)) missing.Add("счёта");
        if (act && !File.Exists(TemplateStore.ActPath))         missing.Add("акта");
        if (missing.Count > 0)
        {
            MessageBox.Show($"Не загружен шаблон {string.Join(" и ", missing)}.\n\n" +
                            "Откройте «Настройки» и нажмите «Заменить…» рядом с нужным шаблоном.",
                "Нет шаблонов", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            var outDir = ResolveOutputDir(data);
            Directory.CreateDirectory(outDir);

            var num = SafeName(data.DocumentNumber);

            // Номер уже занят? Предупреждаем, прежде чем что-то перезаписать
            var conflicts = FindConflicts(data, invoice, act,
                Path.Combine(outDir, $"Счёт № {num}.docx"), Path.Combine(outDir, $"Акт № {num}.docx"));
            if (conflicts.Count > 0)
            {
                var question = "Номер документа уже используется:\n\n" +
                               string.Join("\n", conflicts.Select(c => "• " + c)) +
                               "\n\nЗаменить и продолжить?";
                if (MessageBox.Show(question, "Номер уже существует", MessageBoxButton.YesNo,
                        MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
                {
                    ShowStatus("Создание отменено — измените номер документа.", ok: false);
                    return;
                }
            }

            var values = data.ToPlaceholders();
            foreach (var kv in _settings.Own.ToPlaceholders()) values[kv.Key] = kv.Value;

            var created = new List<string>();
            var paths = new List<string>();
            var unresolved = new SortedSet<string>();
            string invoicePath = "", actPath = "";

            if (invoice)
            {
                var name = $"Счёт № {num}.docx";
                invoicePath = Path.Combine(outDir, name);
                foreach (var u in DocumentGenerator.Fill(TemplateStore.InvoicePath, invoicePath, values)) unresolved.Add(u);
                created.Add(name);
                paths.Add(invoicePath);
            }
            if (act)
            {
                var name = $"Акт № {num}.docx";
                actPath = Path.Combine(outDir, name);
                foreach (var u in DocumentGenerator.Fill(TemplateStore.ActPath, actPath, values)) unresolved.Add(u);
                created.Add(name);
                paths.Add(actPath);
            }

            var isNewSender = false;
            try { isNewSender = SaveSender(data); }
            catch { /* список отправителей не критичен для создания документов */ }

            try { SupersedeHistory(data.DocumentNumber, invoice, act); AddHistory(data, invoice, act, invoicePath, actPath); }
            catch { /* история тоже не критична */ }

            ShowStatus("✓ Создано: " + string.Join(", ", created)
                       + (isNewSender ? " · отправитель добавлен в список" : ""), ok: true);

            _lastCreatedSnapshot = JsonSerializer.Serialize(ReadDraft());
            SaveDraft(); // документ создан — черновик больше не нужен

            if (unresolved.Count > 0) WarnUnresolved(unresolved);

            var action = _settings.AfterCreate switch
            {
                AfterCreate.Open => PostAction.Open,
                AfterCreate.Print => PostAction.Print,
                AfterCreate.Nothing => PostAction.None,
                _ => AskAction(created),
            };
            RunAction(action, paths);
        }
        catch (IOException)
        {
            MessageBox.Show("Не удалось сохранить файл. Возможно, он открыт в Word — закройте его и повторите.",
                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>Метки, которые остались в документе без значения, — почти всегда опечатка в шаблоне.</summary>
    private void WarnUnresolved(IEnumerable<string> unresolved)
    {
        var lines = unresolved.Select(u => TemplateChecker.Suggest(u) is { } s ? $"• {u} — возможно, {s}" : $"• {u}");
        var answer = MessageBox.Show("В созданных документах остались метки, которых программа не знает — скорее всего, опечатка в шаблоне:\n\n" +
                        string.Join("\n", lines) +
                        "\n\nОткрыть шаблон для исправления?",
            "Проверьте шаблон", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (answer != MessageBoxResult.Yes) return;

        // Открываем тот шаблон, в котором найдена хотя бы одна из оставшихся меток (или оба, если непонятно)
        try
        {
            var withTypo = unresolved.ToHashSet();
            var targets = new List<string>();
            foreach (var path in new[] { TemplateStore.InvoicePath, TemplateStore.ActPath })
                if (File.Exists(path) && DocumentGenerator.FindPlaceholders(path).Any(withTypo.Contains))
                    targets.Add(path);
            if (targets.Count == 0) targets.AddRange(new[] { TemplateStore.InvoicePath, TemplateStore.ActPath }.Where(File.Exists));

            foreach (var path in targets)
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            ShowStatus("Исправьте метку в шаблоне и создайте документ заново.", ok: false);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось открыть шаблон: {ex.Message}\n\nОткройте его кнопкой «Открыть» в «Настройках».",
                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    /// <summary>Папка для документов с учётом выбранной раскладки (по годам, месяцам или отправителям).</summary>
    private string ResolveOutputDir(InvoiceData d)
    {
        var today = DateTime.Today;
        var sub = _settings.Layout switch
        {
            FolderLayout.Year => today.ToString("yyyy"),
            FolderLayout.YearMonth => Path.Combine(today.ToString("yyyy"), today.ToString("MM")),
            FolderLayout.Sender => FolderName(d.Sender),
            _ => "",
        };
        return sub == "" ? _settings.OutputDir : Path.Combine(_settings.OutputDir, sub);
    }

    /// <summary>Название отправителя → безопасное имя папки: «ООО "Пумба"» → «ООО Пумба».</summary>
    private static string FolderName(string name)
    {
        var clean = name.Replace("\"", "").Replace("«", "").Replace("»", "");
        clean = SafeName(clean).Trim().TrimEnd('.');
        if (clean.Length > 60) clean = clean[..60].TrimEnd();
        return clean == "" ? "Без названия" : clean;
    }

    private PostAction AskAction(List<string> created)
    {
        var dialog = new ActionDialog(created) { Owner = this };
        dialog.ShowDialog();
        return dialog.Choice;
    }

    /// <summary>Выполняет выбранное действие: открыть, напечатать, показать папку.</summary>
    private void RunAction(PostAction action, List<string> paths)
    {
        try
        {
            switch (action)
            {
                case PostAction.Open:
                    foreach (var path in paths)
                        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
                    break;

                case PostAction.Print:
                    // Печать на принтер по умолчанию через Word (команда «Печать» из контекстного меню файла)
                    foreach (var path in paths)
                        Process.Start(new ProcessStartInfo(path)
                        {
                            Verb = "print",
                            UseShellExecute = true,
                            CreateNoWindow = true,
                            WindowStyle = ProcessWindowStyle.Hidden,
                        });
                    break;

                case PostAction.Folder:
                    Process.Start(new ProcessStartInfo(Path.GetDirectoryName(paths[0])!) { UseShellExecute = true });
                    break;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Не удалось выполнить действие: {ex.Message}\n\nФайлы сохранены в папке:\n{Path.GetDirectoryName(paths[0])}",
                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    // ================= Проверка номера и перезапуск =================

    /// <summary>Номер после последнего созданного документа; пусто, если истории ещё нет.</summary>
    private string SuggestNextNumber()
    {
        var last = _history
            .OrderByDescending(h => h.CreatedAt)
            .Select(h => h.Data.DocumentNumber)
            .FirstOrDefault(n => !string.IsNullOrWhiteSpace(n));
        return last is null ? "" : NumberSuggester.Next(last.Trim()) ?? "";
    }

    /// <summary>Подставляет следующий номер, но только если поле номера пустое — ваш номер не затирается.</summary>
    private void ApplySuggestedNumber()
    {
        _suggestedNumber = SuggestNextNumber();
        if (string.IsNullOrWhiteSpace(DocNumber.Text)) DocNumber.Text = _suggestedNumber;
    }

    private static bool SameNumber(string a, string b) =>
        string.Equals(a.Trim(), b.Trim(), StringComparison.CurrentCultureIgnoreCase);

    /// <summary>Что помешает создать документы без последствий: существующие файлы и использованный ранее номер.</summary>
    private List<string> FindConflicts(InvoiceData d, bool invoice, bool act, string invoicePath, string actPath)
    {
        var result = new List<string>();
        var filesExist = false;

        if (invoice && File.Exists(invoicePath))
        {
            result.Add($"файл «{Path.GetFileName(invoicePath)}» уже есть в папке и будет заменён;");
            filesExist = true;
        }
        if (act && File.Exists(actPath))
        {
            result.Add($"файл «{Path.GetFileName(actPath)}» уже есть в папке и будет заменён;");
            filesExist = true;
        }

        var used = _history
            .Where(h => SameNumber(h.Data.DocumentNumber, d.DocumentNumber) && ((invoice && h.HasInvoice) || (act && h.HasAct)))
            .OrderByDescending(h => h.CreatedAt)
            .FirstOrDefault();

        // Если файлы и так найдены у того же отправителя, повторять то же из истории незачем
        if (used is not null && (!filesExist || !SameNumber(used.Data.Sender, d.Sender)))
            result.Add($"этот номер уже был у документа для «{used.Data.Sender}» от {used.CreatedAt:dd.MM.yyyy}.");

        return result;
    }

    /// <summary>Новый документ с тем же номером заменяет старый: убираем устаревшие записи из истории.</summary>
    private void SupersedeHistory(string number, bool invoice, bool act)
    {
        foreach (var h in _history.Where(h => SameNumber(h.Data.DocumentNumber, number)).ToList())
        {
            if (invoice && h.HasInvoice) { h.HasInvoice = false; h.InvoicePath = ""; }
            if (act && h.HasAct) { h.HasAct = false; h.ActPath = ""; }
            if (!h.HasInvoice && !h.HasAct) _history.Remove(h);
        }
    }

    private void Restart()
    {
        _draftTimer.Stop();
        SaveDraft();
        _skipDraftOnClose = true; // чтобы старый экземпляр не перезаписал черновик после запуска нового
        try { Process.Start(new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = true }); }
        catch { MessageBox.Show("Не удалось перезапустить программу. Запустите её заново вручную.", "Перезапуск"); }
        Application.Current.Shutdown();
    }

    // ================= История и настройки =================

    private void AddHistory(InvoiceData data, bool invoice, bool act, string invoicePath, string actPath)
    {
        _history.Add(new HistoryEntry
        {
            CreatedAt = DateTime.Now,
            HasInvoice = invoice, HasAct = act,
            InvoicePath = invoicePath, ActPath = actPath,
            Data = data,
        });
        HistoryStore.Save(_history);
    }

    private void History_Click(object sender, RoutedEventArgs e)
    {
        var window = new HistoryWindow(_history) { Owner = this };
        if (window.ShowDialog() == true && window.EntryToCopy is { } entry)
            FillForm(entry.Data);
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        var window = new SettingsWindow(_settings) { Owner = this };
        var accepted = window.ShowDialog();
        if (window.RestartRequired) { Restart(); return; }
        if (accepted != true) return;

        _settings = window.Result;
        try
        {
            _settings.Save();
            ShowStatus("Настройки сохранены.", ok: true);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Не удалось сохранить настройки", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    /// <summary>Переносит данные старого документа в форму; номер подставляется новый.</summary>
    private void FillForm(InvoiceData d)
    {
        ClearErrors();
        _suppress = true;
        Sender.SelectedItem = null;
        Sender.Text = d.Sender;
        LegalAddress.Text = d.LegalAddress;
        SetType(Req1Type, d.Req1Type);
        Req1Value.Text = d.Req1Value;
        SetType(Req2Type, d.Req2Type);
        Req2Value.Text = d.Req2Value;

        DocNumber.Text = "";
        RequestNumber.Text = d.RequestNumber;
        RequestDate.SelectedDate = d.RequestDate;
        LoadingDate.SelectedDate = d.LoadingDate;
        LoadingPlace.Text = d.LoadingPlace;
        UnloadingDate.SelectedDate = d.UnloadingDate;
        UnloadingPlace.Text = d.UnloadingPlace;
        Price.Text = d.Price.ToString("0.##", Ru);
        _suppress = false;

        ApplySuggestedNumber();
        ShowStatus("Данные подставлены из истории — проверьте номер документа.", ok: true);
        DocNumber.Focus();
        DocNumber.SelectAll();
    }

    // ================= Отправители =================

    private SenderRecord? FindSender(string name) =>
        _senders.FirstOrDefault(r => string.Equals(r.Name, name.Trim(), StringComparison.CurrentCultureIgnoreCase));

    private void Sender_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppress || Sender.SelectedItem is not string name) return;
        if (FindSender(name) is not { } rec) return;

        LegalAddress.Text = rec.LegalAddress;
        SetType(Req1Type, rec.Req1Type);
        Req1Value.Text = rec.Req1Value;
        SetType(Req2Type, rec.Req2Type);
        Req2Value.Text = rec.Req2Value;
    }

    private static void SetType(ComboBox box, string type) =>
        box.SelectedItem = box.Items.OfType<ComboBoxItem>().FirstOrDefault(i => (i.Content as string) == type)
                           ?? box.Items[0];

    /// <summary>Добавляет нового отправителя или обновляет данные существующего. Возвращает true, если он новый.</summary>
    private bool SaveSender(InvoiceData d)
    {
        var existing = FindSender(d.Sender);
        var rec = new SenderRecord
        {
            Name = existing?.Name ?? d.Sender,
            LegalAddress = d.LegalAddress,
            Req1Type = d.Req1Type, Req1Value = d.Req1Value,
            Req2Type = d.Req2Type, Req2Value = d.Req2Value,
        };

        _suppress = true;
        try
        {
            if (existing is null)
            {
                _senders.Add(rec);
                var index = _senderNames.TakeWhile(n =>
                    string.Compare(n, rec.Name, StringComparison.CurrentCultureIgnoreCase) < 0).Count();
                _senderNames.Insert(index, rec.Name);
            }
            else
            {
                _senders[_senders.IndexOf(existing)] = rec;
            }
        }
        finally { _suppress = false; }

        SenderStore.Save(_senders);
        return existing is null;
    }

    private void ManageSenders_Click(object sender, RoutedEventArgs e)
    {
        new SendersWindow(_senders) { Owner = this }.ShowDialog();

        // Список мог измениться: перестраиваем подсказки, не трогая введённый в форме текст
        var text = Sender.Text;
        _suppress = true;
        _senderNames.Clear();
        foreach (var r in _senders.OrderBy(r => r.Name, StringComparer.CurrentCultureIgnoreCase))
            _senderNames.Add(r.Name);
        Sender.Text = text;
        _suppress = false;
    }

    private void DeleteSender_Click(object sender, RoutedEventArgs e)
    {
        if (FindSender(Sender.Text) is not { } rec)
        {
            ShowStatus("Этого отправителя нет в сохранённом списке.", ok: false);
            return;
        }

        var answer = MessageBox.Show($"Удалить «{rec.Name}» из сохранённых отправителей?", "Удаление",
            MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes) return;

        _suppress = true;
        _senders.Remove(rec);
        _senderNames.Remove(rec.Name);
        Sender.SelectedItem = null;
        Sender.Text = "";
        LegalAddress.Text = "";
        Req1Value.Text = "";
        Req2Value.Text = "";
        Req1Type.SelectedIndex = 0;
        Req2Type.SelectedIndex = 0;
        _suppress = false;

        try { SenderStore.Save(_senders); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Не удалось сохранить список"); return; }

        ShowStatus($"Отправитель «{rec.Name}» удалён из списка.", ok: true);
    }

    // ================= Очистка формы, статус, подсветка ошибок =================

    private void ClearForm_Click(object sender, RoutedEventArgs e)
    {
        ClearErrors();
        _suppress = true;
        Sender.SelectedItem = null;
        Sender.Text = "";
        foreach (var box in new[] { DocNumber, RequestNumber, LegalAddress, Req1Value, Req2Value,
                                    LoadingPlace, UnloadingPlace, Price })
            box.Text = "";
        RequestDate.SelectedDate = null;
        LoadingDate.SelectedDate = null;
        UnloadingDate.SelectedDate = null;
        Req1Type.SelectedIndex = 0;
        Req2Type.SelectedIndex = 0;
        _suppress = false;

        Status.Text = "";
        ApplySuggestedNumber();
        SaveDraft();

        // Номер уже подставлен — переходим сразу к отправителю; если подсказки нет (первый документ), ставим курсор в номер
        if (DocNumber.Text != "") Sender.Focus();
        else DocNumber.Focus();
    }

    private void ShowStatus(string text, bool ok)
    {
        Status.Foreground = ok ? MakeBrush(0x04, 0x78, 0x57) : MakeBrush(0x6B, 0x72, 0x80);
        Status.Text = text;
    }

    private void ShowError(string text)
    {
        Status.Foreground = ErrorBrush;
        Status.Text = text;
    }

    /// <summary>Красная рамка у поля (для календаря — у обёртки вокруг него).</summary>
    private void SetError(FrameworkElement field, bool error)
    {
        if (error) _errorFields.Add(field); else _errorFields.Remove(field);

        FrameworkElement target = field is DatePicker && field.Parent is Border frame ? frame : field;
        switch (target)
        {
            case Border b:
                if (error) b.BorderBrush = ErrorBrush; else b.ClearValue(Border.BorderBrushProperty);
                break;
            case Control c:
                if (error) c.BorderBrush = ErrorBrush; else c.ClearValue(Control.BorderBrushProperty);
                break;
        }
    }

    private void ClearErrors()
    {
        foreach (var field in _errorFields.ToList()) SetError(field, false);
    }

    private void AnyText_Changed(object sender, TextChangedEventArgs e)
    {
        if (_errorFields.Count == 0 || e.OriginalSource is not TextBox tb) return;
        // Для поля внутри составного элемента (календарь, список с вводом) подсветка хранится на самом элементе
        SetError(tb.TemplatedParent as FrameworkElement ?? tb, false);
    }

    private void AnySelection_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_errorFields.Count > 0 && e.OriginalSource is ComboBox box) SetError(box, false);
    }

    private void ShowFieldErrors(List<(FrameworkElement Field, string Message)> errors)
    {
        foreach (var (field, _) in errors) SetError(field, true);
        errors[0].Field.BringIntoView();
        errors[0].Field.Focus();
        ShowError("Проверьте выделенные поля: " + string.Join("; ", errors.Select(x => x.Message)) + ".");
    }

    // ================= Поле «Цена»: пробелы между разрядами при вводе =================

    private void Price_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_formattingPrice) return;

        var text = Price.Text;
        var caret = Price.CaretIndex;
        var formatted = FormatPrice(text);
        if (formatted == text) return;

        // Сколько значимых символов (без пробелов) стояло слева от курсора
        var before = FormatPrice(text[..Math.Min(caret, text.Length)]).Count(ch => ch != ' ');

        _formattingPrice = true;
        Price.Text = formatted;

        var pos = 0;
        for (var count = 0; pos < formatted.Length && count < before; pos++)
            if (formatted[pos] != ' ') count++;
        Price.CaretIndex = pos;
        _formattingPrice = false;
    }

    /// <summary>«20000,5» → «20 000,5». Оставляет только цифры и один десятичный разделитель (до 2 знаков).</summary>
    private static string FormatPrice(string raw)
    {
        var integer = new StringBuilder();
        var fraction = new StringBuilder();
        var hasSeparator = false;

        foreach (var ch in raw)
        {
            if (char.IsDigit(ch))
            {
                if (!hasSeparator) integer.Append(ch);
                else if (fraction.Length < 2) fraction.Append(ch);
            }
            else if ((ch == ',' || ch == '.') && !hasSeparator)
            {
                hasSeparator = true;
            }
        }

        var digits = integer.ToString();
        while (digits.Length > 1 && digits[0] == '0') digits = digits[1..]; // «007» → «7»
        if (digits == "" && hasSeparator) digits = "0";                      // «,5» → «0,5»

        var grouped = new StringBuilder();
        for (var i = 0; i < digits.Length; i++)
        {
            if (i > 0 && (digits.Length - i) % 3 == 0) grouped.Append(' ');
            grouped.Append(digits[i]);
        }

        return hasSeparator ? $"{grouped},{fraction}" : grouped.ToString();
    }

    // ================= Чтение и проверка формы =================

    private bool TryReadForm(out InvoiceData data)
    {
        data = new InvoiceData();
        ClearErrors();

        // Ошибки собираются в порядке полей на форме: первое проблемное поле получает фокус
        var errors = new List<(FrameworkElement Field, string Message)>();
        void Need(FrameworkElement field, string text, string message)
        {
            if (string.IsNullOrWhiteSpace(text)) errors.Add((field, message));
        }

        Need(DocNumber, DocNumber.Text, "укажите номер документа");

        var rd = RequestDate.SelectedDate;
        if (rd is null && !string.IsNullOrWhiteSpace(RequestDate.Text))
            errors.Add((RequestDate, "дата заявки указана неверно (очистите поле или выберите дату в календаре)"));

        Need(Sender, Sender.Text, "укажите отправителя");
        Need(LegalAddress, LegalAddress.Text, "укажите юридический адрес");

        // Реквизиты: первый обязателен, второй — нет
        var type1 = TypeOf(Req1Type);
        var type2 = TypeOf(Req2Type);
        var value1 = Req1Value.Text.Trim();
        var value2 = Req2Value.Text.Trim();

        if (value1 == "") errors.Add((Req1Value, $"укажите {type1}"));
        else if (Requisites.Check(type1, value1) is { } err1) errors.Add((Req1Value, err1));

        if (type2 == "" && value2 != "")
            errors.Add((Req2Type, "выберите тип второго реквизита или очистите его значение"));
        else if (type2 != "")
        {
            if (type2 == type1) errors.Add((Req2Type, "реквизиты 1 и 2 не должны быть одного типа"));
            else if (value2 == "") errors.Add((Req2Value, $"укажите {type2} или выберите «— нет —»"));
            else if (Requisites.Check(type2, value2) is { } err2) errors.Add((Req2Value, err2));
        }

        if (LoadingDate.SelectedDate is null) errors.Add((LoadingDate, "укажите дату погрузки"));
        Need(LoadingPlace, LoadingPlace.Text, "укажите место погрузки");
        if (UnloadingDate.SelectedDate is null) errors.Add((UnloadingDate, "укажите дату выгрузки"));
        Need(UnloadingPlace, UnloadingPlace.Text, "укажите место выгрузки");

        var priceText = Price.Text.Replace(" ", "").Replace('.', ',');
        // MaxLength в XAML не мешает вставить текст длиннее 15 символов — проверяем разряды отдельно
        var tooLong = priceText.Replace(",", "").Length > 12;
        var priceOk = !tooLong && decimal.TryParse(priceText, NumberStyles.Number, Ru, out var price) && price > 0;
        if (!priceOk)
            errors.Add((Price, priceText == "" ? "укажите цену"
                : tooLong ? "цена слишком большая — максимум 999 999 999 999"
                : "цена должна быть положительным числом"));

        if (errors.Count > 0)
        {
            ShowFieldErrors(errors);
            return false;
        }

        var ld = LoadingDate.SelectedDate!.Value;
        var ud = UnloadingDate.SelectedDate!.Value;

        // Мягкие проверки: показываем предупреждение, но решает пользователь
        var warnings = new List<string>();
        if (ud < ld) warnings.Add("Дата выгрузки раньше даты погрузки.");
        if (rd is { } r && r > ld) warnings.Add("Дата заявки позже даты погрузки.");
        foreach (var (type, value) in new[] { (type1, value1), (type2, value2) })
            if (type != "" && ChecksumWarning(type, value) is { } w) warnings.Add(w);

        if (warnings.Count > 0)
        {
            var text = "Проверьте данные:\n\n" + string.Join("\n", warnings.Select(w => "• " + w))
                       + "\n\nВсё равно создать документы?";
            if (MessageBox.Show(text, "Возможна ошибка", MessageBoxButton.YesNo,
                    MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
                return false;
        }

        data = new InvoiceData
        {
            DocumentNumber = DocNumber.Text.Trim(), Sender = Sender.Text.Trim(),
            LegalAddress = LegalAddress.Text.Trim(),
            Req1Type = type1, Req1Value = value1, Req2Type = type2, Req2Value = value2,
            RequestNumber = RequestNumber.Text.Trim(), RequestDate = rd,
            LoadingDate = ld, LoadingPlace = LoadingPlace.Text.Trim(),
            UnloadingDate = ud, UnloadingPlace = UnloadingPlace.Text.Trim(),
            Price = price,
        };
        return true;
    }

    private static string TypeOf(ComboBox box) =>
        (box.SelectedItem as ComboBoxItem)?.Content as string is { } t && t != "— нет —" ? t : "";

    /// <summary>Мягкая проверка контрольного числа (КПП контрольного числа не имеет).</summary>
    private static string? ChecksumWarning(string type, string value) => type switch
    {
        "ИНН" when !Requisites.InnOk(value) => "Контрольное число ИНН не сходится — возможна опечатка.",
        "ОГРН" when !Requisites.OgrnOk(value) => "Контрольное число ОГРН не сходится — возможна опечатка.",
        _ => null,
    };

    private static string SafeName(string s) =>
        string.Concat(s.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
}
