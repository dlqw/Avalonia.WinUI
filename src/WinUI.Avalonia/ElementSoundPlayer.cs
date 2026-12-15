using System.Runtime.InteropServices;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;

namespace WinUI.Avalonia;

public enum ElementSoundMode { Default, FocusOnly, Off }
public enum ElementSoundKind { Focus, Invoke, Show, Hide, MovePrevious, MoveNext, GoBack }
public enum ElementSoundPlayerState { Auto, Off, On }
public enum ElementSpatialAudioMode { Auto, Off, On }

public static class ElementSoundPlayer
{
    private static double _volume = 1;
    private static int _playing;
    public static ElementSoundPlayerState State { get; set; }
    public static ElementSpatialAudioMode SpatialAudioMode { get; set; }

    /// <summary>Optional platform sink for stereo PCM WAV data. The sink is called on the UI thread.</summary>
    public static Action<ElementSoundKind, ReadOnlyMemory<byte>>? AudioOutput { get; set; }

    public static double Volume
    {
        get => _volume;
        set => _volume = double.IsFinite(value) && value is >= 0 and <= 1
            ? value : throw new ArgumentOutOfRangeException(nameof(value));
    }

    public static void Play(ElementSoundKind sound) => Play(sound, ElementSoundMode.Default, null);

    internal static void Play(ElementSoundKind sound, ElementSoundMode mode, Control? source)
    {
        // Desktop Auto is silent. Neither platform volume nor mute settings are modified.
        if (State != ElementSoundPlayerState.On || Volume == 0 || mode == ElementSoundMode.Off ||
            (mode == ElementSoundMode.FocusOnly && sound != ElementSoundKind.Focus)) return;

        var pan = 0d;
        if (SpatialAudioMode == ElementSpatialAudioMode.On && source != null &&
            TopLevel.GetTopLevel(source) is { ClientSize.Width: > 0 } root &&
            source.TranslatePoint(new Point(source.Bounds.Width / 2, 0), root) is { } position)
            pan = Math.Clamp(2 * position.X / root.ClientSize.Width - 1, -1, 1);

        if (AudioOutput is { } output)
        {
            output(sound, Render(sound, Volume, pan));
            return;
        }
        if (!OperatingSystem.IsWindows() || Interlocked.Exchange(ref _playing, 1) != 0) return;
        var volume = Volume;
        _ = Task.Run(() =>
        {
            try
            {
                // SND_MEMORY | SND_NODEFAULT | SND_NOSTOP. The buffer stays pinned until playback ends.
                PlaySound(Render(sound, volume, pan), IntPtr.Zero, 0x16);
            }
            finally { Volatile.Write(ref _playing, 0); }
        });
    }

    [DllImport("winmm.dll", EntryPoint = "PlaySoundW", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PlaySound(byte[] wave, IntPtr module, uint flags);

    private static byte[] Render(ElementSoundKind kind, double volume, double pan)
    {
        var (start, end, milliseconds) = kind switch
        {
            ElementSoundKind.Focus => (840, 760, 40),
            ElementSoundKind.Invoke => (610, 920, 65),
            ElementSoundKind.Show => (442, 663, 116),
            ElementSoundKind.Hide => (663, 442, 106),
            ElementSoundKind.MovePrevious => (588, 494, 84),
            ElementSoundKind.MoveNext => (494, 588, 84),
            _ => (520, 350, 120)
        };
        const int sampleRate = 24000;
        var frames = sampleRate * milliseconds / 1000;
        using var memory = new MemoryStream(44 + frames * 4);
        using var writer = new BinaryWriter(memory, Encoding.ASCII, true);
        writer.Write("RIFF"u8);
        writer.Write(36 + frames * 4);
        writer.Write("WAVEfmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)2);
        writer.Write(sampleRate);
        writer.Write(sampleRate * 4);
        writer.Write((short)4);
        writer.Write((short)16);
        writer.Write("data"u8);
        writer.Write(frames * 4);
        var left = Math.Sqrt((1 - pan) / 2);
        var right = Math.Sqrt((1 + pan) / 2);
        for (int i = 0; i < frames; i++)
        {
            double t = (double)i / frames;
            var phase = Math.Tau * i / sampleRate * (start + (end - start) * t / 2);
            var envelope = Math.Min(t * 16, 1) * Math.Pow(1 - t, 3);
            var sample = volume * 5500 * envelope * (Math.Sin(phase) + .13 * Math.Sin(2 * phase));
            writer.Write((short)(sample * left));
            writer.Write((short)(sample * right));
        }
        return memory.ToArray();
    }
}
