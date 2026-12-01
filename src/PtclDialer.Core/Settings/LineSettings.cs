namespace PtclDialer.Core.Settings;

public sealed class LineSettings
{
    public string GatewayHost { get; set; } = "";

    public int GatewayPort { get; set; } = 5062;

    public string AuthUser { get; set; } = "";

    public string SipPassword { get; set; } = "";

    public string Microphone { get; set; } = "";

    public string Speaker { get; set; } = "";

    public bool SimulateLine { get; set; } = true;

    public string LocalIdentity { get; set; } = "pc";

    public int ListenPort { get; set; } = 5060;

    public LineSettings Copy() => new()
    {
        GatewayHost = GatewayHost,
        GatewayPort = GatewayPort,
        AuthUser = AuthUser,
        SipPassword = SipPassword,
        Microphone = Microphone,
        Speaker = Speaker,
        SimulateLine = SimulateLine,
        LocalIdentity = LocalIdentity,
        ListenPort = ListenPort
    };
}
