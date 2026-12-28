using System.IO;
using System.Media;

namespace WallpaperDesk;

internal sealed class AlarmAudio : IDisposable
{
    private SoundPlayer? player;
    private MemoryStream? wave;

    internal bool Play(AlarmTone tone, int volume, bool loop)
    {
        Dispose();
        if (volume == 0)
            return true;
        try
        {
            wave = CreateWave(tone, volume);
            player = new SoundPlayer(wave);
            player.Load();
            if (loop)
                player.PlayLooping();
            else
                player.Play();
            return true;
        }
        catch (Exception error) when (error is InvalidOperationException or IOException or TimeoutException)
        {
            Dispose();
            return false;
        }
    }

    private static MemoryStream CreateWave(AlarmTone tone, int volume)
    {
        const int rate = 22050;
        const int samples = rate * 2;
        var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, System.Text.Encoding.ASCII, leaveOpen: true))
        {
            writer.Write("RIFF"u8);
            writer.Write(36 + samples * 2);
            writer.Write("WAVEfmt "u8);
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(rate);
            writer.Write(rate * 2);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write("data"u8);
            writer.Write(samples * 2);
            for (int index = 0; index < samples; index++)
            {
                double time = (double)index / rate;
                double pulse = time % 0.25;
                double value = tone switch
                {
                    AlarmTone.Chime when time < 0.8 => Math.Sin(2 * Math.PI * 660 * time) * Math.Exp(-6 * time),
                    AlarmTone.Beep when time < 0.7 => Math.Sin(2 * Math.PI * 880 * time) * Edge(time, 0.7),
                    AlarmTone.Pulse when time < 0.75 && pulse < 0.14 =>
                        Math.Sin(2 * Math.PI * 520 * time) * Edge(pulse, 0.14),
                    _ => 0
                };
                writer.Write((short)(value * 15000 * volume / 100.0));
            }
        }
        stream.Position = 0;
        return stream;

        static double Edge(double time, double duration) => Math.Min(1, Math.Min(time, duration - time) * 100);
    }

    public void Dispose()
    {
        player?.Stop();
        player?.Dispose();
        wave?.Dispose();
        player = null;
        wave = null;
    }
}
