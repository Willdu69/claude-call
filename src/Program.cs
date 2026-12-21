using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Forms = System.Windows.Forms;

/// <summary>Ties the key, the overlay, the settings and the icon by the clock together, until the user quits.</summary>
sealed class Program : Application
{
    const string Name = "Claude Call", InstanceId = "ClaudeCall", ShowSettingsId = "ClaudeCall.ShowSettings";

    readonly HotkeyListener listener, dictationListener;
    readonly Forms.NotifyIcon trayIcon;
    readonly Overlay overlay = new Overlay();
    SettingsWindow settings;
    int isToggling;

    Program()
    {
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        listener = new HotkeyListener(1, () => Toggle("call", () => CallButton.Toggle(!Settings.StartsInBackground)));
        dictationListener = new HotkeyListener(2, () => Toggle("dictation", Dictate));
        trayIcon = BuildTrayIcon(ShowSettings, Shutdown);
        Exit += (sender, e) => trayIcon.Dispose();
    }

    /// <summary>Runs the program, or opens the settings of the one already running.</summary>
    [STAThread]
    static void Main()
    {
        bool isFirst;
        using (new Mutex(true, InstanceId, out isFirst))
        using (var showSettings = new EventWaitHandle(false, EventResetMode.AutoReset, ShowSettingsId))
        {
            if (!isFirst) { showSettings.Set(); return; }
            var program = new Program();
            ThreadPool.RegisterWaitForSingleObject(showSettings, (state, isTimeout) => program.Dispatcher.BeginInvoke((Action)program.ShowSettings), null, Timeout.Infinite, false);
            program.Dispatcher.BeginInvoke((Action)program.Begin);
            program.Run();
        }
    }

    static Forms.NotifyIcon BuildTrayIcon(Action showSettings, Action quit)
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("Settings", null, (sender, e) => showSettings());
        menu.Items.Add("Quit", null, (sender, e) => quit());
        var icon = new Forms.NotifyIcon { Icon = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location), Text = Name, ContextMenuStrip = menu, Visible = true };
        icon.MouseClick += (sender, e) => { if (e.Button == Forms.MouseButtons.Left) showSettings(); };
        return icon;
    }

    static string Describe(string what, bool? isStarted, long tookMs)
    {
        return isStarted == null ? "no " + what + " button found" : what + (isStarted.Value ? " started, " : " ended, ") + tookMs + " ms";
    }

    static void RecordLastRun(string outcome)
    {
        File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "last-run.txt"), outcome);
    }

    void Begin()
    {
        foreach (var held in new[] { Tuple.Create(listener, Settings.Hotkey), Tuple.Create(dictationListener, Settings.DictationHotkey) })
            if (!held.Item1.TryListen(held.Item2)) Tell(held.Item2.Label + " is already used by another program. Pick another key in the settings.");
        var hotkey = Settings.Hotkey;
        if (!Settings.HasHotkey) { Settings.Hotkey = hotkey; ShowSettings(); }
        HeldKeys.Watch();
        CallAudio.Watch(levels => Dispatcher.BeginInvoke((Action)(() => overlay.Follow(levels))));
        Task.Run((Action)CallButton.WarmUp);
    }

    /// <summary>Toggles dictation, or dictates while the key is held, as chosen in the settings.</summary>
    static bool? Dictate()
    {
        return Settings.HoldsDictation
            ? DictationButton.Hold(Settings.DictationHotkey.Key, !Settings.StartsInBackground, Settings.SendsDictation)
            : DictationButton.Toggle(!Settings.StartsInBackground, Settings.SendsDictation);
    }

    /// <remarks>Away from the window's thread, which draws the overlay meanwhile. A press during another is ignored.</remarks>
    /// <param name="what">What <paramref name="press"/> starts or ends, such as "call".</param>
    void Toggle(string what, Func<bool?> press)
    {
        if (Interlocked.Exchange(ref isToggling, 1) == 1) return;
        Task.Run(() =>
        {
            try
            {
                var watch = Stopwatch.StartNew();
                var isStarted = press();
                Dispatcher.BeginInvoke((Action)(() => ShowOutcome(what, isStarted)));
                RecordLastRun(Describe(what, isStarted, watch.ElapsedMilliseconds));
            }
            catch (Exception error) { RecordLastRun("failed: " + error); }
            finally { Interlocked.Exchange(ref isToggling, 0); }
        });
    }

    void ShowOutcome(string what, bool? isStarted)
    {
        if (isStarted == null) Tell("No " + what + " button in the Claude window. Open a session first.");
        else overlay.Expect(isStarted.Value);
    }

    void ShowSettings()
    {
        if (settings == null)
        {
            settings = new SettingsWindow(listener, dictationListener);
            settings.Closed += (sender, e) => settings = null;
            settings.Show();
        }
        if (settings.WindowState == WindowState.Minimized) settings.WindowState = WindowState.Normal;
        settings.Activate();
    }

    void Tell(string message)
    {
        trayIcon.ShowBalloonTip(5000, Name, message, Forms.ToolTipIcon.Warning);
    }
}
