# Claude Call

One key to start or end a voice call with Claude, from anywhere in Windows, and a small animated overlay while you are on it.

![Page Up starts a call, the bars turn blue when you speak and orange when Claude does, Page Up ends it](images/demo.gif)

*The real overlay, with simulated sound levels.*

Press **Page Up**: the Claude desktop app comes to the front and a call starts in the session it shows. It can also stay in the background: see [the settings](#the-settings). Press it again, from any app, and the call ends.

> Unofficial project, not affiliated with or endorsed by Anthropic.

## Requirements

- Windows 10 or 11, 64-bit
- The [Claude desktop app](https://claude.com/download), in any of its languages, with voice available: the **Talk to Claude** button in Code, or **Use voice mode** in a chat

There is nothing else to install.

## Install

1. Download [**ClaudeCall.exe**](https://github.com/Willdu69/claude-call/releases/latest/download/ClaudeCall.exe).
2. Put it in a folder of its own, somewhere it can stay, such as `Documents\Claude Call`.
3. Double-click it: the settings open, and its icon appears by the clock.

The program is not signed, so Windows may say it "protected your PC". Click **More info**, then **Run anyway**. If you would rather not, build it yourself.

To update, quit the program and replace the file with the new one. Your settings are kept.

### Build it yourself

It is built with the C# compiler that comes with Windows:

```powershell
git clone https://github.com/Willdu69/claude-call.git
cd claude-call
powershell -ExecutionPolicy Bypass -File install.ps1
```

This builds `ClaudeCall.exe`, puts a **Claude Call** shortcut on your desktop, starts the program and opens its settings. Keep the folder: the shortcut points to it.

## Use

| You want to | Do this |
|---|---|
| Start a call | Open a Code session or a chat in Claude, then press Page Up |
| End the call | Press Page Up again |
| Dictate a message | Press Page Down, speak, then press it again: the message is sent. Or hold it while you speak, if you ticked that |
| Open the settings | Click the Claude Call icon by the clock, or double-click `ClaudeCall.exe` again |
| Turn the program off | Right-click the icon by the clock, then **Quit** |
| Turn it on again | Double-click `ClaudeCall.exe`, or its desktop shortcut |

While the program runs, its key is taken in every app, so Page Up no longer scrolls. Once it is off, the key works as usual again.

### The overlay

During a call, a small pill sits at the bottom of your main screen. Its bars move with the sound: **blue when you speak, orange when Claude does**. Clicks go through it, and it never takes the focus.

It shows whenever the Claude app listens to your microphone, so also while you dictate.

### The settings

![The settings window](images/settings.png)

- **Call key**: click it, then press the key or combination you want, such as `F9` or `Ctrl + Alt + C`. Keys used for typing need Ctrl, Alt or Windows with them.
- **Dictation key**: Page Down unless you pick another. It presses the app's **Dictate** button, then **Finish dictating**.
- **Dictate only while the key is held**: dictation ends when you let go, instead of at the next press. Off until you tick it.
- **Send the message when dictation ends**: once the words are in the message box, it presses **Send**. On until you untick it.
- **Start without opening the Claude window**: the keys leave the window as it is, even minimized. The call or the dictation starts in the session that window last showed. If Claude has no window at all, it opens anyway. Off until you tick it.
- **Launch when Windows starts**: off until you tick it.

Changes apply at once.

## How it works

| File | What it does |
|---|---|
| [`Program.cs`](src/Program.cs) | Ties everything together, with the icon by the clock |
| [`Hotkey.cs`](src/Hotkey.cs) | Takes the key from Windows (`RegisterHotKey`) |
| [`CallButton.cs`](src/CallButton.cs) | Finds and presses the app's call button through UI Automation, the interface screen readers use. A minimized or covered app stops updating what it lists there, so it is asked to refresh first |
| [`DictationButton.cs`](src/DictationButton.cs) | Does the same for dictation, then presses Send |
| [`ButtonNames.cs`](src/ButtonNames.cs) | What the app calls its buttons in each of its 10 languages. All are looked for at once, so there is no language to choose |
| [`CallAudio.cs`](src/CallAudio.cs) | Reads how loud you and Claude are from the meters of Windows' volume mixer |
| [`Overlay.cs`](src/Overlay.cs) | Draws the animated pill |
| [`SettingsWindow.cs`](src/SettingsWindow.cs), [`Settings.cs`](src/Settings.cs) | The settings, kept in the registry under `HKEY_CURRENT_USER\Software\ClaudeCall` |

It runs on your machine only: it makes no network request and **records no sound**, it only reads volume levels. The call itself is the Claude app's own.

**Why not a plain shortcut key?** Windows can give a desktop shortcut its own key, and the first version did that. On the machine it was written on, Windows took about 3 seconds to react. Listening for the key directly brought the whole thing down to about 0.1 second.

## Uninstall

Untick **Launch when Windows starts**, quit the program, then delete its folder, and the desktop shortcut if you built it yourself.

## Troubleshooting

`last-run.txt`, next to the program, says what the last key press did and how long it took.

- **"No call button in the Claude window"**: open a session first. If one is open, the app may have renamed its buttons: [build it yourself](#build-it-yourself), changing the names in `src/ButtonNames.cs` first.
- **"Already used by another program"**: pick another key in the settings.
- **The app is never found**: only the packaged version of Claude, installed under `WindowsApps`, is recognised.

## License

[MIT](LICENSE)
