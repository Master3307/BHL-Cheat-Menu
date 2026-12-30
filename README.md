<h1 align="center">BHL Cheat Menu</h1>

<p align="center">A window full of cheats for <a href="https://store.steampowered.com/app/1122490">Battleheart Legacy</a>.</p>

<p align="center">
  <img src="screenshots/fight.png" alt="The cheats for fights" width="600">
</p>

<h2>👀・What it does</h2>

Press <kbd>F11</kbd>. The switches are off until you turn them on, and off again when you quit the game. What you give yourself stays in your save.

| | Switches | Gifts |
| :--- | :--- | :--- |
| **Fight** | Cannot be hurt, one hit kills, always critical hits, no cooldowns, endless potions, nobody notices you | Full health, defeat all enemies |
| **Hero** | No requirements, fast walking, quick healing, more experience, more gold | Levels, stat points, take back stat points, learn all skills |
| **World** | No ambushes | Gold, one of every item, new goods in shops, show the whole map |

<h2>⚙️・Settings</h2>

Change them in [BHL Mod Manager](https://github.com/Master3307/BHL-Mod-Manager), or in the file of this mod in `BepInEx/config`.

| Setting | At first | |
| :--- | :---: | :--- |
| Key | F11 | Opens and closes the cheat menu. |
| Gold per click | 1000 | How much one click gives. |
| Stat points per click | 5 | How many one click gives. |
| Walking speed | 1.6 | How much faster you walk with fast walking on. |
| Health per second | 25 | How fast you heal with quick healing on. |
| Times experience | 3 | How much more experience you get with more experience on. |
| Times gold | 3 | How much more gold you get with more gold on. |

<h2>📦・Install</h2>

**The easy way:** `Battleheart-Legacy-Mods.zip` from [the mod manager's releases](https://github.com/Master3307/BHL-Mod-Manager/releases) has an installer for Windows, Linux and Steam Deck, with this mod and all others from the family.

**By hand:** with [BepInEx 5](https://github.com/BepInEx/BepInEx/releases) (32-bit, `win_x86`) in the game folder, put `BHLCheatMenu.dll` and `BHLLibrary.dll` from [BHL Library](https://github.com/Master3307/BHL-Library) into `BepInEx/plugins`.

To remove the mod, use the mod manager or delete the file. Your saves keep working.

<h2>🧩・More</h2>

- **[All mods](https://github.com/Master3307/BHL-Mod-List)**: every mod for the game, with pictures of what they do
- **[Mod Manager](https://github.com/Master3307/BHL-Mod-Manager)**: install, update and set up mods inside the game
- **[Library](https://github.com/Master3307/BHL-Library)**: the shared engine behind the mods
- **[Modding guide](https://bhl-modding-guide.master3307.org)**: play with mods or make your own, step by step

<h2>🔨・Build</h2>

With the [.NET SDK](https://dotnet.microsoft.com/download) installed, and the folder of [BHL Library](https://github.com/Master3307/BHL-Library) next to this one:

```sh
dotnet build -c Release
```

You find the mod in `bin/Release/net35`.

<h2>❕・Credits</h2>

Battleheart Legacy is made by Mika Mobile. This is a fan mod, not made or supported by them, and it contains no game files. The mod is vibecoded with [Claude AI](https://claude.com/claude-code) and released under the [MIT License](LICENSE).
