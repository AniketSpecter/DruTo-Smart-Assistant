using System.IO;
using AniketTools.Models;
using NAudio.Wave;

namespace AniketTools.Services;

public enum UiSfxKind
{
    Click,
    Toggle,
    Chime,
    Bell
}

public class SoundAndMusicService : IDisposable
{
    private readonly SettingsService _settingsService;
    private WaveOutEvent? _musicOut;
    private AmbientSynthProvider? _synthProvider;
    private AudioFileReader? _customFileReader;
    private LoopAudioStream? _customLoopStream;
    private MusicTrackPreset _activePreset = MusicTrackPreset.Off;
    private string _activeCustomPath = "";

    public bool IsPlaying => _musicOut?.PlaybackState == PlaybackState.Playing;

    public SoundAndMusicService(SettingsService settingsService)
    {
        _settingsService = settingsService;
    }

    public void ApplySettings()
    {
        var s = _settingsService.Current;
        if (!s.EnableAmbientMusic || s.MusicTrack == MusicTrackPreset.Off)
        {
            StopMusic();
            return;
        }

        if (_musicOut != null &&
            _activePreset == s.MusicTrack &&
            (_activePreset != MusicTrackPreset.CustomFile || _activeCustomPath == s.CustomMusicPath))
        {
            UpdateVolume(s.MusicVolume);
            if (_musicOut.PlaybackState != PlaybackState.Playing)
            {
                try { _musicOut.Play(); } catch { }
            }
            return;
        }

        StartMusic(s.MusicTrack, s.CustomMusicPath, s.MusicVolume);
    }

    public void StartMusic(MusicTrackPreset preset, string customPath, double volume)
    {
        StopMusic();
        if (preset == MusicTrackPreset.Off) return;

        try
        {
            _musicOut = new WaveOutEvent { DesiredLatency = 150 };
            _activePreset = preset;
            _activeCustomPath = customPath;

            if (preset == MusicTrackPreset.CustomFile && File.Exists(customPath))
            {
                _customFileReader = new AudioFileReader(customPath) { Volume = (float)Math.Clamp(volume, 0, 1) };
                _customLoopStream = new LoopAudioStream(_customFileReader);
                _musicOut.Init(_customLoopStream);
            }
            else
            {
                var effectivePreset = preset == MusicTrackPreset.CustomFile ? MusicTrackPreset.AnimeLoFi : preset;
                _synthProvider = new AmbientSynthProvider(effectivePreset) { Volume = (float)Math.Clamp(volume, 0, 1) };
                _musicOut.Init(_synthProvider);
            }

            _musicOut.Play();
        }
        catch
        {
            StopMusic();
        }
    }

    public void UpdateVolume(double volume)
    {
        float v = (float)Math.Clamp(volume, 0, 1);
        if (_synthProvider != null) _synthProvider.Volume = v;
        if (_customFileReader != null) _customFileReader.Volume = v;
    }

    public void StopMusic()
    {
        try { _musicOut?.Stop(); } catch { }
        _musicOut?.Dispose();
        _musicOut = null;
        _customLoopStream?.Dispose();
        _customLoopStream = null;
        _customFileReader?.Dispose();
        _customFileReader = null;
        _synthProvider = null;
        _activePreset = MusicTrackPreset.Off;
    }

    public void PlaySfx(UiSfxKind kind)
    {
        var s = _settingsService.Current;
        if (!s.EnableUiSounds || s.UiSoundVolume <= 0.01) return;

        float vol = (float)Math.Clamp(s.UiSoundVolume * 0.35, 0.02, 0.45);
        _ = Task.Run(() =>
        {
            try
            {
                var provider = new OneShotSfxProvider(kind, vol);
                using var wo = new WaveOutEvent { DesiredLatency = 60 };
                wo.Init(provider);
                wo.Play();
                while (wo.PlaybackState == PlaybackState.Playing)
                    Thread.Sleep(25);
            }
            catch { }
        });
    }

    public void Dispose() => StopMusic();

    // Seamless looping wrapper for custom MP3/WAV files
    private sealed class LoopAudioStream : WaveStream
    {
        private readonly WaveStream _source;
        public LoopAudioStream(WaveStream source) => _source = source;
        public override WaveFormat WaveFormat => _source.WaveFormat;
        public override long Length => _source.Length;
        public override long Position { get => _source.Position; set => _source.Position = value; }

        public override int Read(byte[] buffer, int offset, int count)
        {
            int totalRead = 0;
            while (totalRead < count)
            {
                int read = _source.Read(buffer, offset + totalRead, count - totalRead);
                if (read == 0)
                {
                    if (_source.Position == 0) break;
                    _source.Position = 0;
                }
                totalRead += read;
            }
            return totalRead;
        }
    }

    // Real-time procedural stereo music engine (Anime Lo-Fi, Cyberpunk Synthwave, Racing Turbo, Focus Rain)
    private sealed class AmbientSynthProvider : ISampleProvider
    {
        private readonly MusicTrackPreset _preset;
        private readonly Random _rng = new(42);
        private long _sampleIndex;
        private float _pinkB0, _pinkB1, _pinkB2;
        public float Volume { get; set; } = 0.35f;
        public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(44100, 2);

        // Frequencies (Hz)
        private static readonly double[][] AnimeChords =
        {
            new[] { 261.63, 329.63, 392.00, 493.88 }, // Cmaj7
            new[] { 220.00, 261.63, 329.63, 392.00 }, // Am7
            new[] { 174.61, 220.00, 261.63, 329.63 }, // Fmaj7
            new[] { 196.00, 246.94, 293.66, 392.00 }  // G6
        };
        private static readonly double[] AnimeMelody = { 523.25, 587.33, 659.25, 783.99, 659.25, 587.33, 523.25, 440.00 };

        private static readonly double[] CyberBass = { 55.00, 55.00, 65.41, 73.42, 49.00, 49.00, 61.74, 55.00 };
        private static readonly double[] CyberArp = { 220.0, 261.63, 329.63, 440.0, 329.63, 261.63, 392.0, 329.63 };

        private static readonly double[] RacingBass = { 73.42, 73.42, 87.31, 98.00, 65.41, 65.41, 82.41, 73.42 };
        private static readonly double[] RacingArp = { 293.66, 349.23, 440.0, 587.33, 440.0, 523.25, 587.33, 659.25 };

        public AmbientSynthProvider(MusicTrackPreset preset) => _preset = preset;

        public int Read(float[] buffer, int offset, int count)
        {
            const double sr = 44100.0;
            for (int i = 0; i < count; i += 2)
            {
                double t = _sampleIndex / sr;
                _sampleIndex++;

                (double l, double r) = _preset switch
                {
                    MusicTrackPreset.CyberpunkSynth => SampleCyberpunk(t),
                    MusicTrackPreset.RacingTurbo => SampleRacing(t),
                    MusicTrackPreset.FocusRain => SampleFocusRain(t),
                    _ => SampleAnimeLoFi(t)
                };

                float vol = Volume * 0.45f;
                buffer[offset + i] = Math.Clamp((float)(l * vol), -0.95f, 0.95f);
                buffer[offset + i + 1] = Math.Clamp((float)(r * vol), -0.95f, 0.95f);
            }
            return count;
        }

        private (double L, double R) SampleAnimeLoFi(double t)
        {
            double barLen = 2.8;
            int chordIdx = (int)(t / barLen) % AnimeChords.Length;
            double barT = t % barLen;
            double env = Math.Min(1.0, barT * 6.0) * Math.Exp(-barT * 0.75);

            // Warm electric piano Rhodes chords with subtle stereo chorus
            double l = 0, r = 0;
            var chord = AnimeChords[chordIdx];
            for (int c = 0; c < chord.Length; c++)
            {
                double f = chord[c];
                double tone = Math.Sin(2 * Math.PI * f * t) * 0.65 + Math.Sin(2 * Math.PI * f * 2 * t) * 0.15;
                double pan = (c % 2 == 0) ? 0.6 : 0.4;
                l += tone * env * pan * 0.28;
                r += tone * env * (1.0 - pan) * 0.28;
            }

            // Gentle pentatonic music-box bell melody
            double stepLen = 0.7;
            int melIdx = (int)(t / stepLen) % AnimeMelody.Length;
            double stepT = t % stepLen;
            double melEnv = Math.Exp(-stepT * 4.5);
            double melFreq = AnimeMelody[melIdx];
            double bell = Math.Sin(2 * Math.PI * melFreq * t) * melEnv * 0.18;
            l += bell * 0.55;
            r += bell * 0.45;

            // Soft lo-fi kick pulse on beat
            double beatT = t % 0.7;
            double kick = Math.Sin(2 * Math.PI * (55 + 90 * Math.Exp(-beatT * 28)) * beatT) * Math.Exp(-beatT * 14) * 0.22;
            double noise = (_rng.NextDouble() * 2 - 1) * 0.008;
            return (l + kick + noise, r + kick + noise);
        }

        private (double L, double R) SampleCyberpunk(double t)
        {
            double step = 0.22; // ~136 BPM 8th notes
            int idx = (int)(t / step) % CyberBass.Length;
            double stepT = t % step;

            // Pulsing analog sawtooth bass
            double bf = CyberBass[idx];
            double saw = 2.0 * ((t * bf) % 1.0) - 1.0;
            double bassEnv = Math.Exp(-stepT * 5.0);
            double bass = (saw * 0.35 + Math.Sin(2 * Math.PI * bf * t) * 0.55) * bassEnv * 0.45;

            // Shimmering stereo cyber arp
            double arpF = CyberArp[(int)(t / (step * 0.5)) % CyberArp.Length];
            double arpEnv = Math.Exp(-(t % (step * 0.5)) * 12.0);
            double arpL = Math.Sin(2 * Math.PI * arpF * t) * arpEnv * 0.22;
            double arpR = Math.Sin(2 * Math.PI * (arpF * 1.004) * t) * arpEnv * 0.22;

            // Slow dark pad
            double pad = (Math.Sin(2 * Math.PI * 110 * t) + Math.Sin(2 * Math.PI * 164.81 * t)) * 0.11;
            return (bass + arpL + pad, bass + arpR + pad);
        }

        private (double L, double R) SampleRacing(double t)
        {
            double step = 0.16; // Fast energetic 16th-note pulse
            int idx = (int)(t / step) % RacingBass.Length;
            double stepT = t % step;

            double bf = RacingBass[idx];
            double sub = Math.Sin(2 * Math.PI * bf * t) * 0.55 + (2.0 * ((t * bf) % 1.0) - 1.0) * 0.28;
            double bass = sub * Math.Exp(-stepT * 7.5) * 0.48;

            double arpF = RacingArp[(int)(t / step) % RacingArp.Length];
            double lead = Math.Sin(2 * Math.PI * arpF * t) * Math.Exp(-stepT * 9.0) * 0.22;

            double beatT = t % 0.32;
            double kick = Math.Sin(2 * Math.PI * (65 + 110 * Math.Exp(-beatT * 35)) * beatT) * Math.Exp(-beatT * 18) * 0.28;
            return (bass + lead * 0.65 + kick, bass + lead * 0.35 + kick);
        }

        private (double L, double R) SampleFocusRain(double t)
        {
            // Smooth pink-filtered rain noise
            float white = (float)(_rng.NextDouble() * 2.0 - 1.0);
            _pinkB0 = 0.997f * _pinkB0 + white * 0.029f;
            _pinkB1 = 0.985f * _pinkB1 + white * 0.032f;
            _pinkB2 = 0.950f * _pinkB2 + white * 0.048f;
            double rain = (_pinkB0 + _pinkB1 + _pinkB2) * 0.85;

            // Occasional gentle ambient chime
            double chimeT = t % 4.5;
            double chimeFreq = ((int)(t / 4.5) % 3) switch { 0 => 528.0, 1 => 660.0, _ => 792.0 };
            double chime = Math.Sin(2 * Math.PI * chimeFreq * t) * Math.Exp(-chimeT * 1.8) * 0.09;
            return (rain + chime * 0.6, rain * 0.92 + chime * 0.4);
        }
    }

    // Crisp short UI SFX synthesizer
    private sealed class OneShotSfxProvider : ISampleProvider
    {
        private readonly UiSfxKind _kind;
        private readonly float _vol;
        private readonly int _totalSamples;
        private int _pos;

        public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(44100, 1);

        public OneShotSfxProvider(UiSfxKind kind, float volume)
        {
            _kind = kind;
            _vol = volume;
            _totalSamples = kind switch
            {
                UiSfxKind.Click => 2200,
                UiSfxKind.Toggle => 4400,
                UiSfxKind.Chime => 14000,
                UiSfxKind.Bell => 28000,
                _ => 2200
            };
        }

        public int Read(float[] buffer, int offset, int count)
        {
            int n = Math.Min(count, _totalSamples - _pos);
            for (int i = 0; i < n; i++)
            {
                double t = (_pos + i) / 44100.0;
                double s = _kind switch
                {
                    UiSfxKind.Click => Math.Sin(2 * Math.PI * 980 * t) * Math.Exp(-t * 95),
                    UiSfxKind.Toggle => (Math.Sin(2 * Math.PI * 660 * t) + Math.Sin(2 * Math.PI * 990 * t) * 0.6) * Math.Exp(-t * 36),
                    UiSfxKind.Chime => (Math.Sin(2 * Math.PI * 587.33 * t) * Math.Exp(-t * 11) + (t > 0.08 ? Math.Sin(2 * Math.PI * 880 * (t - 0.08)) * Math.Exp(-(t - 0.08) * 10) : 0)) * 0.6,
                    UiSfxKind.Bell => (Math.Sin(2 * Math.PI * 784 * t) + 0.5 * Math.Sin(2 * Math.PI * 1175 * t)) * Math.Exp(-t * 5.2),
                    _ => 0
                };
                buffer[offset + i] = (float)(s * _vol);
            }
            _pos += n;
            return n;
        }
    }
}
