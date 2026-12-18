# Better Phonebook

Better Phonebook adds unlocked suppliers, Odin Haraldsson and Joe Wild's assistant to Quick Dial in [Probably Stolen](https://store.steampowered.com/app/4348910/). It also shows unlocked contacts registered by other mods. You can make the first call without opening the business card or typing the number.

![Quick Dial before and after unlocking a supplier](docs/workshop/01-quick-dial.png)

Phone text appears immediately. The game still handles choices, story actions, free samples and cooldowns. Manual dialogue advance stays manual. When typing digits, the normal pause after the last key lets you enter longer numbers that share a prefix.

## Install

Subscribe on the [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3856703445) or download the [latest release](https://github.com/stanley50z/better-phonebook/releases/latest). For a manual install, extract the ZIP into the game's `Mods` folder. Check that `Mods/BetterPhonebook/` contains `manifest.xml` and `BetterPhonebook.dll`. Enable **Better Phonebook** in the Mods menu and restart the game. Automated checks use game version 1.0.1.6.

## Feature switches

Open **Mods → Better Phonebook → gear → Features** and press **Apply** after choosing your switches. All four start on and apply across saves. The game stores them in `ModConfigs/better_phonebook.json` under the diagnostics folder below.

| Switch | When off |
| --- | --- |
| Quick Dial before the first call | The game decides when unlocked contacts appear on Quick Dial. You can still add custom numbers. |
| Speed up calls | Calls use the game's normal ringing, pickup and text timing. |
| Edit contacts | Quick Dial ignores saved edits until you turn editing back on. The phone gear still lets you manage enabled auto-orders. |
| Allow auto-orders | Supplier orders and Odin's auto-calls pause. Turning this back on resumes saved schedules. Booked deliveries and visits still happen. |

The phone gear disappears when both editing and auto-orders are off. All contacts start with repeats off.

## Contact edits and repeat orders

Click the small gear beside the phone's close button. The game opens a separate window. Regular Quick Dial clicks still call the selected contact.

- Choose **Add contact** for a custom number, or select an entry to edit its name and number. Clear a nickname to use the original name again.
- Choose **Remove** to take a number off Quick Dial and cancel its repeats. The gear window lists removed game contacts under **Restore** while they're unlocked. To bring back a custom number, add it again.
- Check **Auto** beside Red Imp, Ashish, Caulson or Dale to order the biggest unlocked batch. The checkbox saves immediately. Call once for the free sample before repeats start. Auto switches from Small to Large as soon as you unlock it.
- For a fixed size, click the supplier, choose **Small batch** or **Large batch** under **Auto-order** and save. The list shows the fixed size beside the number. Checking **Auto** replaces that choice. Uncheck it to stop repeats.
- Check **Auto** beside **Odin Haraldsson** (51189) to invite him overnight whenever he's available. He visits two days later. His five-day cooldown, crackdowns and blacklist still apply.

Each run stores its own names, numbers, hidden shortcuts and schedules in the game's mod data under `better_phonebook`. Changing a number cancels its schedule. A custom number needs a game or mod handler to answer it.

Existing fixed orders keep their size. **Large batch** appears in the editor once your purchases from that supplier unlock it. A locked Large order from an older save resets to **Off** on load. The morning report shows the batch ordered or the visit booked. Blocked calls retry on a later night.

Disabling the mod stops future calls. Previously booked deliveries and visits remain in the game. The game keeps per-run settings for later use.

## Build and check

Set `PROBABLY_STOLEN_DIR` to the game directory containing the executable. Run these commands from this directory. Building installs the DLL and manifest into `Mods/BetterPhonebook/`. Use `-p:InstallMod=false` to build without installing.

```sh
dotnet build -c Release
dotnet run --project tests -c Release
```

The checks run against the installed DLL and game assemblies in a separate process. They create disposable in-memory stores, substitute scene-dependent rendering, text lookup, logging and audio, and exercise the game's phone registry, dialogue choices, cooldowns and courier queue. They also run the game's scanner and verify patch signatures. They don't render the phone or touch player saves.

For a live check, use a copy of a save. Unlock a supplier, open Quick Dial, call once and check for one sample shipment. Open the gear and check **Auto** beside the supplier. The list should stay open. Click the name and verify that the editor shows **Auto**. Save a nickname and check that the morning report shows one order for the biggest unlocked batch when the cooldown expires. Uncheck **Auto** to stop repeats. Disable the mod and restart to verify normal Quick Dial and delivery behavior.

## License

The code and documentation use the [MIT License](LICENSE). Game artwork shown in screenshots belongs to its respective owners and is excluded from that license.

## Diagnostics

The game writes tagged `[Better Phonebook]` events and exception stacks to `%USERPROFILE%/AppData/LocalLow/Questing Goose Studio/Probably Stolen/Player.log` on Windows. The previous session is in `Player-prev.log`. Check `GameLog_*.txt` and `mod-audit.log` in the same directory for session and loader details. There is no separate native mod crash dump. Preserve the logs before another launch rotates them.
