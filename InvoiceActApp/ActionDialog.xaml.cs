using System.Windows;

namespace InvoiceActApp;

public enum PostAction { None, Open, Print, Folder }

public partial class ActionDialog : Window
{
    public PostAction Choice { get; private set; } = PostAction.None;

    public ActionDialog(IEnumerable<string> fileNames)
    {
        InitializeComponent();
        FilesText.Text = string.Join("\n", fileNames.Select(n => "• " + n));
    }

    private void Choose(PostAction action)
    {
        Choice = action;
        DialogResult = true;
    }

    private void Open_Click(object sender, RoutedEventArgs e)    => Choose(PostAction.Open);
    private void Print_Click(object sender, RoutedEventArgs e)   => Choose(PostAction.Print);
    private void Folder_Click(object sender, RoutedEventArgs e)  => Choose(PostAction.Folder);
    private void Nothing_Click(object sender, RoutedEventArgs e) => Choose(PostAction.None);
}
