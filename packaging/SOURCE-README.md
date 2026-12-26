# Smart Quicksaves: source

Source code of Smart Quicksaves, a Unity Mod Manager mod for Warhammer 40,000:
Rogue Trader. Every quicksave becomes a new save, and after each one the mod
removes the quicksaves that are no longer needed: it keeps the newest few, plus
older ones spread out over play time. This archive is the source of version
@VERSION@; the ready-to-use mod is the other download.

## Layout

    src/RTSmartQuicksaves/   the mod: C# sources, project file, Info.json
    tests/RetentionTests/    tests of the keep/remove rule; they need no game files
    reference-dlls.txt       the game DLLs the mod was compiled against
    LICENSE                  MIT

| File | Role |
|---|---|
| Main.cs | Unity Mod Manager entry point, the settings window, on-screen messages |
| Settings.cs | saved settings and their limits |
| Patches.cs | the two Harmony hooks: the next quicksave slot, and after a save is written |
| Keeper.cs | gathers the playthrough's quicksaves and has the game delete the unneeded ones |
| Retention.cs | the rule itself, free of game types |
| Numbering.cs | the number in a quicksave's name |
| GameSlots.cs | raises the game's own quicksave slots setting as a safety net |

## Build

You need the .NET 8 SDK (or newer) and your own copy of the game. No NuGet
packages are used. The mod compiles against the game's own DLLs, which are not
included here and must not be redistributed.

1. Make an empty directory for the reference DLLs.
2. Copy into it the DLLs from the game's `WH40KRT_Data/Managed` directory. The
   ones listed in `reference-dlls.txt` are enough; copying all of them also
   works in principle but only that list has been built against.
3. Copy `UnityModManager.dll` into it as well. It is in
   `<LocalLow>/Owlcat Games/Warhammer 40000 Rogue Trader/UnityModManager/`.
4. Build:

       dotnet build -c Release src/RTSmartQuicksaves -p:RTRefs=/path/to/that/directory

   Instead of `-p:RTRefs` you can set the `RT_REFS` environment variable.

The result is `dist/RTSmartQuicksaves/` with `RTSmartQuicksaves.dll` and
`Info.json`.

The tests of the rule run without the game:

    dotnet run --project tests/RetentionTests

`<LocalLow>` is `%USERPROFILE%\AppData\LocalLow` on Windows. On Linux and the
Steam Deck it is inside the game's Proton prefix:
`steamapps/compatdata/2186680/pfx/drive_c/users/steamuser/AppData/LocalLow`.

## Install

Copy `dist/RTSmartQuicksaves/` to
`<LocalLow>/Owlcat Games/Warhammer 40000 Rogue Trader/UnityModManager/RTSmartQuicksaves/`.

## Notes for modders

- Written against game version 1.7.2. The mod hooks two methods of the game's
  `SaveManager`: the public `GetNextQuickslot` and the private
  `PostSaveCallback`. A game update can rename them. The mod checks for that
  when it starts, by looking for the methods and never by comparing version
  numbers, and then changes nothing and tells the player on screen.
- Saves are only ever deleted through the game's own `RequestDeleteSave`, so
  Steam Cloud copies and the save list stay consistent.
- The rule in `Retention.cs` is plain C# with no game types, which is why it
  can be tested on its own.

## Licence

MIT; see `LICENSE`. The game and its DLLs belong to their owners and are not
covered by it.
