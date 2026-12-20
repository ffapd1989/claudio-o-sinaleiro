using System;
using System.Collections.Generic;
using System.Linq;
using System.Media;
using MemoryStream = System.IO.MemoryStream;

public enum Sound { None, Knock, Chime, Ping, Alarm, Bubble }

public static class Sounds
{
    const int Rate = 22050;

    sealed class Tone
    {
        public double At;
        public double Duration;
        public double From;
        public double? To;
        public double Decay;
        public double Gain;
        public double Overtone;
    }

    static readonly Dictionary<Sound, Tone[]> Tones = new Dictionary<Sound, Tone[]>
    {
        { Sound.Chime, new[] { new Tone { At = 0, Duration = 0.45, From = 1318.5, Decay = 6, Gain = 0.5, Overtone = 0.25 }, new Tone { At = 0.13, Duration = 0.6, From = 1760, Decay = 5, Gain = 0.5, Overtone = 0.25 } } },
        { Sound.Ping, new[] { new Tone { At = 0, Duration = 0.7, From = 1568, Decay = 7, Gain = 0.7, Overtone = 0.2 } } },
        { Sound.Knock, new[] { new Tone { At = 0, Duration = 0.12, From = 190, To = 120, Decay = 28, Gain = 1 }, new Tone { At = 0.17, Duration = 0.12, From = 190, To = 120, Decay = 28, Gain = 1 } } },
        { Sound.Alarm, new[] { new Tone { At = 0, Duration = 0.1, From = 988, Decay = 0, Gain = 0.45, Overtone = 0.3 }, new Tone { At = 0.16, Duration = 0.1, From = 988, Decay = 0, Gain = 0.45, Overtone = 0.3 }, new Tone { At = 0.32, Duration = 0.1, From = 988, Decay = 0, Gain = 0.45, Overtone = 0.3 } } },
        { Sound.Bubble, new[] { new Tone { At = 0, Duration = 0.12, From = 420, To = 1250, Decay = 4, Gain = 0.6 }, new Tone { At = 0.15, Duration = 0.12, From = 520, To = 1500, Decay = 4, Gain = 0.6 } } },
    };

    static readonly Dictionary<Sound, byte[]> Built = new Dictionary<Sound, byte[]>();
    static SoundPlayer playing;

    public static byte[] Wav(Sound sound)
    {
        if (sound == Sound.None || !Tones.ContainsKey(sound)) return null;
        lock (Built)
        {
            byte[] wav;
            if (!Built.TryGetValue(sound, out wav)) Built[sound] = wav = Synthesize(Tones[sound]);
            return wav;
        }
    }

    public static void Play(Sound sound)
    {
        var wav = Wav(sound);
        if (wav == null) return;
        playing = new SoundPlayer(new MemoryStream(wav));
        playing.Play();
    }

    static byte[] Synthesize(Tone[] tones)
    {
        var length = (int)Math.Ceiling((tones.Max(tone => tone.At + tone.Duration) + 0.05) * Rate);
        var mix = new double[length];
        foreach (var tone in tones)
        {
            var count = (int)Math.Floor(tone.Duration * Rate);
            var phase = 0.0;
            var start = (int)Math.Floor(tone.At * Rate);
            var to = tone.To ?? tone.From;
            for (var index = 0; index < count; index++)
            {
                var time = (double)index / Rate;
                var frequency = tone.From + (to - tone.From) * ((double)index / count);
                phase += 2 * Math.PI * frequency / Rate;
                var attack = Math.Min(1, time / 0.005);
                var release = Math.Min(1, (tone.Duration - time) / 0.01);
                var envelope = attack * release * Math.Exp(-tone.Decay * time);
                mix[start + index] += tone.Gain * envelope * (Math.Sin(phase) + tone.Overtone * Math.Sin(2 * phase));
            }
        }
        var peak = mix.Max(sample => Math.Abs(sample));
        if (peak == 0) peak = 1;
        var wav = new byte[44 + length * 2];
        WriteText(wav, 0, "RIFF");
        WriteNumber(wav, 4, (uint)(36 + length * 2));
        WriteText(wav, 8, "WAVE");
        WriteText(wav, 12, "fmt ");
        WriteNumber(wav, 16, 16);
        WriteShort(wav, 20, 1);
        WriteShort(wav, 22, 1);
        WriteNumber(wav, 24, Rate);
        WriteNumber(wav, 28, Rate * 2);
        WriteShort(wav, 32, 2);
        WriteShort(wav, 34, 16);
        WriteText(wav, 36, "data");
        WriteNumber(wav, 40, (uint)(length * 2));
        for (var index = 0; index < length; index++)
            WriteShort(wav, 44 + index * 2, (short)Math.Floor(mix[index] / peak * 0.6 * 32767 + 0.5));
        return wav;
    }

    static void WriteText(byte[] target, int at, string text)
    {
        for (var index = 0; index < text.Length; index++) target[at + index] = (byte)text[index];
    }

    static void WriteNumber(byte[] target, int at, uint value)
    {
        BitConverter.GetBytes(value).CopyTo(target, at);
    }

    static void WriteShort(byte[] target, int at, short value)
    {
        BitConverter.GetBytes(value).CopyTo(target, at);
    }
}
