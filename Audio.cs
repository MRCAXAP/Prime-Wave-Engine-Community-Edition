using NAudio.Dsp;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
namespace PrimeWave;

// ═════════ Sound: mixing, volume, panning, low-pass filter (muffling), echo ═════════
public class Voice : VoiceBase, ISampleProvider, IDisposable
{
    readonly string path; IDisposable cur; ISampleProvider src;   // the public state (Loop, Done, Volume, Emitter ...) is in Core\Services.cs: VoiceBase
    float gain = -1f, cut = 18000f; readonly BiQuadFilter lpL = BiQuadFilter.LowPassFilter(44100, 18000, 0.707f), lpR = BiQuadFilter.LowPassFilter(44100, 18000, 0.707f);
    readonly float[] dl = new float[44100], dr = new float[44100]; int di;
    public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(44100, 2);
    public Voice(string path, bool loop) { this.path = path; File = Path.GetFileName(path); Loop = loop; src = Open(); }
    ISampleProvider Open()
    {
        cur?.Dispose(); var r = new AudioFileReader(path); cur = r; ISampleProvider s = r;
        if (s.WaveFormat.Channels == 1) s = new MonoToStereoSampleProvider(s); if (s.WaveFormat.SampleRate != 44100) s = new WdlResamplingSampleProvider(s, 44100); return s;
    }
    public int Read(float[] buf, int off, int count)
    {
        if (Done) return 0; if (Paused) { Array.Clear(buf, off, count); return count; }
        int n; try { n = src.Read(buf, off, count); if (n < count && Loop) { src = Open(); n += src.Read(buf, off + n, count - n); } } catch { n = 0; }
        if (n <= 0) { Done = true; Dispose(); return 0; }
        float g0 = gain < 0 ? TGain : gain, g1 = TGain; gain = g1; float tc = Math.Clamp(TCut, 200f, 18000f); cut += (tc - cut) * 0.4f;
        bool lp = cut < 17900f; if (lp) { lpL.SetLowPassFilter(44100, cut, 0.707f); lpR.SetLowPassFilter(44100, cut, 0.707f); }
        double ang = (Math.Clamp(TPan, -1, 1) + 1) * Math.PI / 4; float pl = (float)Math.Cos(ang) * 1.4142f, pr = (float)Math.Sin(ang) * 1.4142f; int frames = n / 2, dly = Math.Clamp((int)(EchoDelay * 44100), 1, dl.Length - 1);
        for (int f = 0; f < frames; f++)
        {
            int i = off + f * 2; float g = g0 + (g1 - g0) * f / frames, l = buf[i], r = buf[i + 1];
            if (lp) { l = lpL.Transform(l); r = lpR.Transform(r); }
            if (Echo) { int ri = (di - dly + dl.Length) % dl.Length; float el = dl[ri], er = dr[ri]; dl[di] = l + el * EchoFb; dr[di] = r + er * EchoFb; di = (di + 1) % dl.Length; l += el * 0.6f; r += er * 0.6f; }
            buf[i] = l * g * pl; buf[i + 1] = r * g * pr;
        }
        return n;
    }
    public void Dispose() { try { cur?.Dispose(); } catch { } cur = null; }
}
public class AudioEngine : IAudioEngine
{
    WaveOutEvent wo; MixingSampleProvider mix; readonly List<Voice> voices = new(); bool ok; public float Master { get; set; } = 1f;
    public AudioEngine()
    {
        try { mix = new MixingSampleProvider(WaveFormat.CreateIeeeFloatWaveFormat(44100, 2)) { ReadFully = true }; wo = new WaveOutEvent { DesiredLatency = 100 }; wo.Init(mix); wo.Play(); ok = true; } catch { ok = false; }
    }
    public Voice Play(string path, bool loop)
    {
        if (!ok || !File.Exists(path)) return null;
        try { var v = new Voice(path, loop); lock (voices) voices.Add(v); mix.AddMixerInput(v); return v; } catch { return null; }
    }
    public void Stop(Func<Voice, bool> pred) { lock (voices) foreach (var v in voices) if (pred(v)) v.Done = true; }
    public List<Voice> Active() { lock (voices) { voices.RemoveAll(v => v.Done); return voices.ToList(); } }
    VoiceBase IAudioEngine.Play(string path, bool loop) => Play(path, loop);
    void IAudioEngine.Stop(Func<VoiceBase, bool> pred) => Stop(v => pred(v));
    List<VoiceBase> IAudioEngine.Active() => Active().Cast<VoiceBase>().ToList();
    public void Dispose() { try { wo?.Stop(); wo?.Dispose(); } catch { } lock (voices) foreach (var v in voices) v.Dispose(); }
}
