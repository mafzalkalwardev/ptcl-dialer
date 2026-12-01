using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using PtclDialer.Core.Calls;
using PtclDialer.Core.Data;
using PtclDialer.Core.Dialing;
using PtclDialer.Core.Settings;
using PtclDialer.Sip;

namespace PtclDialer;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    private DialerDatabase? _database;
    private CallController? _controller;
    private IPhoneLine? _line;
    private LineSettings _settings = new();
    private bool _closing;

    public MainWindow()
    {
        InitializeComponent();
        _timer.Tick += (_, _) => RenderDuration();
        _timer.Start();
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            _database = new DialerDatabase(SettingsStore.DatabasePath);
            _controller = new CallController(_database);
            _controller.Changed += OnControllerChanged;
            _settings = SettingsStore.Load();
            await SwitchLineAsync();
            RefreshContacts();
            RefreshRecent();
            Render();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "PTCL Dialer", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async void Window_Closed(object sender, EventArgs e)
    {
        _closing = true;
        _timer.Stop();
        if (_controller != null)
            _controller.Changed -= OnControllerChanged;

        if (_line != null)
            await _line.DisposeAsync();

        _controller?.Dispose();
        _database?.Dispose();
    }

    private void OnControllerChanged()
    {
        if (_closing)
            return;

        Dispatcher.Invoke(() =>
        {
            RefreshRecent();
            Render();
        });
    }

    private async void CallOrHangup(object sender, RoutedEventArgs e)
    {
        if (_controller?.Snapshot.Phase == CallPhase.Incoming)
        {
            await _controller.AnswerAsync();
            return;
        }

        if (_controller?.Snapshot.IsBusy == true)
        {
            await HangupCore();
            return;
        }

        await PlaceCore(NumberBox.Text, null, null);
    }

    private async void CallSelected(object sender, MouseButtonEventArgs e)
    {
        if (ContactList.SelectedItem is not Contact contact)
            return;

        NumberBox.Text = contact.Number;
        await PlaceCore(contact.Number, contact.Name, contact.Id);
    }

    private async void RecentCalled(object sender, MouseButtonEventArgs e)
    {
        if (RecentList.SelectedItem is not RecentRow row)
            return;

        NumberBox.Text = row.Number;
        await PlaceCore(row.Number, row.Name, row.ContactId);
    }

    private async Task PlaceCore(string raw, string? name, long? contactId)
    {
        if (_controller == null)
            return;

        if (_controller.Snapshot.IsBusy)
            return;

        var plan = PkNumber.Normalize(raw);
        if (plan.Ok && name == null)
        {
            var match = _database?.FindContactByNumber(plan.Stored);
            if (match != null)
            {
                name = match.Name;
                contactId = match.Id;
            }
        }

        var prepared = await _controller.PlaceAsync(raw, internationalConfirmed: false, name, contactId);
        if (prepared.NeedsConfirm)
        {
            var answer = MessageBox.Show(
                this,
                "This call uses international dialing and can bill outside your local minutes.",
                "Confirm international call",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (answer != MessageBoxResult.Yes)
                return;

            prepared = await _controller.PlaceAsync(raw, internationalConfirmed: true, name, contactId);
        }

        if (prepared.Error != null)
            MessageBox.Show(this, prepared.Error, "PTCL Dialer", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private async void AnswerCall(object sender, RoutedEventArgs e) => await (_controller?.AnswerAsync() ?? Task.CompletedTask);

    private async void Hangup(object sender, RoutedEventArgs e) => await HangupCore();

    private async Task HangupCore()
    {
        if (_controller != null)
            await _controller.HangupAsync();
    }

    private async void ToggleMute(object sender, RoutedEventArgs e)
    {
        if (_controller == null || _controller.Snapshot.Phase != CallPhase.InCall)
            return;

        _controller.SetMuted(!_controller.Snapshot.Muted);
        await Task.CompletedTask;
    }

    private async void DialKey(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.Tag is not string key || key.Length != 1)
            return;

        if (_controller?.Snapshot.Phase == CallPhase.InCall)
        {
            await _controller.SendDtmfAsync(key[0]);
            return;
        }

        if (_controller?.Snapshot.IsBusy == true)
            return;

        NumberBox.Text += key;
        NumberBox.CaretIndex = NumberBox.Text.Length;
    }

    private void Backspace(object sender, RoutedEventArgs e)
    {
        if (_controller?.Snapshot.IsBusy == true || NumberBox.Text.Length == 0)
            return;

        NumberBox.Text = NumberBox.Text[..^1];
        NumberBox.CaretIndex = NumberBox.Text.Length;
    }

    private void SearchChanged(object sender, TextChangedEventArgs e) => RefreshContacts();

    private void AddContact(object sender, RoutedEventArgs e)
    {
        if (_database == null)
            return;

        var dialog = new ContactWindow(NumberBox.Text) { Owner = this };
        if (dialog.ShowDialog() != true)
            return;

        try
        {
            _database.AddContact(dialog.ContactName, dialog.ContactNumber, dialog.ContactNotes);
            RefreshContacts();
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(this, ex.Message, "PTCL Dialer", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void EditContact(object sender, RoutedEventArgs e)
    {
        if (_database == null || ContactList.SelectedItem is not Contact contact)
            return;

        var dialog = new ContactWindow(contact.Name, contact.Number, contact.Notes) { Owner = this };
        if (dialog.ShowDialog() != true)
            return;

        try
        {
            _database.UpdateContact(contact.Id, dialog.ContactName, dialog.ContactNumber, dialog.ContactNotes);
            RefreshContacts();
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(this, ex.Message, "PTCL Dialer", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void DeleteContact(object sender, RoutedEventArgs e)
    {
        if (_database == null || ContactList.SelectedItem is not Contact contact)
            return;

        var answer = MessageBox.Show(this, $"Remove {contact.Name}?", "Delete contact", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes)
            return;

        _database.DeleteContact(contact.Id);
        RefreshContacts();
    }

    private async void OpenSettings(object sender, RoutedEventArgs e)
    {
        if (_controller?.Snapshot.IsBusy == true)
        {
            MessageBox.Show(this, "Hang up before changing the line.", "PTCL Dialer", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var dialog = new SettingsWindow(_settings) { Owner = this };
        if (dialog.ShowDialog() != true)
            return;

        _settings = dialog.Settings;
        SettingsStore.Save(_settings);
        try
        {
            await SwitchLineAsync();
            Render();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "PTCL Dialer", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void TestIncoming(object sender, RoutedEventArgs e)
    {
        if (_line is not SimulatePhoneLine simulate || _controller?.Snapshot.IsBusy == true)
            return;

        var number = string.IsNullOrWhiteSpace(NumberBox.Text) ? "03001234567" : NumberBox.Text.Trim();
        simulate.RaiseIncoming(number);
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && Keyboard.FocusedElement is not Button)
        {
            CallOrHangup(this, new RoutedEventArgs());
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Escape && _controller?.Snapshot.IsBusy == true)
        {
            _ = HangupCore();
            e.Handled = true;
        }
    }

    private async Task SwitchLineAsync()
    {
        if (_controller == null)
            return;

        IPhoneLine next = _settings.SimulateLine
            ? new SimulatePhoneLine()
            : new SipPhoneLine(_settings);

        try
        {
            await next.StartAsync();
        }
        catch
        {
            await next.DisposeAsync();
            throw;
        }

        var previous = _line;
        _line = next;
        _controller.Attach(next);
        if (previous != null)
            await previous.DisposeAsync();
    }

    private void RefreshContacts()
    {
        if (_database == null || ContactList == null)
            return;

        ContactList.ItemsSource = _database.SearchContacts(SearchBox.Text);
    }

    private void RefreshRecent()
    {
        if (_database == null || RecentList == null)
            return;

        RecentList.ItemsSource = _database.RecentCalls().Select(call => new RecentRow(
            call.DisplayName ?? call.Number,
            $"{Direction(call.Direction)} · {call.Result} · {call.StartedUtc.ToLocalTime():t}",
            call.Number,
            call.DisplayName,
            call.ContactId)).ToList();
    }

    private void Render()
    {
        if (_controller == null)
            return;

        var snapshot = _controller.Snapshot;
        var simulate = _settings.SimulateLine;
        SimulateBanner.Visibility = simulate ? Visibility.Visible : Visibility.Collapsed;
        TestIncomingButton.Visibility = simulate ? Visibility.Visible : Visibility.Collapsed;
        IncomingBanner.Visibility = snapshot.Phase == CallPhase.Incoming ? Visibility.Visible : Visibility.Collapsed;
        IncomingText.Text = snapshot.Phase == CallPhase.Incoming
            ? "Incoming  " + (CallerName(snapshot) ?? snapshot.Number)
            : "";

        var onCall = snapshot.Phase is CallPhase.Dialing or CallPhase.Ringing or CallPhase.InCall;
        CallButton.Content = snapshot.Phase switch
        {
            CallPhase.Incoming => "Answer",
            CallPhase.Dialing or CallPhase.Ringing or CallPhase.InCall => "Hang up",
            _ => "Call"
        };
        CallButton.Background = onCall
            ? (Brush)FindResource("Danger")
            : (Brush)FindResource("Brass");
        CallButton.Foreground = onCall ? Brushes.White : new SolidColorBrush(Color.FromRgb(0x1A, 0x12, 0x08));
        MuteButton.IsEnabled = snapshot.Phase == CallPhase.InCall;
        MuteButton.Content = snapshot.Muted ? "Unmute" : "Mute";
        NumberBox.IsReadOnly = snapshot.IsBusy;

        StatusText.Text = snapshot.Phase switch
        {
            CallPhase.Dialing => "Dialing " + snapshot.Number,
            CallPhase.Ringing => "Ringing " + snapshot.Number,
            CallPhase.InCall => (snapshot.Muted ? "Muted · " : "On the line · ") + (CallerName(snapshot) ?? snapshot.Number),
            CallPhase.Incoming => "Incoming",
            _ when !string.IsNullOrWhiteSpace(_controller.LastError) => _controller.LastError!,
            _ => simulate ? "Ready · simulate line" : "Ready"
        };
        RenderDuration();
    }

    private void RenderDuration()
    {
        if (DurationText == null || _controller == null)
            return;

        var connectedAt = _controller.Snapshot.ConnectedAt;
        if (_controller.Snapshot.Phase == CallPhase.InCall && connectedAt != null)
        {
            var elapsed = DateTimeOffset.UtcNow - connectedAt.Value;
            if (elapsed < TimeSpan.Zero)
                elapsed = TimeSpan.Zero;

            DurationText.Text = elapsed.TotalHours >= 1
                ? elapsed.ToString(@"h\:mm\:ss")
                : elapsed.ToString(@"m\:ss");
        }
        else
        {
            DurationText.Text = "";
        }
    }

    private string? CallerName(CallSnapshot snapshot)
    {
        if (!string.IsNullOrWhiteSpace(snapshot.DisplayName))
            return snapshot.DisplayName;

        if (_database == null || string.IsNullOrWhiteSpace(snapshot.Number))
            return null;

        var plan = PkNumber.Normalize(snapshot.Number);
        return _database.FindContactByNumber(plan.Ok ? plan.Stored : snapshot.Number)?.Name;
    }

    private static string Direction(string direction) => direction == "in" ? "Incoming" : "Outgoing";

    private sealed record RecentRow(string Title, string Detail, string Number, string? Name, long? ContactId)
    {
        public override string ToString() => Title + "    " + Detail;
    }
}
