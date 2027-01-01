# KY-66 mk.4 Sawfly

A single-seat attack helicopter for **Nuclear Option**: chunky hull, four thick legs, a pilot under glass, and a gun that swings down from under the tail when you call for it. The younger sister of KY-66 mk.2 Threadwaist.

![KY-66 mk.4 Sawfly](media/hero.jpg)

<p align="center">
  <a href="https://buymeacoffee.com/napalmigel"><img src="https://cdn.buymeacoffee.com/buttons/v2/default-yellow.png" alt="Buy me a coffee" height="60"></a><br>
  <b>Do you like flying her?</b> This mod is free and stays free, with everything in it. If you want to support it, buy me a coffee.
</p>

**Pre-release, and an unofficial community mod** ([notice](#unofficial-mod)). Made for game version 0.35.4. Multiplayer is **not tested yet**; host and players all need the mod, see [below](#multiplayer).

## What you get

- In the game: **KY-66 mk.4 Sawfly**, short KY-66-4. Her files, folders and this address keep her project name, Project_66 mk.4
- Rank 1, price 31M, crew of one
- **The sting gun:** an armoured pod under the tail. Choose it as your weapon with the wheels up and more than 6.5 m of air below, and it swings forward under the belly. Choose something else and it folds away. Pick the gun before the flight: 57 mm autocannon with 230 rounds, or a 30 mm rotary cannon with 320. It fires only when you pull the trigger, and it has its price: while the pod hangs out she is slower, less steady and harder to fly. Less so than her sister, because her pod is smaller
- **The ball under the chin:** a 40 kW laser that burns missiles flying at you, also radar missiles that have lost their lock and still come on, and a small 20 mm gun with 300 rounds that fires at any enemy in reach. Both work by themselves while "engage at will" is on, and the laser goes first. Good help, not a shield: several missiles from close range still get through
- **Wings that turn:** they pitch on their round roots, up to 15 degrees up and 5 down, with everything that hangs on them. At speed a helicopter flies nose down, and rockets on fixed wings hit the ground far too short. Hers stay level, and with a target chosen they aim at it in height. In our test flights at about 260 to 350 km/h, the game's own Lynchpin rockets fired in level flight at a truck came down 15 to 27 m from it; with the wings held still, 540 to 870 m
- Her own flight model. No tail rotor: air jets at the end of the boom hold the nose. In our test flights 341 km/h level with the pod folded, 297 with it out
- **Two styles of engine cowl,** chosen in the loadout. They only change her looks
- A cockpit of her own under a glass canopy: four live screens, damage display, warning lamps, readable switches, and monitors that start up with her maker's sign
- Seven paint schemes: Old Greys, three in the style of the game, three after real camouflage
- Four folding legs with doors, 72 flares, a built-in radar jammer, damage and break-up in the style of the game

![The sting gun, swung out](media/sting.jpg)

![The seven paint schemes](media/paints.jpg)

**Paint your own livery:** the [paint kit](https://github.com/napalmigel/project-66-mk4/releases/download/v0.3.0/mk4_paint_kit.zip) is her paint sheet as a layered picture for Krita, GIMP or any program that opens PNG: every piece named, arrows to the nose, panel lines on a layer of their own, and a short how-to. Not tried by us yet: the last step, making the picture a livery in the game makers' Unity project.

![Both engine cowls](media/cowls.jpg)

| Place | Choice |
|---|---|
| Sting gun | 57 mm x230, 30 mm rotary x320 |
| Chin | 20 mm x300 and 40 kW laser |
| Inner pylons | AGM-48 x4, AT-145 x4, ATP-1 x6, AGM-68, Kingpin x4, IRM-S1 x3 |
| Outer pylons | Lynchpin x21 or x7, Kingpin x4, AGM-48 x2, Eyeball x2, IRM-S1 x3 |
| Wingtips | IRM-S1 x2, jammer pod, Eyeball x2 |

![Weapons](media/weapons.jpg)

![In the cockpit](media/cockpit.jpg)

![From behind](media/rear.jpg)

**More weapons:** if you also have [Kuznia Arsenal](https://github.com/HoneyCEP/kuznia-arsenal) by HoneySelect, fifteen of its stores can hang on her pylons. It is optional and not included here.

**Her sister:** [KY-66 mk.2 Threadwaist](https://github.com/napalmigel/project-66-mk2) is an old hull without windows, with a bigger gun pod and rank 2. She is a mod of her own; you can have both installed at the same time.

## Background

Project_66 mk.4 was Tashio Heavy Works' answer to slow mk.2 depot rebuilds and cockpit fatigue on six-hour maritime patrols once the conversion pool of 1990s hulls ran out. After an uncrewed datalink mk.3 crashed into harbour mud during 2045 crane-jamming trials and retired that mark number, Tashio used its new hull jigs in 2051 to build a chunkier single-seat gunship from scratch.

With laminated glass now made at home, the mk.4 returned to a longer, slimmer nose and a bulged glass canopy while mounting four equal landing legs straight onto the hull. After a decade of coastal patrols in the mk.2, pilots insisted on keeping two features: an air jet at the tail instead of a tail rotor, and the swinging ventral sting gun, scaled down to three quarters of the mk.2 pod's size with lighter weight and fewer rounds. To cope with turbine delivery shortages, Tashio built a common engine deck accepting two different cowls without altering the hull. Crews nicknamed it the **Sawfly**. In service it is the `KY-66 mk.4`. Pilots call it a **Dihbird**, like its sister: smaller pod, same reason.

**The full story** of both sisters, their yard and the conflict they flew in: [LORE.md](LORE.md).

Her maker, the islands and the conflict are invented. So are the names on the hull.

## Install

**You need:** Nuclear Option 0.35.4, BepInEx 5 and [Blueprinter](https://github.com/nikkorap/NOBlueprinter-Releases) 2.2.2 or newer.

1. Close the game.
2. Download `Project_66_mk4.zip` from Releases.
3. Unpack it into `BepInEx/plugins/Project_66_mk4/`. Keep the `.nobp` and the `.dll` together.

**Updating:** unpack and replace. Never keep two versions of the `.nobp`: Blueprinter then loads neither of them, nor any other mod that needs it.

## Multiplayer

Not tested yet. This is how it is meant to work:

- Host and players need the same mods in the same versions. Otherwise the game says "Incorrect version" and won't let you join.
- The host decides about two features, and everybody needs the same settings to join. They are in `BepInEx/config/project66.rules.cfg`; restart the game after a change:
  - `LaserHelp` under `Laser`: the chin laser also hears missiles that set off no warning, and those that have lost their lock but still fly on towards you. On by default.
  - `Enabled` under `Weapons of other packs`: weapons of Kuznia Arsenal on her pylons, if that pack is installed. On by default.
- The two weapons under the chin fire by themselves, as turrets do in the game. "Turret Control" silences them.

## Known limits

- In multiplayer the wings aim at a target only for the host. For everybody else they point where the helicopter flies.
- The laser looks only 8 degrees up from her nose. At full speed the nose is lower than that: slow down or pull up when a missile comes from ahead. It doesn't reach steeply below her either, more than about 55 degrees down.
- The laser should stay off her own nose at steep angles. That is calculated, nobody has watched it in the game yet: if you see sparks there, tell us.
- Multiplayer has not been tested.
- Ship hangars offer her, but nobody has started from a ship yet. The same goes for computer pilots flying her.
- No simpler model for the distance yet: many of them at once will cost frames.
- With full tanks, the heaviest stores of Kuznia Arsenal and jammer pods on the wingtips she is up to 240 kg over her weight limit. The hangar page warns you; she still flies.

Found a problem? Open an issue and add your `BepInEx/LogOutput.log`.

## How it was made

- **AI-assisted.** The model, textures, code and builds were made with substantial help from an AI agent (Claude), directed and flown by Napalmigel. Her background story was written with a second one (Gemini).
- Hull, guns, cockpit and all textures in the mod were made for it.
- Sounds, effects, missiles, rocket pods and other stock parts are the game's own. They are linked through Blueprinter and are not included as files. Some settings and prefabs are edited copies of the game's, made with Blueprinter.
- `Project66Rules.dll` is a small helper, the same for both sisters. Its full source is in [`src`](src).

## Credits

- Napalmigel: idea, design direction, testing
- GryphusOne (`to_hell_and_back_`): her new name
- HoneySelect: the modding kit and know-how this was built with, and [Kuznia Arsenal](https://github.com/HoneyCEP/kuznia-arsenal)
- nikkorap: [Blueprinter](https://github.com/nikkorap/NOBlueprinter-Releases)
- Shockfront Studios: Nuclear Option

Terms of use: [LICENSE.md](LICENSE.md).

## Unofficial mod

This project is an unofficial community modification and is not affiliated with, sponsored by, or endorsed by Shockfront Studios Pty Ltd. Original Nuclear Option assets, vehicle designs, audio, and code are Copyright Shockfront Studios Pty Ltd 2026. All rights reserved. Nuclear Option, the Nuclear Option logo, Shockfront Studios, the Shockfront Studios logo, and all associated logos, illustrations, images, names, vehicles, aircraft, locations, weapons, characters, and the distinctive likeness thereof, are either ® or ™, and/or © Shockfront Studios Pty Ltd, variably registered around the world. Developed and published by Shockfront Studios Pty Ltd. All other trademarks, logos, and copyrights are property of their respective owners.
