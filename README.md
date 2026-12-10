# YATUIDE — Yet Another TUI IDE

A terminal IDE for working with coding agents.

I used JetBrains IDEs for my day-to-day work. When I started working with
coding agents, I tried tools like Orca and Herdr to find an environment
that fit my workflow. I built YATUIDE to put the tools I use in one compact
interface. The terminal takes up the main pane, and a JetBrains-inspired
sidebar gives me access to project files and Git changes.

## Features

- Up to nine terminal tabs. New tabs open in the active session's directory.
- Launch your shell, Codex CLI, or Claude Code.
- Browse project files in a resizable sidebar.
- Edit text with Vim-like commands and C# syntax highlighting.
- Review changed and untracked files, and switch between the diff and the current file.
- Navigate the workspace with the command palette and keyboard shortcuts.

## Screenshots

### Theme Switching

Open the command palette with `Ctrl+Y` or `Alt+Y`, select **Theme**, and
choose **NextStepLike** or **Terminal.Gui**. The active theme appears in
the picker title.

![YATUIDE switching from NextStepLike to Terminal.Gui and back, showing the change in terminal colors](docs/screenshots/theme-switching.gif)

### Git Diff

Review tracked changes and untracked files in the sidebar. Open a file to see
its diff with additions and removals highlighted.

![Git Diff sidebar and a C# file diff with highlighted additions](docs/screenshots/git-diff.png)

### Vim-like Editor

Edit a file with Normal, Insert, and Command modes. The bottom-right corner
shows the current line and column.

![Vim-like editor showing a C# file in Normal mode with the line and column indicator](docs/screenshots/vim-like-editor.png)

### Directory File Tree

Browse the active terminal's directory. Yellow text marks Git changes on
files and on the folders that contain them.

![Directory file tree with folder icons and Git highlights alongside the Codex terminal](docs/screenshots/directory-file-tree.png)

## Getting Started

Use an interactive terminal with the .NET 10 SDK installed. Make sure Git and
any CLI you want to launch are available on your `PATH`.

```sh
git clone https://github.com/yancarvalho13/YATUIDE-Yet-Another-TUI-IDE.git
cd YATUIDE-Yet-Another-TUI-IDE
dotnet run --project YATUIDE
```

To start directly in Codex or Claude Code, run `dotnet run --project YATUIDE -- codex`
or `dotnet run --project YATUIDE -- claude`.

## Command Palette

Press `Ctrl+Y` or `Alt+Y` to open the palette. Type to filter the commands
and press `Enter` to run the selected command.

- **Show Explorer** toggles the file tree in the sidebar.
- **Show Git Diff** lists changed and untracked files in the sidebar.
- **New Terminal** opens a tab in the active terminal's directory.
- **Theme** changes the workspace theme.

Type `exit` in a shell to close its tab. The IDE selects the tab to the
right, or the previous tab if there is none to the right. Closing the last
terminal ends the IDE session.

## Keyboard Shortcuts

| Shortcut | Action |
| --- | --- |
| `Ctrl+J` and `Ctrl+L` | Focus the sidebar and the main pane, respectively. |
| `j` and `k` | Move down and up in the sidebar or Git Diff preview. |
| `Space` | Open the selected file from the Explorer or open its preview from Git Diff. |
| `Ctrl+]` | Switch between the diff and the current file. |
| `Ctrl+X` | Close the Git Diff preview. |
| `Ctrl+Shift+1` to `Ctrl+Shift+9` | Select a terminal tab when the host terminal supports these shortcuts. |
| `F12` | Close the IDE. If the editor has unsaved changes, the IDE asks for confirmation. |

## Using the Editor

Press `Space` on a text file in the Explorer to open it in Normal mode.
The title shows the current mode and an asterisk when there are unsaved
changes. The editor supports UTF-8 with or without a BOM and UTF-16 with a
BOM. It refuses files with mixed line endings or text that would change
during loading, preserving the contents on disk.

| Mode | Commands |
| --- | --- |
| Normal | Move with `h`, `j`, `k`, `l`, or the arrow keys. Use `e` to go to the end of a word, `b` to go back to the start of a word, and `gg` or `G` to go to the first or last line. Use `i` to insert at the cursor, `a` to insert after it, or `o` to open a line below. Use `x` to delete a character, `dd` to delete a line, and `dw` to delete to the start of the next word or the end of the line. Use `u` to undo and `Ctrl+R` to redo. |
| Insert | Type, paste, or edit text. Press `Esc` to return to Normal mode. |
| Command | Type `:` in Normal mode. Press `Enter` to run the command or `Esc` to cancel. Use `:w` to save, `:q` to close if there are no unsaved changes, `:wq` to save and close, or `:q!` to discard changes and close. |

Use `Ctrl+J` to navigate the sidebar and `Ctrl+L` to return to the editor.
Close the editor before opening another file, viewing a Git diff, or switching
terminals. The active terminal tab reappears when the editor closes.

## License

YATUIDE is licensed under the [GNU General Public License v3.0](LICENSE)
(`GPL-3.0-only`). If you distribute a modified version, you must keep the
same license and provide the corresponding source code to recipients.
