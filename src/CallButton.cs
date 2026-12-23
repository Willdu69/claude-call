using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Automation;

/// <summary>The call button of the session shown in the Claude app, pressed through UI Automation.</summary>
/// <remarks>Buttons are found by their <see cref="ButtonNames"/>, or by their place next to one with a known name.</remarks>
static class CallButton
{
    const string App = @"shell:AppsFolder\Claude_pzs8sxrjxfjjc!Claude";
    const int TimeoutMs = 15000, RetryMs = 50, PatienceMs = 1000;
    const int SW_RESTORE = 9;

    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr window, int command);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);

    static readonly Condition AnyEnabledButton = new AndCondition(
        new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button),
        new PropertyCondition(AutomationElement.IsEnabledProperty, true));
    static readonly Condition CallControls = EnabledButtons(ButtonNames.StartCall, ButtonNames.EndCall, ButtonNames.MuteMicrophone, ButtonNames.UnmuteMicrophone, ButtonNames.Stop, ButtonNames.Dictate);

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

    internal static Condition EnabledButtons(params string[][] roles)
    {
        var named = roles.SelectMany(names => names).Select(name => (Condition)new PropertyCondition(AutomationElement.NameProperty, name)).ToArray();
        return new AndCondition(AnyEnabledButton, new OrCondition(named));
    }

    internal static bool IsNamed(AutomationElement element, params string[][] roles)
    {
        var name = element.Current.Name;
        return roles.Any(names => names.Contains(name));
    }

    /// <summary>Whether a button is among those a call shows, which the app groups as "Voice mode".</summary>
    internal static bool IsInCall(AutomationElement button)
    {
        return FindCallGroup(button) != null;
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
        return IsNamed(button, ButtonNames.EndCall, ButtonNames.Stop) || IsInCall(button);
    }

    internal static List<AutomationElement> FindControls(IntPtr window, Condition controls)
    {
        try { return window == IntPtr.Zero ? new List<AutomationElement>() : AutomationElement.FromHandle(window).FindAll(TreeScope.Descendants, controls).Cast<AutomationElement>().ToList(); }
        catch (ElementNotAvailableException) { return new List<AutomationElement>(); }
    }

    /// <returns>The button that ends the call if there is one, else the one that starts it; null without either.</returns>
    static AutomationElement ChooseButton(List<AutomationElement> controls)
    {
        return controls.FirstOrDefault(control => IsNamed(control, ButtonNames.EndCall))
            ?? FindUnnamedEnd(controls)
            ?? FindStopOfCall(controls)
            ?? controls.FirstOrDefault(control => IsNamed(control, ButtonNames.StartCall))
            ?? controls.Where(control => IsNamed(control, ButtonNames.Dictate)).Select(FindUnnamedStart).FirstOrDefault(start => start != null);
    }

    static bool IsMicrophone(AutomationElement control)
    {
        return IsNamed(control, ButtonNames.MuteMicrophone, ButtonNames.UnmuteMicrophone);
    }

    /// <summary>A chat ends its call with a plain "Stop", right after the microphone's button; any other one interrupts an answer.</summary>
    static AutomationElement FindStopOfCall(List<AutomationElement> controls)
    {
        var next = controls.SkipWhile(control => !IsMicrophone(control)).Skip(1).FirstOrDefault();
        return next != null && IsNamed(next, ButtonNames.Stop) ? next : null;
    }

    /// <summary>The button that ends the call, whatever its name: it follows the microphone's in the call's group.</summary>
    static AutomationElement FindUnnamedEnd(List<AutomationElement> controls)
    {
        var group = controls.Where(IsMicrophone).Select(FindCallGroup).FirstOrDefault(found => found != null);
        return group == null ? null : group.FindAll(TreeScope.Descendants, AnyEnabledButton).Cast<AutomationElement>().SkipWhile(button => !IsMicrophone(button)).Skip(1).FirstOrDefault();
    }

    /// <summary>The button that starts a call, whatever its name: it comes right before the one that dictates.</summary>
    /// <remarks>Without voice, another button may be there. One that opens a menu is not it.</remarks>
    static AutomationElement FindUnnamedStart(AutomationElement dictate)
    {
        var before = TreeWalker.RawViewWalker.GetPreviousSibling(dictate);
        var button = before == null ? null : before.FindFirst(TreeScope.Subtree, AnyEnabledButton);
        object pattern;
        var isPlain = button != null && button.TryGetCurrentPattern(InvokePattern.Pattern, out pattern) && !button.TryGetCurrentPattern(ExpandCollapsePattern.Pattern, out pattern);
        return isPlain ? button : null;
    }

    static AutomationElement FindCallGroup(AutomationElement button)
    {
        const int maxLevels = 4;
        var parent = button;
        for (var level = 0; level < maxLevels && parent != null; level++)
        {
            parent = TreeWalker.RawViewWalker.GetParent(parent);
            if (parent != null && IsNamed(parent, ButtonNames.VoiceMode)) return parent;
        }
        return null;
    }

    static void ShowApp(IntPtr window)
    {
        if (window == IntPtr.Zero) { Process.Start("explorer.exe", App); return; }
        if (IsIconic(window)) ShowWindow(window, SW_RESTORE);
        SetForegroundWindow(window);
    }
}
