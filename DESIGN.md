# Smart Quicksaves: design notes

Settled decisions with their reasons, rejected alternatives, and game facts that explain a choice. Edited in place. Stays in the repo, never ships.

## Purpose
The game keeps the last few quicksaves, so a player who quicksaves often can only go back a few minutes. The mod keeps the newest few and, behind them, older ones spaced out in play time, so the same number of files reaches hours back. It is a port of the author's Witcher 3 mod [Rotating Quicksaves](https://www.nexusmods.com/witcher3/mods/15540), with the same rule; that mod has been in use there since before this one and is the reference for how the rule should behave.

## Settled
- **The rule works on play time only.** Keep the newest N; of the rest keep one only if it is at least the chosen interval of play time older than the last one kept, up to M older saves. Because nothing else enters the decision, two computers sharing saves arrive at the same list. The walk starts from the oldest save, so a save once kept as a spacing mark stays the mark until it ages out; walking from the newest would move the marks with every save. When more than M older saves qualify, the oldest of them go.
- **Defaults 3 newest, 8 older, 15 minutes** (the Witcher 3 mod used 5, 5 and 30). Real gaps between kept saves run from the interval to about one and a half times it, so a shorter interval with more older saves gives a smoother ladder for the same reach.
- **Newest plus older is capped at 25**, the top of the game's own quicksave slider.
- **The mod raises the game's quicksave slots setting to 25 and leaves it there.** If the mod breaks or is removed, the game's own rotation then fills free slots before it overwrites anything, so the spaced saves are not eaten at once.
- **Only quicksaves of the current playthrough are touched.** Manual saves, autosaves, other characters' saves and ironman games are left alone.
- **Failure is detected by behaviour, never by game version.** If the hooks are missing at start, or pruning throws, the mod changes nothing and warns on screen. A version check would lock out every small patch.
- **When more quicksaves exist than newest + older + 5, the rule runs before the game picks a slot** (1.0.2). Otherwise the new save takes over the oldest file and its number. This happens when saves removed on one computer return through Steam Cloud.
- **The on-screen message after a quicksave says how many were kept and removed.** The log names each removed save.

## Rejected
- A game-version check to disable the mod: see above.
- Spacing by wall-clock time: play time is what the player thinks in, and it is identical on every machine.
- Trying to stop Steam Cloud from bringing removed saves back: not controllable from a mod, and the next quicksave repairs it.
- Renaming saves that the game numbers oddly (its unique-name suffix, low numbers reappearing with the mod off): the game's own behaviour, left as is.

## Game facts
- The game's quicksave keeps the last "slots" quicksaves of the playthrough and, when all are used, overwrites the oldest file instead of making a new one.
- F5 does nothing during dialogue; the mod is never called there.
- An ironman game has a single save of its own type; quicksave only shows the game's message.
- Steam Cloud: a computer that is far behind does a full sync, which downloads but does not delete, so saves removed elsewhere survive there and are uploaded again. Deletions made while the game runs do propagate.
- Saves are about 3 to 4 MB each, so cloud space is not a practical limit at these counts.
