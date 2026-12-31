# Change log

Newest first.

## 0.1.0 (beta), first public version

- New: the old fight of Skeletron Prime from Calamity Overhaul (commit 6e4c39c766), with the Twins as helpers, the two huge Destroyers and the ring of probes, as a further choice in Boss AI Choice.
- New: the old fight of the Lunatic Cultist from Calamity Overhaul (commit b1e67bdfad), with the real one among his clones, the grab, the ritual that can be stopped, and the cataclysm. Four of its shaders are in this mod, because the installed Calamity Overhaul does not have them any more or has changed them.
- New: the old fight of the Empress of Light from Calamity Overhaul (commit 0d48d1651f), which its author never finished: rings, lances, blades, cages, the light bind and the overdrive. Closed gaps: players who join see and hit her, all players see the same movements, a change between day and night no longer skips or repeats a volley, the light bind lets go in every case, also when something else moves the player far away, and the Terraprisma does not drop any more when the night has come before her death. New is also her life in Brutal World. One of its shaders is in this mod, because the installed Calamity Overhaul has changed it.
- Different from the old fight on purpose: the grab of the Lunatic Cultist hurts the player three times, as it was meant to. The old code made the player immune just before, so the hits never came. Three hits of 64, 64 and 84, whatever the armour is, also when another mod raises or lowers every hit; never deadly.
- Also different, in multiplayer: the other players see whoever the Lunatic Cultist holds in the seal, and not on the ground below it. He and his clones are drawn where they are after they blink, and do not glide there for a second.
- Also different, in multiplayer: when the player whom the Lunatic Cultist is after leaves the server, he goes on with somebody else who is alive. The old code still took them for present, and he left. The Twins whom Skeletron Prime calls look for somebody else, too.
- Different from the old fight on purpose: the Empress of Light gets the life of the world's difficulty, and her dash hurts at night too. The old code set her damage to 0 while the game was still making her. The game then left her life as in a classic world and remembered 0 as her damage.
- Different from the old fight on purpose: the light bind of the Empress of Light is never deadly. No other mod can raise its four hits, and poison and the like leave one life to whoever is held, until the camera is back. Another enemy can still kill them. It is only for them: a team mate with the Paladin's Shield does not take a share.
- Fixed: for a player who joined while the saw or the vice of Skeletron Prime was attacking, that arm could be missing for some seconds.
