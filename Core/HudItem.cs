namespace PrimeWave;

// HUD item (drawn on top of the game by the platform: SceneView on Windows)
public class HudItem { public string Id, Text = "", Col = "#FFFFFF", Kind = "text", Align = "left", Msg = "", File = ""; public float X, Y, W, H, Size = 16, Val, Max = 1; public bool Visible = true; public bool Bar => Kind == "bar"; }
