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
            var wav = Sounds.Wav(sound);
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
        Check.Null(Sounds.Wav(Sound.None));
    }
}
