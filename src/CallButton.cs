using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Automation;

/// <summary>The call button of the session shown in the Claude app, pressed through UI Automation.</summary>
/// <remarks>Buttons are found by their English names: change them here if the app renames them.</remarks>
static class CallButton
{
    const string StopName = "Stop";
    static readonly string[] StartNames = { "Talk to Claude", "Use voice mode" }, EndNames = { "End call", "End voice mode" }, MicrophoneNames = { "Turn off microphone", "Turn on microphone" };
    const string App = @"shell:AppsFolder\Claude_pzs8sxrjxfjjc!Claude";
    const int TimeoutMs = 15000, RetryMs = 50, PatienceMs = 1000;
    const int SW_RESTORE = 9;

    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr window, int command);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);

    static readonly Condition CallControls = EnabledButtons(StartNames.Concat(EndNames).Concat(MicrophoneNames).Concat(new[] { StopName }));

    internal static readonly TreeWalker PageOf = new TreeWalker(new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Document));

    /// <summary>Makes the app list its buttons, which is slow the first time only.</summary>
    public static void WarmUp()
    {
        FindControls(FindWindow(), CallControls);
    }

    /// <summary>Ends the call in progress, leaving the windows as they are; else starts one.</summary>
    /// <param name="isAppShown">Whether starting a call brings the app to the front. An app without a window, or whose button stays missing, is shown either way.</param>
    /// <remarks>A call whose button is missing at first may end by other means meanwhile: none is started then.</remarks>
    /// <returns>Whether a call was started, rather than ended; null when no button showed up in time.</returns>
    public static bool? Toggle(bool isAppShown)
    {
        return Press(isAppShown, CallControls, ChooseButton, IsEnd);
    }

    /// <summary>Like <see cref="Toggle"/>, for any pair of buttons that start and end something the microphone hears.</summary>
    /// <param name="controls">Every button <paramref name="choose"/> looks at.</param>
    /// <param name="isEnd">Whether a button ends, rather than starts.</param>
    internal static bool? Press(bool isAppShown, Condition controls, Func<List<AutomationElement>, AutomationElement> choose, Func<AutomationElement, bool> isEnd)
    {
        var watch = Stopwatch.StartNew();
        var isShown = false;
        var isEnding = false;
        while (watch.ElapsedMilliseconds < TimeoutMs)
        {
            var window = FindWindow();
            try
            {
                var button = FindFreshButton(window, controls, choose, isEnd);
                var isInCall = button != null && isEnd(button);
                isEnding |= button == null && CallAudio.IsListening();
                if (isEnding && button != null && !isInCall) return false;
                var needsApp = isAppShown || window == IntPtr.Zero || (button == null && watch.ElapsedMilliseconds > PatienceMs);
                if (!isInCall && !isShown && needsApp) { ShowApp(window); isShown = true; }
                if (button != null)
                {
                    Click(button);
                    return !isInCall;
                }
            }
            catch (ElementNotAvailableException) { /* WARNING: the page redraws at any time; look again */ }
            Thread.Sleep(RetryMs);
        }
        return null;
    }

    /// <summary>Presses a plain button, or one that stays pressed, such as Dictate.</summary>
    internal static void Click(AutomationElement button)
    {
        object pattern;
        if (button.TryGetCurrentPattern(InvokePattern.Pattern, out pattern)) ((InvokePattern)pattern).Invoke();
        else ((TogglePattern)button.GetCurrentPattern(TogglePattern.Pattern)).Toggle();
    }

    internal static Condition EnabledButtons(IEnumerable<string> names)
    {
        var named = names.Select(name => (Condition)new PropertyCondition(AutomationElement.NameProperty, name)).ToArray();
        return new AndCondition(
            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button),
            new PropertyCondition(AutomationElement.IsEnabledProperty, true),
            named.Length == 1 ? named[0] : new OrCondition(named));
    }

    internal static IntPtr FindWindow()
    {
        foreach (var process in Process.GetProcessesByName("claude"))
            using (process)
            {
                try { if (process.MainWindowHandle != IntPtr.Zero && process.MainModule.FileName.Contains("WindowsApps")) return process.MainWindowHandle; }
                catch (Exception) { /* WARNING: it may end meanwhile, or not be ours to read */ }
            }
        return IntPtr.Zero;
    }

    /// <summary>The button as it is now: while the window is minimized or covered, the app goes on listing the one from before.</summary>
    /// <remarks>The new one is known by agreeing with the microphone. They may never agree, as during dictation: the wait is short.</remarks>
    static AutomationElement FindFreshButton(IntPtr window, Condition controls, Func<List<AutomationElement>, AutomationElement> choose, Func<AutomationElement, bool> isEnd)
    {
        const int settleMs = 600, refreshMs = 30;
        var anyControl = FindControls(window, controls).FirstOrDefault();
        if (anyControl == null) return null;
        var isListening = CallAudio.IsListening();
        var page = PageOf.GetParent(anyControl);
        AutomationElement button;
        var watch = Stopwatch.StartNew();
        do
        {
            Refresh(page);
            Thread.Sleep(refreshMs);
            button = choose(FindControls(window, controls));
        }
        while ((button == null || isEnd(button) != isListening) && watch.ElapsedMilliseconds < settleMs);
        return button;
    }

    /// <summary>Asks the page to scroll to itself: nothing moves, but the app lists its buttons anew.</summary>
    internal static void Refresh(AutomationElement page)
    {
        object scroll;
        if (page != null && page.TryGetCurrentPattern(ScrollItemPattern.Pattern, out scroll)) ((ScrollItemPattern)scroll).ScrollIntoView();
    }

    static bool IsEnd(AutomationElement button)
    {
        return !StartNames.Contains(button.Current.Name);
    }

    internal static List<AutomationElement> FindControls(IntPtr window, Condition controls)
    {
        try { return window == IntPtr.Zero ? new List<AutomationElement>() : AutomationElement.FromHandle(window).FindAll(TreeScope.Descendants, controls).Cast<AutomationElement>().ToList(); }
        catch (ElementNotAvailableException) { return new List<AutomationElement>(); }
    }

    /// <returns>The button that ends the call if there is one, else the one that starts it; null without either.</returns>
    static AutomationElement ChooseButton(List<AutomationElement> controls)
    {
        return controls.FirstOrDefault(control => EndNames.Contains(control.Current.Name))
            ?? FindStopOfCall(controls)
            ?? controls.FirstOrDefault(control => StartNames.Contains(control.Current.Name));
    }

    /// <summary>A chat ends its call with a plain "Stop", right after the microphone's button; any other one interrupts an answer.</summary>
    static AutomationElement FindStopOfCall(List<AutomationElement> controls)
    {
        var next = controls.SkipWhile(control => !MicrophoneNames.Contains(control.Current.Name)).Skip(1).FirstOrDefault();
        return next != null && next.Current.Name == StopName ? next : null;
    }

    static void ShowApp(IntPtr window)
    {
        if (window == IntPtr.Zero) { Process.Start("explorer.exe", App); return; }
        if (IsIconic(window)) ShowWindow(window, SW_RESTORE);
        SetForegroundWindow(window);
    }
}
