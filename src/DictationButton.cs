using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Windows.Automation;

/// <summary>The dictation button of the message box shown in the Claude app, and the button that sends that message.</summary>
/// <remarks>Buttons are found by their English names: change them here if the app renames them.</remarks>
static class DictationButton
{
    const string StartName = "Dictate";
    static readonly string[] EndNames = { "Finish dictating", "Stop dictation" }, SendNames = { "Send message", "Send" };
    static readonly Condition Controls = CallButton.EnabledButtons(EndNames.Concat(new[] { StartName })), Start = CallButton.EnabledButtons(new[] { StartName }), Send = CallButton.EnabledButtons(SendNames);

    /// <summary>Finishes the dictation in progress, and sends the message if asked; else starts one.</summary>
    /// <param name="isAppShown">Whether starting brings the app to the front.</param>
    /// <returns>Whether a dictation was started, rather than finished; null when no button showed up in time.</returns>
    public static bool? Toggle(bool isAppShown, bool sends)
    {
        var isStarted = CallButton.Press(isAppShown, Controls, controls => controls.FirstOrDefault(IsEnd) ?? controls.FirstOrDefault(), IsEnd);
        if (isStarted == false && sends) SendWhenWritten();
        return isStarted;
    }

    static bool IsEnd(AutomationElement button)
    {
        return EndNames.Contains(button.Current.Name);
    }

    /// <summary>Waits for the words to be written, which the dictation button tells by coming back, then presses the nearest send button.</summary>
    /// <remarks>Gives up when nothing can be sent, such as after silence.</remarks>
    static void SendWhenWritten()
    {
        const int timeoutMs = 10000, retryMs = 100;
        var watch = Stopwatch.StartNew();
        while (watch.ElapsedMilliseconds < timeoutMs)
        {
            Thread.Sleep(retryMs);
            try
            {
                var window = CallButton.FindWindow();
                var anyControl = CallButton.FindControls(window, Controls).FirstOrDefault();
                if (anyControl != null) CallButton.Refresh(CallButton.PageOf.GetParent(anyControl));
                var start = CallButton.FindControls(window, Start).FirstOrDefault();
                var send = start == null ? null : FindNearest(start, Send);
                if (send == null) continue;
                ((InvokePattern)send.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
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
