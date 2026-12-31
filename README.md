# Who is it? - Boss AI Choice

**Pick for each boss whose AI it uses: vanilla, Calamity, Infernum or Calamity Overhaul (tModLoader, beta, unofficial).** It is for players who have several mods that change the same bosses. The add-on **Old Fights** brings back three fights that Calamity Overhaul has replaced since then.

**English** · [繁體中文](README.zh-Hant.md) · [简体中文](README.zh-Hans.md) · [日本語](README.ja.md) · [한국어](README.ko.md)

[Steam Workshop: Boss AI Choice](https://steamcommunity.com/sharedfiles/filedetails/?id=3867016605) · [Steam Workshop: Old Fights](https://steamcommunity.com/sharedfiles/filedetails/?id=3867021613) · [Report a problem](https://github.com/Yurei-ai-chan/BossAIChoice/issues) · [Change log](src/BossAIChoice/CHANGELOG.md) · [Change log of Old Fights](src/BossAIChoiceOldFights/CHANGELOG.md) · [License](LICENSE)

This repository holds both mods: "Who is it? - Boss AI Choice (Beta)" 0.5.0 and its add-on "Who is it? - Old Fights (Beta)" 0.1.0. Below they are called Boss AI Choice and Old Fights.

## What it does

- One choice for all bosses, and another one for each boss that should differ.
- The boss gets the AI, life and damage of the mod that you pick, without those of the other mods. The enemies that it calls follow the choice too.
- On **Auto** the AI is not changed. Your mods decide as they do today.
- A second page, **Boss Life**, sets how much life the bosses have.
- It works in single player and in multiplayer.

General rules of your mods stay with every choice, even with Vanilla: what Calamity does in every world, such as damage reduction and a few projectile changes, Infernum's rules for Adrenaline and dashes, and loot.

## How to use it

1. Get [Boss AI Choice](https://steamcommunity.com/sharedfiles/filedetails/?id=3867016605) from the Steam Workshop and enable it in the Mods menu.
2. Open its settings, page **Whose AI Each Boss Uses**. **All Bosses** at the top counts for every boss that has no choice of its own.
3. Turn on the modes that your choices need. See the table below.
4. Call the boss. A choice counts from the next spawn, never in the middle of a fight.

| Command | What it does |
|---|---|
| `/bossai` | Shows whose AI the bosses use now, which choices do not count and why, and which bosses have more or less life |
| `/bossai all` | The same, and names every boss, also those on Auto |

The command also works in the console of a server. In-game texts are in English and Simplified Chinese only.

## Which bosses

46 bosses: 19 of vanilla and 27 of Calamity.

- **Vanilla:** King Slime, Eye of Cthulhu, Eater of Worlds, Brain of Cthulhu, Queen Bee, Skeletron, Deerclops, Wall of Flesh, Queen Slime, the Twins, the Destroyer, Skeletron Prime, Mechdusa, Plantera, Golem, Duke Fishron, Empress of Light, Lunatic Cultist, Moon Lord.
- **Calamity:** Desert Scourge, Crabulon, the Hive Mind, the Perforators, the Slime God, Cryogen, Aquatic Scourge, Brimstone Elemental, Calamitas Clone, Leviathan and Anahita, Astrum Aureus, the Plaguebringer Goliath, Ravager, Astrum Deus, Profaned Guardians, the Dragonfolly, Providence, the Ceaseless Void, the Storm Weaver, Signus, Polterghast, the Old Duke, the Devourer of Gods, Yharon, the Exo Mechs with Draedon, Supreme Calamitas, Primordial Wyrm.

A boss that is not on the list keeps the AI that your mods give it, for example the Great Sand Shark.

## The rules

What you can pick, and what has to be on in your world:

| Choice | For which bosses | What it needs |
|---|---|---|
| Auto | All | Nothing. The AI is not changed |
| Vanilla | Vanilla bosses | No mode |
| Calamity | Vanilla bosses | Revengeance Mode or the Boss Rush |
| Calamity | Bosses of Calamity | No mode |
| Infernum | All except Mechdusa | Infernum Mode |
| Calamity Overhaul | Vanilla bosses except Mechdusa and the Empress of Light | Brutal World |
| An old fight from the add-on | Skeletron Prime, Lunatic Cultist, Empress of Light | The add-on. No mode |

- To choose freely, turn on both Infernum Mode and Brutal World.
- If the mode is off, the boss stays on Auto. `/bossai` says so.
- **Next spawn:** a boss that is already there keeps its AI. For the Exo Mechs, a new choice waits until Draedon has left too.
- **Mechdusa** only comes in "get fixed boi" worlds. While she is there, her choice counts for the Twins, the Destroyer and Skeletron Prime. When you call them on their own, each has its own choice.
- **Multiplayer:** all players need the mod. The settings of the server count for everybody. Only the host can change them, or the first player on a server without a host.

## Boss Life

The second settings page multiplies the life of bosses, from x 0.1 to x 50.

- You can set a number for each AI, or for a single boss. The number of the boss comes first, then the number of the AI that it has.
- Without a number there, Calamity's own setting Boss Health Boost Percentage counts, now also for bosses with Infernum's AI. This is the only change if you leave all settings alone, and only if you use that setting.
- The two are never multiplied together.
- A new number counts from the next spawn.
- Infernum's number also counts for bosses with Infernum's AI that are not on the list, such as the Great Sand Shark.

## Add-on: Old Fights

[Who is it? - Old Fights](https://steamcommunity.com/sharedfiles/filedetails/?id=3867021613) adds three further options to the settings of Boss AI Choice. It needs **Boss AI Choice, Calamity Overhaul and InnoVault**. The options need no mode. In multiplayer all players need it.

| Boss | Option in the settings | The fight |
|---|---|---|
| Skeletron Prime | Overhaul (old: with the Twins) | As in Calamity Overhaul until the summer of 2026. He calls the Twins to help him. In between, two huge Destroyers cross the screen while a ring of probes closes around you |
| Lunatic Cultist | Overhaul (old: clones and sacrifice) | As in Calamity Overhaul until August 2026. He hides among his clones. Hit the real one and he staggers without any defence. Hit a clone and it strikes back, and after a second mistake he may catch you. You can stop his ritual before the Phantasm Dragon comes |
| Empress of Light | Overhaul (old: cage and light bind) | As in Calamity Overhaul in August 2026. Its author switched it off before it was finished. We closed the gaps that we found, but it may still be rough. Cages of light close around you, and a sigil in the middle can catch you |

Good to know:

- The pictures and sounds come from the Calamity Overhaul that you have installed. If something is missing there, the choice says so and the boss stays on Auto.
- Skeletron Prime repairs himself completely after half of his life, so the whole fight takes about one and a half times the life that is shown. If that is too long for you, turn his life down on the page Boss Life.
- Do not call all three mechs at once. Twins that are already there when Skeletron Prime appears vanish without drops.
- The grab of the Lunatic Cultist hits three times, for 64, 64 and 84, whatever the armour is. It never kills.
- The light bind of the Empress of Light hits four times. It never kills. **With two old Empresses at once, the other one can kill you while one holds you.**
- By day, every other hit of the Empress of Light kills, as in the game.
- Whoever joins during the death scene of Skeletron Prime sees it up to about 0.4 seconds late. The scene does no damage.
- All of them drop what they drop in your world anyway. The old drops are not back.

The fights are by HoCha113 and the Calamity Overhaul team, MIT License ([source](https://github.com/HoCha113/CalamityOverhaul)). This add-on is not made by them. Please do not report its bugs to them.

## Tested versions

| Mod | Version |
|---|---|
| Calamity Mod | 2.2.4 |
| Infernum Mode | 2.0.1.35 |
| Calamity Overhaul | 0.9209 |
| Wrath of the Gods (NoxusBoss) | 1.2.31 |
| Call of Void (CalamityEntropy) | 4.3 |
| Hunt of the Old God (CalamityHunt) | 1.2.4, some tests with 1.2.3 |
| Catalyst (CatalystMod) | 1.1.8 |
| Hypnos (HypnosMod) | 1.0.6 |
| CalValEX | 11.4.2 |
| InnoVault | 1.9.107 |
| Luminance | 1.0.14 |

After an update of one of these mods the result may differ. If Boss AI Choice cannot control a changed mod, it changes nothing there, and `/bossai` says so.

## Known limits of the beta

- **Everything was tested automatically with a test mod. No person has fought a boss from start to end yet.** The test mod lowered the life of the bosses in steps, so its fights were much shorter than real ones.
- **Multiplayer** was tested with one dedicated server and two players on one Windows PC. **Not tested:** three or more players, the real internet.
- **Back up your worlds and characters.**
- Most tests in special worlds ran with an earlier build of 0.5.0. After the last fix, only the bosses that it changes and the old Empress of Light were tested again.
- Infernum turns its own mode off in Master, "for the worthy", "get fixed boi" and legendary worlds. There you cannot pick Infernum.
- Skeletron in multiplayer: Calamity has no AI of its own for him there. With Calamity he fights with the vanilla one, but with Calamity's life and damage.
- The Old Duke: the story of Calamity Overhaul comes first. As long as it goes on, he may talk or leave instead of fighting.
- The Ceaseless Void, the Storm Weaver and Signus also wait in the world with Infernum's AI. One that is only waiting leaves when you change to Calamity. For Signus this can use up the only meeting in the Profaned Garden of that world.
- Entropy Mode of Call of Void adds its own changes to some bosses, whatever you pick.

Every boss, all known problems, what also happens without this mod, and the test results are in [docs/BOSSES.zh-Hant.md](docs/BOSSES.zh-Hant.md) (Traditional Chinese only).

## Something is wrong?

[Open an issue](https://github.com/Yurei-ai-chan/BossAIChoice/issues) in any of the five languages, and tell us:

1. The output of `/bossai all`.
2. Which boss, and what you picked for it.
3. Which modes were on, and the difficulty of the world.
4. The versions of Boss AI Choice, Old Fights, Calamity, Infernum and Calamity Overhaul.
5. Single player or multiplayer.
6. What happened, and what you expected.
7. `client.log` from the `tModLoader-Logs` folder. **Remove your user name and all IP addresses first.** The game overwrites the file at the next start, so copy it before that.

Please do not report problems to the authors of the other mods while this one is on.

## Build it yourself

You need tModLoader and the .NET 8 SDK. Set the environment variable `TModLoaderDir` to the tModLoader folder, or put a `TModLoaderDir` property into a file `local.props` next to `Directory.Build.props`. Then run:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1 -Mods BossAIChoice,BossAIChoiceOldFights
```

The packages end up in `dist`. Old Fights needs Boss AI Choice to be built first, as in this command. It also needs InnoVault from the Steam Workshop. If InnoVault is not in the usual Workshop folder, set `InnoVaultDir` in `local.props`.

## License

[MIT](LICENSE). The add-on contains code and five shaders of Calamity Overhaul, also under the MIT License: [LICENSE-CalamityOverhaul.txt](src/BossAIChoiceOldFights/LICENSE-CalamityOverhaul.txt).

Boss AI Choice and Old Fights are not made or endorsed by Re-Logic, the tModLoader team or the authors of the mods named here.
