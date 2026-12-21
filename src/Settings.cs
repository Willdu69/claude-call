using System.Reflection;
using Microsoft.Win32;

/// <summary>What the user chose, kept in the registry under their own account.</summary>
static class Settings
{
    const string Home = @"HKEY_CURRENT_USER\Software\ClaudeCall", KeyValue = "Hotkey", DictationKeyValue = "DictationHotkey", BackgroundValue = "StartsInBackground", SendsValue = "SendsDictation", HoldsValue = "HoldsDictation";
    const string StartupPath = @"Software\Microsoft\Windows\CurrentVersion\Run", StartupValue = "ClaudeCall";

    /// <summary>Whether a key was ever saved.</summary>
    public static bool HasHotkey { get { return Hotkey.FromText(ReadText(KeyValue)) != null; } }

    public static Hotkey Hotkey
    {
        get { return Hotkey.FromText(ReadText(KeyValue)) ?? Hotkey.Default; }
        set { Registry.SetValue(Home, KeyValue, value.ToText()); }
    }

    public static Hotkey DictationHotkey
    {
        get { return Hotkey.FromText(ReadText(DictationKeyValue)) ?? Hotkey.DictationDefault; }
        set { Registry.SetValue(Home, DictationKeyValue, value.ToText()); }
    }

    /// <summary>Whether finishing a dictation sends the message. On until unticked.</summary>
    public static bool SendsDictation
    {
        get { return (Registry.GetValue(Home, SendsValue, 1) as int? ?? 1) != 0; }
        set { Registry.SetValue(Home, SendsValue, value ? 1 : 0); }
    }

    /// <summary>Whether starting a call leaves the Claude window as it is, even minimized.</summary>
    public static bool StartsInBackground
    {
        get { return (Registry.GetValue(Home, BackgroundValue, 0) as int? ?? 0) != 0; }
        set { Registry.SetValue(Home, BackgroundValue, value ? 1 : 0); }
    }

    /// <summary>Whether dictation lasts while the key is held, rather than until it is pressed again.</summary>
    public static bool HoldsDictation
    {
        get { return (Registry.GetValue(Home, HoldsValue, 0) as int? ?? 0) != 0; }
        set { Registry.SetValue(Home, HoldsValue, value ? 1 : 0); }
    }

    /// <summary>Whether Windows starts the program when the user signs in.</summary>
    public static bool LaunchesAtStartup
    {
        get { using (var startup = Registry.CurrentUser.OpenSubKey(StartupPath)) return startup != null && (startup.GetValue(StartupValue) as string) == StartupCommand; }
        set
        {
            using (var startup = Registry.CurrentUser.CreateSubKey(StartupPath))
            {
                if (value) startup.SetValue(StartupValue, StartupCommand);
                else startup.DeleteValue(StartupValue, false);
            }
        }
    }

    static string StartupCommand { get { return "\"" + Assembly.GetExecutingAssembly().Location + "\""; } }

    static string ReadText(string value)
    {
        return Registry.GetValue(Home, value, null) as string;
    }
}
