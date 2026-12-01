using System.Net;
using System.Net.Sockets;
using PtclDialer.Core.Calls;
using PtclDialer.Core.Settings;
using SIPSorcery.Media;
using SIPSorcery.SIP;
using SIPSorcery.SIP.App;
using SIPSorceryMedia.Abstractions;
using SIPSorceryMedia.Windows;

namespace PtclDialer.Sip;

public sealed class SipPhoneLine : IPhoneLine
{
    private readonly LineSettings _settings;
    private readonly object _gate = new();
    private SIPTransport? _transport;
    private SIPUserAgent? _agent;
    private WindowsAudioEndPoint? _audio;
    private VoIPMediaSession? _media;
    private SIPServerUserAgent? _incoming;
    private CallSnapshot _snapshot = CallSnapshot.Idle;
    private int _generation;
    private bool _localEnd;

    public SipPhoneLine(LineSettings settings)
    {
        _settings = settings.Copy();
    }

    public CallSnapshot Snapshot
    {
        get
        {
            lock (_gate)
                return _snapshot;
        }
    }

    public event Action<CallSnapshot>? Changed;

    public Task StartAsync(CancellationToken cancellationToken = default)
    {
        lock (_gate)
        {
            if (_agent != null)
                return Task.CompletedTask;

            if (_settings.ListenPort is < 1 or > 65535)
                throw new InvalidOperationException("The listen port must be between 1 and 65535.");

            var transport = new SIPTransport();
            try
            {
                transport.AddSIPChannel(new SIPUDPChannel(new IPEndPoint(IPAddress.Any, _settings.ListenPort)));
            }
            catch (Exception ex) when (ex is SocketException or ApplicationException or ArgumentException)
            {
                transport.Shutdown();
                throw new IOException($"Port {_settings.ListenPort} is not available for incoming calls.", ex);
            }

            var agent = new SIPUserAgent(transport, null, true);
            agent.OnIncomingCall += OnIncomingCall;
            agent.ClientCallRinging += (_, _) => MoveTo(CallPhase.Ringing);
            agent.ClientCallAnswered += (_, _) => MoveTo(CallPhase.InCall, connected: true);
            agent.ClientCallFailed += (_, error, _) => Finish(CallEndKind.Failed, string.IsNullOrWhiteSpace(error) ? "The call failed." : error);
            agent.OnCallHungup += _ => Finish(CallEndKind.Remote, null);
            agent.ServerCallCancelled += (_, _) => Finish(CallEndKind.Remote, null);

            _transport = transport;
            _agent = agent;
        }

        return Task.CompletedTask;
    }

    public async Task PlaceAsync(string dialString, string? displayName, CancellationToken cancellationToken = default)
    {
        var host = _settings.GatewayHost.Trim();
        if (host.Length == 0)
            throw new InvalidOperationException("Set the gateway address in Settings.");

        if (_settings.GatewayPort is < 1 or > 65535)
            throw new InvalidOperationException("The gateway port must be between 1 and 65535.");

        SIPUserAgent agent;
        VoIPMediaSession media;
        CallSnapshot dialing;
        int generation;
        lock (_gate)
        {
            if (_agent == null)
                throw new InvalidOperationException("The phone line is not listening.");

            if (_snapshot.IsBusy)
                throw new InvalidOperationException("The line is busy.");

            agent = _agent;
            media = OpenMedia();
            generation = _generation;
            dialing = new CallSnapshot(CallPhase.Dialing, dialString, displayName, false, false, null, null, CallEndKind.None);
            _snapshot = dialing;
        }

        Changed?.Invoke(dialing);

        var username = string.IsNullOrWhiteSpace(_settings.AuthUser) ? null : _settings.AuthUser.Trim();
        var password = string.IsNullOrEmpty(_settings.SipPassword) ? null : _settings.SipPassword;
        bool answered;
        try
        {
            answered = await agent.Call(Destination(dialString), username, password, media, 120).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Finish(CallEndKind.Failed, ex.Message);
            return;
        }

        if (!answered)
            FinishIfCurrent(generation, CallEndKind.Failed, "The gateway did not complete the call.");
    }

    public async Task AnswerAsync(CancellationToken cancellationToken = default)
    {
        SIPServerUserAgent? incoming;
        SIPUserAgent? agent;
        VoIPMediaSession media;
        string? mediaError = null;
        lock (_gate)
        {
            if (_snapshot.Phase != CallPhase.Incoming || _incoming == null || _agent == null)
                return;

            incoming = _incoming;
            agent = _agent;
            _incoming = null;
            try
            {
                media = OpenMedia();
            }
            catch (Exception ex)
            {
                mediaError = ex.Message;
                media = null!;
            }
        }

        if (mediaError != null)
        {
            incoming!.Reject(SIPResponseStatusCodesEnum.Decline, "Decline");
            Finish(CallEndKind.Failed, mediaError);
            return;
        }

        var answered = await agent.Answer(incoming, media).ConfigureAwait(false);
        if (!answered)
        {
            Finish(CallEndKind.Failed, "The incoming call could not be answered.");
            return;
        }

        MoveTo(CallPhase.InCall, connected: true);
    }

    public Task HangupAsync(CancellationToken cancellationToken = default)
    {
        SIPUserAgent? agent;
        SIPServerUserAgent? incoming;
        lock (_gate)
        {
            if (!_snapshot.IsBusy)
                return Task.CompletedTask;

            _localEnd = true;
            agent = _agent;
            incoming = _incoming;
            _incoming = null;
        }

        try
        {
            if (incoming != null)
                incoming.Reject(SIPResponseStatusCodesEnum.Decline, "Decline");
            else if (agent != null)
            {
                if (agent.IsCallActive)
                    agent.Hangup();
                else
                    agent.Cancel();
            }
        }
        catch (Exception ex)
        {
            Finish(CallEndKind.Failed, ex.Message);
            return Task.CompletedTask;
        }

        Finish(CallEndKind.Local, null);
        return Task.CompletedTask;
    }

    public async Task SendDtmfAsync(char digit, CancellationToken cancellationToken = default)
    {
        if (!TryTone(digit, out var tone))
            return;

        SIPUserAgent? agent;
        lock (_gate)
        {
            if (_snapshot.Phase != CallPhase.InCall)
                return;

            agent = _agent;
        }

        if (agent != null)
            await agent.SendDtmf(tone).ConfigureAwait(false);
    }

    public void SetMuted(bool muted)
    {
        WindowsAudioEndPoint? audio;
        CallSnapshot snapshot;
        lock (_gate)
        {
            if (_snapshot.Phase != CallPhase.InCall || _snapshot.Muted == muted)
                return;

            _snapshot = _snapshot with { Muted = muted };
            snapshot = _snapshot;
            audio = _audio;
        }

        Changed?.Invoke(snapshot);
        if (audio == null)
            return;

        _ = muted ? audio.PauseAudio() : audio.ResumeAudio();
    }

    public async ValueTask DisposeAsync()
    {
        await HangupAsync().ConfigureAwait(false);
        SIPTransport? transport;
        SIPUserAgent? agent;
        lock (_gate)
        {
            transport = _transport;
            agent = _agent;
            _transport = null;
            _agent = null;
            CloseMedia();
        }

        agent?.Dispose();
        transport?.Shutdown();
    }

    public static string SuggestedLanAddress()
    {
        try
        {
            using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            socket.Connect(IPAddress.Parse("192.0.2.1"), 9);
            if (socket.LocalEndPoint is IPEndPoint endPoint)
                return endPoint.Address.ToString();
        }
        catch (SocketException)
        {
        }

        return "this-pc";
    }

    private void OnIncomingCall(SIPUserAgent agent, SIPRequest request)
    {
        bool busy;
        lock (_gate)
            busy = _snapshot.IsBusy || _agent == null;

        if (busy)
        {
            agent.AcceptCall(request);
            return;
        }

        var incoming = agent.AcceptCall(request);
        if (incoming == null)
            return;

        incoming.CallCancelled += (_, _) => Finish(CallEndKind.Remote, null);
        var number = request.Header.From?.FromURI?.User ?? "";
        var name = request.Header.From?.FromName;
        if (string.IsNullOrWhiteSpace(name))
            name = null;

        CallSnapshot snapshot;
        lock (_gate)
        {
            if (_snapshot.IsBusy)
            {
                incoming.Reject(SIPResponseStatusCodesEnum.BusyHere, "Busy");
                return;
            }

            _incoming = incoming;
            snapshot = new CallSnapshot(
                CallPhase.Incoming,
                Uri.UnescapeDataString(number),
                name,
                false,
                true,
                null,
                null,
                CallEndKind.None);
            _snapshot = snapshot;
        }

        Changed?.Invoke(snapshot);
    }

    private VoIPMediaSession OpenMedia()
    {
        CloseMedia();
        var encoder = new AudioEncoder(
        [
            new AudioFormat(SDPWellKnownMediaFormatsEnum.PCMA),
            new AudioFormat(SDPWellKnownMediaFormatsEnum.PCMU)
        ]);
        try
        {
            _audio = new WindowsAudioEndPoint(
                encoder,
                AudioDevices.SpeakerIndex(_settings.Speaker),
                AudioDevices.MicrophoneIndex(_settings.Microphone));
        }
        catch (Exception ex)
        {
            throw new IOException("The microphone or speaker could not be opened.", ex);
        }

        _media = new VoIPMediaSession(_audio.ToMediaEndPoints())
        {
            AcceptRtpFromAny = true
        };
        return _media;
    }

    private void CloseMedia()
    {
        _media?.Close(null);
        _media = null;
        if (_audio != null)
        {
            _audio.CloseAudio();
            _audio = null;
        }
    }

    private void MoveTo(CallPhase phase, bool connected = false)
    {
        CallSnapshot snapshot;
        lock (_gate)
        {
            if (!_snapshot.IsBusy)
                return;

            if (phase == CallPhase.Ringing && _snapshot.Phase is not (CallPhase.Dialing or CallPhase.Ringing))
                return;

            if (phase == CallPhase.InCall && _snapshot.Phase == CallPhase.InCall)
                return;

            snapshot = _snapshot with
            {
                Phase = phase,
                ConnectedAt = connected ? DateTimeOffset.UtcNow : _snapshot.ConnectedAt,
                EndKind = CallEndKind.None,
                Failure = null
            };
            _snapshot = snapshot;
        }

        Changed?.Invoke(snapshot);
    }

    private void FinishIfCurrent(int generation, CallEndKind kind, string? failure)
    {
        lock (_gate)
        {
            if (generation != _generation || !_snapshot.IsBusy)
                return;
        }

        Finish(kind, failure);
    }

    private void Finish(CallEndKind kind, string? failure)
    {
        CallSnapshot terminal;
        lock (_gate)
        {
            if (!_snapshot.IsBusy)
                return;

            if (_localEnd)
                kind = CallEndKind.Local;

            _localEnd = false;
            terminal = _snapshot with
            {
                Phase = kind == CallEndKind.Failed ? CallPhase.Failed : CallPhase.Idle,
                Muted = false,
                EndKind = kind,
                Failure = failure
            };
            _snapshot = CallSnapshot.Idle;
            _incoming = null;
            _generation++;
            CloseMedia();
        }

        Changed?.Invoke(terminal);
    }

    private string Destination(string dialString)
    {
        var host = _settings.GatewayHost.Trim();
        if (IPAddress.TryParse(host, out var address) && address.AddressFamily == AddressFamily.InterNetworkV6)
            host = "[" + host + "]";

        return "sip:" + EscapeUser(dialString) + "@" + host + ":" + _settings.GatewayPort;
    }

    private static string EscapeUser(string dialString)
    {
        var escaped = Uri.EscapeDataString(dialString);
        return escaped.Replace("%2A", "*", StringComparison.Ordinal);
    }

    private static bool TryTone(char digit, out byte tone)
    {
        tone = digit switch
        {
            >= '0' and <= '9' => (byte)(digit - '0'),
            '*' => 10,
            '#' => 11,
            'A' or 'a' => 12,
            'B' or 'b' => 13,
            'C' or 'c' => 14,
            'D' or 'd' => 15,
            _ => 255
        };
        return tone != 255;
    }
}
