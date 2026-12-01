using System.Windows;
using System.Windows.Controls;
using PtclDialer.Core.Settings;
using PtclDialer.Sip;

namespace PtclDialer;

public partial class SettingsWindow : Window
{
    public SettingsWindow(LineSettings current)
    {
        InitializeComponent();
        SimulateBox.IsChecked = current.SimulateLine;
        HostBox.Text = current.GatewayHost;
        PortBox.Text = current.GatewayPort.ToString();
        UserBox.Text = current.AuthUser;
        PasswordBox.Password = current.SipPassword;
        IdentityBox.Text = current.LocalIdentity;
        ListenBox.Text = current.ListenPort.ToString();
        FillDevices(MicBox, AudioDevices.Microphones(), current.Microphone);
        FillDevices(SpeakerBox, AudioDevices.Speakers(), current.Speaker);
        UpdateHint();
    }

    public LineSettings Settings { get; private set; } = new();

    private void Save(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(PortBox.Text.Trim(), out var gatewayPort) || gatewayPort is < 1 or > 65535)
        {
            MessageBox.Show(this, "Gateway port must be between 1 and 65535.", "Line settings", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (!int.TryParse(ListenBox.Text.Trim(), out var listenPort) || listenPort is < 1 or > 65535)
        {
            MessageBox.Show(this, "Listen port must be between 1 and 65535.", "Line settings", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var identity = IdentityBox.Text.Trim();
        if (identity.Length == 0 || identity.Any(c => !char.IsLetterOrDigit(c)))
        {
            MessageBox.Show(this, "The PC identity should be letters and digits, such as pc.", "Line settings", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var simulate = SimulateBox.IsChecked == true;
        var host = HostBox.Text.Trim();
        if (!simulate && host.Length == 0)
        {
            MessageBox.Show(this, "Enter the gateway address, or leave simulate line on.", "Line settings", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        Settings = new LineSettings
        {
            SimulateLine = simulate,
            GatewayHost = host,
            GatewayPort = gatewayPort,
            AuthUser = UserBox.Text.Trim(),
            SipPassword = PasswordBox.Password,
            LocalIdentity = identity,
            ListenPort = listenPort,
            Microphone = SelectedDevice(MicBox),
            Speaker = SelectedDevice(SpeakerBox)
        };
        DialogResult = true;
    }

    private void IdentityChanged(object sender, RoutedEventArgs e) => UpdateHint();

    private void UpdateHint()
    {
        if (ForwardHint == null)
            return;

        var identity = string.IsNullOrWhiteSpace(IdentityBox.Text) ? "pc" : IdentityBox.Text.Trim();
        var port = ListenBox.Text.Trim();
        ForwardHint.Text = $"On the HT813, forward incoming landline calls to sip:{identity}@{SipPhoneLine.SuggestedLanAddress()}:{port}";
    }

    private static void FillDevices(ComboBox box, IReadOnlyList<string> names, string selected)
    {
        box.Items.Add("Default");
        foreach (var name in names.Distinct(StringComparer.Ordinal))
            box.Items.Add(name);

        box.SelectedItem = string.IsNullOrWhiteSpace(selected) || !box.Items.Contains(selected) ? "Default" : selected;
    }

    private static string SelectedDevice(ComboBox box) =>
        box.SelectedItem is string name && name != "Default" ? name : "";
}
