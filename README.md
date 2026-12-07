# Professor Class for For The King

A [BepInEx](https://github.com/BepInEx/BepInEx) mod for **For The King** (2018, IronOak Games). It does not work with For The King II.

The game files contain a finished but unreleased class, the **Professor**, with its own 3D model, portrait, stats and starting gear. The developers switched it off. This mod turns it back on and completes it.

> *A staple of every town in Fahrul, the Professor is the one folk turn to when a lantern won't light, a wound won't close or a field won't grow. Years in the lecture hall spent studying the arts of basic and useful magic, and teaching them to anyone willing to learn, have made the Professor both intelligent AND talented: a mind for theory and a hand for practice.*

## The class

| STR | INT | AWA | TAL | SPD | VIT | Focus | Gold |
|---|---|---|---|---|---|---|---|
| 46 | 78 | 55 | 76 | 66 | 44 | 4 | 3 |

**Starting gear:** Old Sceptre, Scroll of Identify, Scroll of Vision. The stats and gear are the developers' originals.

**Skills**
- **Passive Skill: Discipline** (built into the game): on a critical or killing blow, makes a special attack when an ally is out of focus.
- **Passive Skill: Advise** (new): adds a chance to change party members' perfect attacks into critical attacks.
  - It triggers when an ally's attack is perfect (every roll successful) and can deal damage. Healing, buff and harmless abilities don't count.
  - The chance is 8%. When it triggers, the Professor plays an ability animation and "ADVISE!" pops up.

**Skins:** Female, Undead, Cat, Demon and Goblin use the Professor's own model. Male and Fish use the Scholar's model, since the Professor has none.

## Install

1. Install BepInEx 5 for For The King: [BepInExPack_ForTheKing](https://thunderstore.io/c/for-the-king/p/BepInEx/BepInExPack_ForTheKing/). Extract it into the game folder, next to `FTK.exe`.
2. Download `ProfessorClass-1.0.zip` from [Releases](../../releases) and extract it into the game folder. That puts the DLL at `BepInEx\plugins\ProfessorMod\ProfessorMod.dll`.
3. Start the game. The Professor appears on the character screen.

**Multiplayer:** every player needs the mod.

**Running a separate copy of the game:** if your copy isn't in Steam's normal install folder, put a file named `steam_appid.txt` containing `527230` next to `FTK.exe`. Otherwise Steam relaunches the normal install, without mods.

## Settings

`BepInEx\config\ftkmods.professor.cfg` is created on first launch.

| Setting | Default | What it does |
|---|---|---|
| `Advise.Chance` | `0.08` | Chance from 0 to 1 that Advise triggers on a qualifying attack. |
| `Advise.TriggerOnOwnAttacks` | `false` | Lets Advise also trigger on the Professor's own attacks. |
| `Advise.AnimationFrom` | `Discipline` | Which existing skill's animation, effect and sound Advise plays. Also: `CalledShot`, `Justice`, `Inspire`, `Encourage`. |

Each Advise check is written to `BepInEx\LogOutput.log`.

## Building from source

You need Windows and a For The King install with BepInEx. No .NET SDK is needed: the script uses the C# compiler that ships with Windows.

```powershell
.\build.ps1 -GamePath "C:\Program Files (x86)\Steam\steamapps\common\For The King"
```

The DLL goes to `bin\` and is copied into the game's `BepInEx\plugins\ProfessorMod\`. Add `-NoInstall` to skip the copy.

## How it works

The mod uses Harmony patches, applied at runtime. It doesn't change any game files.
- It switches on the Professor's release flags in the class table, adds Discipline, and fills the empty Male and Fish skin slots with the Scholar's.
- It replaces the class menu's description text, and adds Advise to the skill lists and tooltips.
- It rolls Advise in `SlotControl.CalculateAttack`, after the dice are known and before damage is worked out. That code runs only on the attacker's machine, so each attack gets exactly one roll.
- The "ADVISE!" text goes out over the game's existing combat-text network message. Each player's game then plays the animation.

## License

MIT. See [LICENSE](LICENSE). For The King and its assets belong to IronOak Games and Curve Games. This repository contains no game files.
