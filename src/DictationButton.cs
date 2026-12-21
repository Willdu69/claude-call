using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Input;

/// <summary>The dictation button of the message box shown in the Claude app, and the button that sends that message.</summary>
/// <remarks>Buttons are found by their English names: change them here if the app renames them.</remarks>
static class DictationButton
{
    /// <remarks>"Turn on microphone" also unmutes a call: no button is pressed during one.</remarks>
    static readonly string[] StartNames = { "Dictate", "Turn on microphone" }, EndNames = { "Finish dictating", "Stop dictation" }, CallNames = { "End call", "End voice mode" }, SendNames = { "Send message", "Send" };
    static readonly Condition Controls = CallButton.EnabledButtons(StartNames.Concat(EndNames).Concat(CallNames)), Start = CallButton.EnabledButtons(StartNames), Send = CallButton.EnabledButtons(SendNames);

    /// <summary>Finishes the dictation in progress, and sends the message if asked; else starts one.</summary>
    /// <param name="isAppShown">Whether starting brings the app to the front.</param>
    /// <returns>Whether a dictation was started, rather than finished; null when no button showed up in time.</returns>
    public static bool? Toggle(bool isAppShown, bool sends)
    {
        return Press(isAppShown, sends, Choose);
    }

    /// <summary>Dictates for as long as <paramref name="key"/> is held, then finishes as <see cref="Toggle"/> does.</summary>
    /// <returns>Like <see cref="Toggle"/>, for the last button pressed.</returns>
    public static bool? Hold(Key key, bool isAppShown, bool sends)
    {
        const int pollMs = 30;
        var isStarted = Toggle(isAppShown, sends);
        if (isStarted != true) return isStarted;
        while (HeldKeys.IsHeld(key)) Thread.Sleep(pollMs);
        return Press(isAppShown, sends, controls =>
        {
            var button = Choose(controls);
            return button != null && IsEnd(button) ? button : null;
        });
    }

    static bool? Press(bool isAppShown, bool sends, Func<List<AutomationElement>, AutomationElement> choose)
    {
        var isStarted = CallButton.Press(isAppShown, Controls, choose, IsEnd);
        if (isStarted == false && sends) SendWhenWritten();
        return isStarted;
    }

    static AutomationElement Choose(List<AutomationElement> controls)
    {
        if (controls.Any(control => CallNames.Contains(control.Current.Name))) return null;
        return controls.FirstOrDefault(IsEnd) ?? controls.FirstOrDefault();
    }

    static bool IsEnd(AutomationElement button)
    {
        return EndNames.Contains(button.Current.Name);
    }

    /// <summary>Waits for the words to be written, which the dictation button tells by coming back, then presses the nearest send button.</summary>
    /// <remarks>Gives up when nothing can be sent soon after, such as after silence.</remarks>
    static void SendWhenWritten()
    {
        const int timeoutMs = 10000, retryMs = 100, sendableMs = 2000;
        var watch = Stopwatch.StartNew();
        long writtenAt = timeoutMs;
        while (watch.ElapsedMilliseconds < Math.Min(timeoutMs, writtenAt + sendableMs))
        {
            Thread.Sleep(retryMs);
            try
            {
                var window = CallButton.FindWindow();
                var anyControl = CallButton.FindControls(window, Controls).FirstOrDefault();
                if (anyControl != null) CallButton.Refresh(CallButton.PageOf.GetParent(anyControl));
                var start = CallButton.FindControls(window, Start).FirstOrDefault();
                if (start != null) writtenAt = Math.Min(writtenAt, watch.ElapsedMilliseconds);
                var send = start == null ? null : FindNearest(start, Send);
                if (send == null) continue;
                CallButton.Click(send);
                return;
            }
            catch (ElementNotAvailableException) { /* WARNING: the page redraws at any time; look again */ }
        }
    }

    /// <returns>The first match under the closest parent of <paramref name="from"/> that holds one; null when none does.</returns>
    static AutomationElement FindNearest(AutomationElement from, Condition condition)
    {
        const int maxLevels = 8;
        var parent = from;
        for (var level = 0; level < maxLevels && parent != null; level++)
        {
            parent = TreeWalker.RawViewWalker.GetParent(parent);
            var found = parent == null ? null : parent.FindFirst(TreeScope.Descendants, condition);
            if (found != null) return found;
        }
        return null;
    }
}
