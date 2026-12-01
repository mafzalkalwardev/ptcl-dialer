using System.Windows;

namespace PtclDialer;

public partial class ContactWindow : Window
{
    public ContactWindow(string number)
        : this("", number, null)
    {
    }

    public ContactWindow(string name, string number, string? notes)
    {
        InitializeComponent();
        NameBox.Text = name;
        NumberBox.Text = number;
        NotesBox.Text = notes ?? "";
    }

    public string ContactName => NameBox.Text;

    public string ContactNumber => NumberBox.Text;

    public string ContactNotes => NotesBox.Text;

    private void Save(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NameBox.Text) || string.IsNullOrWhiteSpace(NumberBox.Text))
        {
            MessageBox.Show(this, "Enter a name and a number.", "Contact", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        DialogResult = true;
    }
}
