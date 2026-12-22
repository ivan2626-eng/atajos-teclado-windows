namespace AtajosTeclado;

public sealed class ShortcutSetting
{
    public char Letter { get; set; }
    public string ApplicationPath { get; set; } = "";
}

public sealed class AppSettings
{
    public List<ShortcutSetting> Shortcuts { get; set; } = [];
}
