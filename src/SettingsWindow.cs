using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

/// <summary>The choices of <see cref="Settings"/>; each change applies at once.</summary>
sealed class SettingsWindow : Window
{
    static readonly Brush Paper = Freeze(0x26, 0x26, 0x24), Raised = Freeze(0x36, 0x36, 0x33), Ink = Freeze(0xF5, 0xF4, 0xEF), Faint = Freeze(0xB0, 0xAE, 0xA5), Blue = Freeze(0x6A, 0xA9, 0xF4);

    readonly KeyField callKey, dictationKey;

    public SettingsWindow(HotkeyListener listener, HotkeyListener dictationListener)
    {
        callKey = new KeyField("Call key", "Press it anywhere to start a call, and again to end it.", listener, () => Settings.Hotkey, chosen => Settings.Hotkey = chosen);
        dictationKey = new KeyField("Dictation key", "Press it anywhere to dictate in the message box, and again to finish.", dictationListener, () => Settings.DictationHotkey, chosen => Settings.DictationHotkey = chosen);
        Title = "Claude Call";
        Background = Paper;
        Foreground = Ink;
        FontSize = 14;
        Width = 400;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.CanMinimize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        var column = new StackPanel { Margin = new Thickness(24, 20, 24, 24) };
        foreach (var element in callKey.Elements.Concat(dictationKey.Elements).Concat(new[]
        {
            BuildBox("Dictate only while the key is held", Settings.HoldsDictation, isChecked => Settings.HoldsDictation = isChecked),
            BuildBox("Send the message when dictation ends", Settings.SendsDictation, isChecked => Settings.SendsDictation = isChecked),
            BuildBox("Start without opening the Claude window", Settings.StartsInBackground, isChecked => Settings.StartsInBackground = isChecked),
            BuildBox("Launch when Windows starts", Settings.LaunchesAtStartup, isChecked => Settings.LaunchesAtStartup = isChecked)
        }))
            column.Children.Add(element);
        Content = column;
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        var recording = callKey.IsRecording ? callKey : dictationKey.IsRecording ? dictationKey : null;
        if (recording == null) { base.OnPreviewKeyDown(e); return; }
        e.Handled = true;
        recording.Take(e.Key == Key.System ? e.SystemKey : e.Key);
    }

    protected override void OnClosed(EventArgs e)
    {
        callKey.Cancel();
        dictationKey.Cancel();
        base.OnClosed(e);
    }

    static Brush Freeze(byte red, byte green, byte blue)
    {
        var brush = new SolidColorBrush(Color.FromRgb(red, green, blue));
        brush.Freeze();
        return brush;
    }

    static bool IsModifier(Key key)
    {
        return (key >= Key.LeftShift && key <= Key.RightAlt) || key == Key.LWin || key == Key.RWin;
    }

    static Button BuildKeyButton()
    {
        var frame = new FrameworkElementFactory(typeof(Border));
        frame.SetValue(Border.BackgroundProperty, Raised);
        frame.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
        frame.SetValue(Border.BorderThicknessProperty, new Thickness(1.5));
        frame.SetBinding(Border.BorderBrushProperty, new System.Windows.Data.Binding("BorderBrush") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        var label = new FrameworkElementFactory(typeof(ContentPresenter));
        label.SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Center);
        label.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
        frame.AppendChild(label);
        return new Button { Height = 44, FontSize = 16, Foreground = Ink, BorderBrush = Raised, Cursor = Cursors.Hand, Template = new ControlTemplate(typeof(Button)) { VisualTree = frame } };
    }

    static CheckBox BuildBox(string label, bool isChecked, Action<bool> save)
    {
        var box = new CheckBox { Content = label, Foreground = Ink, IsChecked = isChecked, VerticalContentAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 12, 0, 0) };
        box.Checked += (sender, e) => save(true);
        box.Unchecked += (sender, e) => save(false);
        return box;
    }

    /// <summary>A key to pick by pressing it, with its title and a line that says what it does.</summary>
    sealed class KeyField
    {
        readonly string title, purpose;
        readonly HotkeyListener listener;
        readonly Func<Hotkey> saved;
        readonly Action<Hotkey> save;
        readonly Button button = BuildKeyButton();
        readonly TextBlock hint = new TextBlock { Foreground = Faint, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0), MinHeight = 36 };

        public KeyField(string title, string purpose, HotkeyListener listener, Func<Hotkey> saved, Action<Hotkey> save)
        {
            this.title = title;
            this.purpose = purpose;
            this.listener = listener;
            this.saved = saved;
            this.save = save;
            button.Click += (sender, e) => StartRecording();
            button.LostKeyboardFocus += (sender, e) => Cancel();
            Show(saved(), purpose);
        }

        public bool IsRecording { get; private set; }

        public UIElement[] Elements
        {
            get { return new UIElement[] { new TextBlock { Text = title, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 12, 0, 8) }, button, hint }; }
        }

        public void Take(Key key)
        {
            if (IsModifier(key)) return;
            var pressed = new Hotkey(Keyboard.Modifiers, key);
            if (key == Key.Escape && pressed.Modifiers == ModifierKeys.None) Cancel();
            else if (!pressed.IsSafe) hint.Text = pressed.Label + " is used for typing: hold Ctrl or Alt with it.";
            else StopRecording(pressed);
        }

        public void Cancel()
        {
            if (IsRecording) StopRecording(saved());
        }

        void StartRecording()
        {
            IsRecording = true;
            listener.Release();
            button.Content = "Press a key…";
            button.BorderBrush = Blue;
            hint.Text = "A key alone, such as Page Up or F9, or with Ctrl, Alt or Shift. Esc to cancel.";
            button.Focus();
        }

        void StopRecording(Hotkey chosen)
        {
            IsRecording = false;
            if (listener.TryListen(chosen))
            {
                save(chosen);
                Show(chosen, purpose);
                return;
            }
            listener.TryListen(saved());
            Show(saved(), chosen.Label + " is already used, by another program or the other key: pick another one.");
        }

        void Show(Hotkey hotkey, string message)
        {
            button.Content = hotkey.Label;
            button.BorderBrush = Raised;
            AutomationProperties.SetName(button, title + ": " + hotkey.Label);
            hint.Text = message;
        }
    }
}
