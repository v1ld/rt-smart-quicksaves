# Smart Quicksaves

A Unity Mod Manager mod for Warhammer 40,000: Rogue Trader. Every quicksave is a
new save, and after each one the mod deletes the quicksaves you no longer need.
You keep the last few, plus some older ones spread out over your play time. Press
F5 as often as you like and still have a way back to an hour or two ago.

Written against game build 1.7.2.2549 and tested there with keyboard and mouse.
In an ironman (Grim Darkness) game the mod stays out of the way: that mode has a
single save and keeps it.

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

## Steam Cloud

Deleting a quicksave also deletes its Steam Cloud copy, as if you had deleted it
in the game's save window.

The game uploads every save, and the cloud space is limited. When it is full, the
game itself removes the oldest cloud copies to make room, manual saves included.
The files on your computer stay. More quicksaves fill the space sooner, so choose
lower numbers if you rely on the cloud.

If you play on more than one computer, quicksaves deleted on one can come back
from another. The next quicksave removes them again by the same rule.

## Install

Copy `dist/RTSmartQuicksaves/` to
`<LocalLow>/Owlcat Games/Warhammer 40000 Rogue Trader/UnityModManager/RTSmartQuicksaves/`.

It can be added or removed at any time. The saves are ordinary ones and nothing of
the mod is stored in them. With the mod switched off or removed, the game goes
back to its own rotation over its quicksave slots setting, which the mod left at
25 or higher: it fills the free slots, then overwrites the oldest quicksave.

## How it works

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

## Build

Needs the .NET 8 SDK and a directory holding the game's managed DLLs plus
`UnityModManager.dll` and `0Harmony.dll`. These are only referenced, never
copied.

    dotnet build -c Release src/RTSmartQuicksaves -p:RTRefs=/path/to/dlls

`RTRefs` defaults to the `RT_REFS` environment variable, then to
`../../../rt-refs` relative to the project. Output goes to
`dist/RTSmartQuicksaves/`.

The retention rule has tests that need no game files:

    dotnet run --project tests/RetentionTests

## Licence

MIT; see `LICENSE`.
