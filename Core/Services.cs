using System.Text.Json;
namespace PrimeWave;

// ═════════ what the platform has to provide to the core ═════════

/// <summary>translation of messages: the Windows editor sets Txt.Translate = Loc.T (the language of the interface); the default keeps the English text</summary>
public static class Txt
{
    public static Func<string, string> Translate = s => s;
    public static string T(string s) => Translate(s ?? "");
    public static string F(string format, params object[] args) => string.Format(T(format), args);
}

/// <summary>JSON settings of project files (fields are saved, readable indentation)</summary>
public static class CoreJson { public static readonly JsonSerializerOptions Opt = new() { IncludeFields = true, WriteIndented = true }; }

/// <summary>state of one playing sound (what the game changes: volume, 3D position effects, echo)</summary>
public class VoiceBase
{
    public bool Loop, Done, Paused, Echo, Spatial, IsPoint; public string File, Id;
    public float TGain = 1f, TPan, TCut = 18000f, EchoDelay = 0.22f, EchoFb = 0.35f, Volume = 1f, Radius = 900f; public SObj Emitter;
}

/// <summary>the sound engine of the platform (NAudio on Windows)</summary>
public interface IAudioEngine : IDisposable
{
    float Master { get; set; }
    /// <returns>null when the file is missing or cannot be played</returns>
    VoiceBase Play(string path, bool loop);
    void Stop(Func<VoiceBase, bool> pred);
    List<VoiceBase> Active();
}

/// <summary>plays nothing (tests, servers, a platform without sound yet)</summary>
public class NullAudioEngine : IAudioEngine
{
    public float Master { get; set; } = 1f;
    public VoiceBase Play(string path, bool loop) => null;
    public void Stop(Func<VoiceBase, bool> pred) { }
    public List<VoiceBase> Active() => new();
    public void Dispose() { }
}

public static class AssetPaths
{
    /// <summary>a file name is looked up in the project's Assets folder (never next to the engine exe); older projects: the project folder, then Textures</summary>
    public static string Resolve(string projectDir, string name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new Exception(Txt.T("Icon file name is empty"));
        if (Path.IsPathRooted(name) || name.Contains("..")) throw new Exception(Txt.T("Use a file name from the project's Assets folder: ") + name);
        foreach (var d in new[] { Path.Combine(projectDir ?? "", "Assets"), projectDir ?? "", Path.Combine(projectDir ?? "", "Textures") })
        { var f = Path.Combine(d, name); if (File.Exists(f)) return f; }
        throw new FileNotFoundException(Txt.T("File not found in the project's Assets folder: ") + name);
    }
}
