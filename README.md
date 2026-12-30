# Smart Quicksaves

A Unity Mod Manager mod for Warhammer 40,000: Rogue Trader. Every quicksave is a
new save, and after each one the mod deletes the quicksaves you no longer need.
You keep the last few, plus some older ones spread out over your play time. Press
F5 as often as you like and still have a way back to an hour or two ago.

Download: <https://www.nexusmods.com/warhammer40kroguetrader/mods/905>

Written against game version 1.7.2 (build 1.7.2.2549) and tested there with
keyboard and mouse.

## What it does

With the default settings, after each quicksave:

- The **3 newest** quicksaves are kept, however close together they are.
- Of the older ones, up to **8** are kept that are at least **15 minutes of play
  time** apart.
- The rest are deleted.

If you quicksave every 5 minutes, you have saves from about 0, 5, 10, 25, 40, 55,
70, 85, 100, 115 and 130 minutes ago. The older ones are at least 15 minutes
apart; when you save less regularly the gaps are often somewhat longer, because
the next save kept is the first one past the mark.

New quicksaves are numbered upwards and a number is not used again, so a higher
number is a newer save. F9 loads the newest one, as before.

**The first quicksave with the mod also thins out the quicksaves you already have
in that playthrough.** To keep one for good, make a normal save.

Never touched: manual saves, autosaves, saves of other playthroughs, and ironman
games, which have only one save.

### How it works

- When the game asks for its next quicksave slot, which would be its oldest one
  once all are used, the mod gives it a new one.
- If there are more than 5 quicksaves above newest + older together, the mod
  applies its rule before the save as well, so that the new save still gets a slot
  and number of its own. (Before 1.0.2 it overwrote the oldest one.)
- After the game has written a quicksave, the mod picks the ones to delete and
  hands them to the game's own delete function. It never touches files itself. A
  failed save deletes nothing.
- Saves are ordered by the real time stored in them. The spacing is measured in
  play time, as the difference in either direction, because play time goes back
  when you load an older save. The saves of the abandoned branch then age out like
  any others.
- The save just made is never deleted.
- If a load is under way or the game is refreshing its save list, nothing is
  deleted; the next quicksave catches up.
- If the mod does not fit a new game version, it stays off. If deleting fails, it
  stops making new slots until it works again, so saves do not pile up.

## Settings

In the Unity Mod Manager window (Ctrl+F10):

- **Newest to keep** (3): 1 to 25.
- **Older to keep** (8): 0 to 24, and at most 25 together with the newest. With 0 the mod simply keeps the newest ones.
- **Minutes played between older ones** (15): 0 to 120. With 0 the older ones are
  not spaced, only limited in number.
- **Show how many quicksaves were kept and removed** (on): replaces the game's
  text on screen after a quicksave. The combat log keeps the game's own line. The
  message is in English only.
- **Log each new and deleted quicksave** (off): writes to the Unity Mod Manager
  log.

A change takes effect at the next quicksave.

### The game's own quicksave slots setting

The mod does not use the game's "quicksave slots" setting while it works, but it
raises that setting to the top of its slider (25) and says so once. It never
lowers it. Newest + older together are limited to 25 for the same reason.

This is a safety net. If a game update breaks the mod, or you remove it, the game
goes back to its own rotation. With the game's default of 3 slots it could overwrite
quicksaves the mod had kept. At 25 it first fills the free slots, and only then
overwrites the oldest quicksave. The setting stays raised after the mod is
removed; lower it in the game's settings if you want fewer.

### If the mod stops working

After a game update the mod may no longer fit the game. It then changes nothing,
and tells you on screen a few seconds into the game and at every quicksave:
"Smart Quicksaves does not work with this game version...". Old quicksaves
are then no longer removed, and once 25 exist each new one overwrites the oldest.
Until the mod is updated, make manual saves for anything you want to keep.

## Install

The game comes with Unity Mod Manager built in; no other mod is needed.

Download the mod from
[Nexus Mods](https://www.nexusmods.com/warhammer40kroguetrader/mods/905),
or build it as described below.
Copy the `RTSmartQuicksaves` folder, with `RTSmartQuicksaves.dll` and `Info.json`, to
`<LocalLow>/Owlcat Games/Warhammer 40000 Rogue Trader/UnityModManager/RTSmartQuicksaves/`,
then start the game.

`<LocalLow>` is `%USERPROFILE%\AppData\LocalLow` on Windows. On Linux and the
Steam Deck it is inside the game's Proton prefix:
`steamapps/compatdata/2186680/pfx/drive_c/users/steamuser/AppData/LocalLow`.

It can be added or removed at any time. The saves are ordinary ones and nothing of
the mod is stored in them. With the mod switched off or removed, the game goes
back to its own rotation over its quicksave slots setting, which the mod left at
25 or higher: it fills the free slots, then overwrites the oldest quicksave.

## Compatibility and limits

- In an ironman (Grim Darkness) game the mod stays out of the way: that mode has a
  single save and keeps it.
- The message on screen after a quicksave is in English only.
- Not tested in co-op.

### Steam Cloud

Deleting a quicksave also deletes its Steam Cloud copy, as if you had deleted it
in the game's save window.

The game uploads every save, and the cloud space is limited. When it is full, the
game itself removes the oldest cloud copies to make room, manual saves included.
The files on your computer stay. More quicksaves fill the space sooner, so choose
lower numbers if you rely on the cloud.

If you play on more than one computer, quicksaves deleted on one can come back
from another. The next quicksave removes them again by the same rule.

## Building from source

### Prerequisites

- The .NET 8 SDK or newer. No NuGet packages are used.
- Your own copy of the game, for the reference DLLs.

### Reference DLLs

The mod compiles against the game's own DLLs. They are copyrighted, are not
included in this repository and must not be redistributed.

1. Make an empty folder for them.
2. Copy into it the DLLs listed below from the game's `WH40KRT_Data/Managed`
   folder.
3. Copy `UnityModManager.dll` into it as well. It is in
   `<LocalLow>/Owlcat Games/Warhammer 40000 Rogue Trader/UnityModManager/`.

<details>
<summary>DLLs from <code>WH40KRT_Data/Managed</code> (46)</summary>

```
0Harmony.dll
Assembly-CSharp-firstpass.dll
Code.dll
Core.Async.dll
DOTween.dll
Kingmaker.Blueprints.Base.dll
Kingmaker.Controllers.Enums.dll
Kingmaker.Controllers.Interfaces.dll
Kingmaker.Enums.dll
Kingmaker.GameInfo.dll
Kingmaker.PubSubSystem.Core.Interfaces.dll
Kingmaker.Settings.Interfaces.dll
Kingmaker.UI.InputSystems.Enums.dll
Kingmaker.Utility.Enums.dll
Kingmaker.Utility.FlagCountable.dll
Newtonsoft.Json.dll
Owlcat.Runtime.Core.dll
Owlcat.Runtime.UI.dll
Owlcat.Runtime.UniRx.dll
Rewired_Core.dll
RogueTrader.GameCore.dll
RogueTrader.SharedTypes.dll
StatefulRandom.dll
System.Core.dll
System.Runtime.dll
System.Xml.dll
System.dll
UberLogger.dll
UniRx.dll
Unity.TextMeshPro.dll
UnityEngine.AnimationModule.dll
UnityEngine.CoreModule.dll
UnityEngine.IMGUIModule.dll
UnityEngine.InputLegacyModule.dll
UnityEngine.JSONSerializeModule.dll
UnityEngine.PhysicsModule.dll
UnityEngine.SharedInternalsModule.dll
UnityEngine.TextRenderingModule.dll
UnityEngine.UI.dll
UnityEngine.UIModule.dll
UnityEngine.dll
UnityModManagerBridge.dll
Utility.DotNetExtensions.dll
Utility.UnityExtensions.dll
mscorlib.dll
netstandard.dll
```

</details>

### Build

    dotnet build -c Release src/RTSmartQuicksaves -p:RTRefs=<folder with the reference DLLs>

Give the full path of the folder. Instead of `-p:RTRefs` you can set the
`RT_REFS` environment variable. The result is `dist/RTSmartQuicksaves/` with
`RTSmartQuicksaves.dll` and `Info.json`, ready to install.

### Tests

The keep/remove rule has tests. They need the .NET 8 runtime but no game files:

    dotnet run --project tests/RetentionTests

### Source layout

| Folder | Contents |
|---|---|
| `src/RTSmartQuicksaves/` | the mod: C# sources, project file, `Info.json` |
| `tests/RetentionTests/` | tests of the keep/remove rule |

Files of the mod:

| File | Role |
|---|---|
| Main.cs | Unity Mod Manager entry point, the settings window, on-screen messages |
| Settings.cs | saved settings and their limits |
| Patches.cs | the two Harmony patches: the next quicksave slot, and after a save is written |
| Keeper.cs | gathers the playthrough's quicksaves and has the game delete the unneeded ones |
| Retention.cs | the rule itself, free of game types |
| Numbering.cs | the number in a quicksave's name |
| GameSlots.cs | raises the game's own quicksave slots setting as a safety net |

[DESIGN.md](DESIGN.md) explains why the mod works the way it does.

### Notes for modders

- Written against game version 1.7.2. The mod patches two methods of the game's
  `SaveManager`: the public `GetNextQuickslot` and the private
  `PostSaveCallback`. A game update can rename them. The mod checks for that
  when it starts, by looking for the methods and never by comparing version
  numbers, and then changes nothing and tells the player on screen.
- Saves are only ever deleted through the game's own `RequestDeleteSave`, so
  Steam Cloud copies and the save list stay consistent.
- The rule in `Retention.cs` is plain C# with no game types, which is why it
  can be tested on its own.

## Licence

MIT; see [LICENSE](LICENSE). The game and its DLLs belong to their owners and are
not covered by it.
