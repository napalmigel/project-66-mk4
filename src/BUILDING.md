# Building Project66Rules.dll

One file, `Project66Rules.cs`, compiled as a C# library.

References from `Nuclear Option/NuclearOption_Data/Managed`: `mscorlib`, `netstandard`, `System`, `System.Core`, `Assembly-CSharp`, `UnityEngine` and its modules, `UnityEngine.UI`, `Unity.TextMeshPro`, `Mirage`.

References from `BepInEx/core`: `BepInEx`, `0Harmony`.

What it does, only on Project_66 aircraft:

1. swings the sting gun out and in
2. keeps the balance of the hull where the flight model wants it
3. offers the stores of Kuznia Arsenal, if that pack is installed
4. switches the gun between 57 mm and the 30 mm rotary cannon
5. turns the ball under the chin and tells the laser about incoming missiles
6. shows her own front view on the weapon screen
7. lets the sting gun fire only on the trigger, and the laser by itself only at missiles that fly at her. Computer pilots keep the game's own rules
8. slows and shakes her while the pod hangs out
9. moves the doors over her four legs
10. shows the engine cowls chosen in the loadout
11. adds its version and settings to the game's version number, so that nobody joins a host who hasn't got it or has set it differently

The same file serves her sister Project_66 mk.2. Parts marked mk.2 do nothing here.
