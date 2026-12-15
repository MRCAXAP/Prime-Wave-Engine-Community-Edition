using System.ComponentModel;
using System.Text.Json.Serialization;
namespace PrimeWave;

public class ConsoleCmd
{
    [DisplayName("Command")] public string Name { get; set; } = "cmd";
    [DisplayName("Message (sent to modules)")] public string Message { get; set; } = "cmd";
    /// <summary>projects saved before beta 9 call it "Signal": it is read into Message and never written again</summary>
    [Browsable(false), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string Signal { get => null; set { if (!string.IsNullOrEmpty(value)) Message = value; } }
    public override string ToString() => $"{Name} | message “{Message}”";
}
public class ConsoleCfg
{
    [Category("Console"), DisplayName("Developer Console enabled in project")] public bool Enabled { get; set; } = true;
    [Category("Console"), DisplayName("Open key")] public string OpenKey { get; set; } = "~";
    [Category("Console"), DisplayName("Console visible on start")] public bool VisibleOnStart { get; set; }
    [Category("Console"), DisplayName("Command history")] public bool History { get; set; } = true;
    [Category("Commands"), DisplayName("Console commands")] public List<ConsoleCmd> Commands { get; set; } = new() { new ConsoleCmd { Name = "Noclip", Message = "Noclip" } };
}
