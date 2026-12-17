# Editor Instance Badge

Marks a Unity Editor window with a label and a colour, so that several checkouts of the same project open at once can be told apart.

![The badge on the Unity main toolbar, next to its settings window](Documentation~/screenshot.png)

When it is on, it can show:

- a badge with a label on the main toolbar,
- a coloured strip along the bottom of the main toolbar,
- the label at the front of the window title, which is what the taskbar and Alt+Tab show.

It is off until you turn it on, and it hooks nothing into the editor while it is off. Adding the package to a shared project changes nothing for the rest of the team.

## Install

In the Package Manager choose **Add package from git URL** and enter:

```
https://github.com/DeanIsseyegh/unity-editor-instance-badge.git
```

Or add it to `Packages/manifest.json`, pinned to a tag:

```json
"com.cavaliergamestudios.editor-instance-badge": "https://github.com/DeanIsseyegh/unity-editor-instance-badge.git#v1.0.0"
```

## Use

Everything is under **Tools > Editor Instance Badge**:

| Menu item | What it does |
|---|---|
| Enabled | Turns the badge on or off for this checkout. |
| Label > None | Shows no label. |
| Label > Repository Folder | Uses the name of the folder that holds `.git` or `.svn`. |
| Label > Custom... | Uses your own text, typed in the settings window. |
| Use Colour | Colours the badge and shows the strip. |
| Show Label in Window Title | Puts `[label]` at the front of the window title. |
| Settings... | Opens the settings window, which also has the colour picker. |

Clicking the badge on the toolbar opens the settings window too.

The label and the colour are independent, so you can have both, a label on its own, or a colour on its own.

## Where the settings are kept

In `UserSettings/EditorInstanceBadge.json` inside the project. Unity's `UserSettings` folder is meant to stay out of version control, so the settings belong to one person's one checkout. Until you pick a colour, a default is chosen from the project's path, so two checkouts normally start with different colours.

## Compatibility

- Tested on Unity 6000.0 on Windows.
- Unity 6.0 has no public API for adding to the main toolbar, so the badge and the strip are added through the editor's internal `UnityEditor.Toolbar` view. If a Unity version changes that view, the badge and the strip do not appear, and the window title is still marked.

## Licence

MIT. See [LICENSE.md](LICENSE.md).
