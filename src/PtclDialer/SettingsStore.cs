using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using PtclDialer.Core.Settings;

namespace PtclDialer;

internal static class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static string DirectoryPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PtclDialer");

    public static string DatabasePath => Path.Combine(DirectoryPath, "dialer.db");

    public static LineSettings Load()
    {
        var path = Path.Combine(DirectoryPath, "settings.json");
        if (!File.Exists(path))
            return new LineSettings();

        try
        {
            var stored = JsonSerializer.Deserialize<StoredSettings>(File.ReadAllText(path), JsonOptions);
            if (stored == null)
                return new LineSettings();

            return new LineSettings
            {
                GatewayHost = stored.GatewayHost ?? "",
                GatewayPort = stored.GatewayPort is > 0 and <= 65535 ? stored.GatewayPort : 5062,
                AuthUser = stored.AuthUser ?? "",
                SipPassword = SecretBox.Unprotect(stored.ProtectedPassword),
                Microphone = stored.Microphone ?? "",
                Speaker = stored.Speaker ?? "",
                SimulateLine = stored.SimulateLine,
                LocalIdentity = string.IsNullOrWhiteSpace(stored.LocalIdentity) ? "pc" : stored.LocalIdentity,
                ListenPort = stored.ListenPort is > 0 and <= 65535 ? stored.ListenPort : 5060
            };
        }
        catch (JsonException)
        {
            return new LineSettings();
        }
    }

    public static void Save(LineSettings settings)
    {
        Directory.CreateDirectory(DirectoryPath);
        var stored = new StoredSettings
        {
            GatewayHost = settings.GatewayHost.Trim(),
            GatewayPort = settings.GatewayPort,
            AuthUser = settings.AuthUser.Trim(),
            ProtectedPassword = SecretBox.Protect(settings.SipPassword),
            Microphone = settings.Microphone,
            Speaker = settings.Speaker,
            SimulateLine = settings.SimulateLine,
            LocalIdentity = settings.LocalIdentity.Trim(),
            ListenPort = settings.ListenPort
        };
        var path = Path.Combine(DirectoryPath, "settings.json");
        File.WriteAllText(path, JsonSerializer.Serialize(stored, JsonOptions));
    }

    private sealed class StoredSettings
    {
        public string? GatewayHost { get; set; }
        public int GatewayPort { get; set; } = 5062;
        public string? AuthUser { get; set; }
        public string? ProtectedPassword { get; set; }
        public string? Microphone { get; set; }
        public string? Speaker { get; set; }
        public bool SimulateLine { get; set; } = true;
        public string? LocalIdentity { get; set; } = "pc";
        public int ListenPort { get; set; } = 5060;
    }
}

internal static class SecretBox
{
    public static string Protect(string? plain)
    {
        if (string.IsNullOrEmpty(plain))
            return "";

        var protectedBytes = ProtectedData.Protect(Encoding.UTF8.GetBytes(plain), null, DataProtectionScope.CurrentUser);
        return Convert.ToBase64String(protectedBytes);
    }

    public static string Unprotect(string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored))
            return "";

        try
        {
            var bytes = ProtectedData.Unprotect(Convert.FromBase64String(stored), null, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(bytes);
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException)
        {
            return "";
        }
    }
}
