using NAudio.Wave;

namespace PtclDialer.Sip;

public static class AudioDevices
{
    public static IReadOnlyList<string> Microphones()
    {
        var names = new List<string>();
        for (var index = 0; index < WaveIn.DeviceCount; index++)
            names.Add(WaveIn.GetCapabilities(index).ProductName);

        return names;
    }

    public static IReadOnlyList<string> Speakers()
    {
        var names = new List<string>();
        for (var index = 0; index < WaveOut.DeviceCount; index++)
            names.Add(WaveOut.GetCapabilities(index).ProductName);

        return names;
    }

    public static int MicrophoneIndex(string? name) => Index(name, WaveIn.DeviceCount, index => WaveIn.GetCapabilities(index).ProductName);

    public static int SpeakerIndex(string? name) => Index(name, WaveOut.DeviceCount, index => WaveOut.GetCapabilities(index).ProductName);

    private static int Index(string? name, int count, Func<int, string> productName)
    {
        if (string.IsNullOrWhiteSpace(name))
            return -1;

        for (var index = 0; index < count; index++)
        {
            if (string.Equals(productName(index), name, StringComparison.Ordinal))
                return index;
        }

        return -1;
    }
}
