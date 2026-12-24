using System;
using System.Text;

static class SoundsTests
{
    [Case("every built-in sound is a short valid WAV")]
    static void ValidWav()
    {
        foreach (Sound sound in Enum.GetValues(typeof(Sound)))
        {
            if (sound == Sound.None) continue;
            var wav = Sounds.Wav(sound, 60);
            Check.Equal("RIFF", Encoding.ASCII.GetString(wav, 0, 4));
            Check.Equal("WAVE", Encoding.ASCII.GetString(wav, 8, 4));
            Check.Equal(wav.Length - 8, (int)BitConverter.ToUInt32(wav, 4));
            var seconds = BitConverter.ToUInt32(wav, 40) / (BitConverter.ToUInt32(wav, 24) * 2.0);
            Check.True(seconds > 0.1 && seconds < 1.5, sound + " " + seconds + " s");
        }
    }

    [Case("no sound has no WAV")]
    static void NoneIsNull()
    {
        Check.Null(Sounds.Wav(Sound.None, 60));
    }

    [Case("the volume follows the ear, not the wave: 10% is 40 dB below the loudest, and 0% is silent")]
    static void VolumeScales()
    {
        foreach (var sound in new[] { Sound.Knock, Sound.Chime, Sound.Ping, Sound.Alarm, Sound.Bubble })
        {
            Check.Equal(0, Loudest(Sounds.Wav(sound, 0)));
            Check.Equal(328, Loudest(Sounds.Wav(sound, 10)));
            Check.Equal(8192, Loudest(Sounds.Wav(sound, 50)));
            Check.Equal(32767, Loudest(Sounds.Wav(sound, 100)));
        }
    }

    static int Loudest(byte[] wav)
    {
        var loudest = 0;
        for (var at = 44; at < wav.Length; at += 2) loudest = Math.Max(loudest, Math.Abs((int)BitConverter.ToInt16(wav, at)));
        return loudest;
    }
}
