// Helper plugin of Project_66 (mk.2, mk.4, mk.1). It only touches aircraft whose jsonKey is ours, and does thirteen things:
// 1. the stinger: the abdomen swings out when its gun is the chosen weapon, the wheels are up and there is room under it. It folds back when another weapon is chosen, and before she lands.
//    The swing itself is the game's own part for folding wings (FoldingWing, stock on a drone); this file only tells it which way.
//    While it isn't fully out, the gun lies straight and its safety is on. The game's own stowing (Turret.StowForward) can't do that for us:
//    it only knows turrets that stand upright, and would turn a rolling one (AlignmentType.forward) sideways. So this file straightens the gun itself.
// 2. the balance: the game moves the balance of the main hull to the middle of its collision shape; this puts ours back.
// 3. weapons of other packs: where one is installed, those of its weapons that we have measured on our pylons are offered there (aircraft/weapons/guests.py).
//    Kuznia Arsenal, agreed with its author HoneySelect on 26 December 2026: only names here, nothing of theirs is in our mod.
// 4. the calibre: the gun in the stinger is part of the hull and set up as 57 mm. If the 76 mm is on the load list, its settings are copied over from a switched-off twin (gun76) before the game makes its weapon slots.
// 5. the mount under the chin: laser and 20 mm each aim for themselves (the game's turrets, invisible); this turns the ball one sees to the one that has the word: the laser as soon as a missile flies at her,
//    else the one in the pilot's hand, else the gun with its own target. The gun is silent while the ball looks elsewhere. The laser hears of every missile that flies at her within 6 km and in sight, four times a second: the white eye sees those, too, that set off no warning,
//    and those that have lost their lock and fly on towards her: a radar missile then has no target any more in the game's books, and the game never shoots at such.
// 6. the weapon screen in the cockpit shows her own front view and our names for the pylons.
// 7. mk.4: the doors over her four folded legs. The game would leave them open while the wheels are down; here they are open only while a leg moves.
// 8. mk.4: the engine cowls. A slot of the load list without a weapon; whichever style is on the list is shown.
// 9. who may shoot without the trigger. The game lets every turret that isn't in hand fire at whatever it sees. On ours, with a human pilot:
//    the stinger never by itself; the laser only at missiles that fly at her. The 20 mm goes on firing at will. AI pilots leave the shooting to their turrets, so with them nothing changes.
// 10. the pod in the wind: while it hangs out she is slower, less steady and harder to fly, mk.4 with her smaller pod less so. Folded, nothing changes.
// 11. fair play in multiplayer: this file writes its own version and its two settings behind the game's version, as Blueprinter does with its mods. The game lets nobody join a host whose version reads differently,
//    so it only works where the host runs it, too, with the same settings. Asked for by the rules of the NOMM list. If the version can't be marked, this file does nothing at all.
// 12. mk.4: the monitors start up with her maker's text and sign, drawn by this file, instead of the Chicane's.
// 13. the wings turn on their round roots, 15 degrees up and 5 down: rockets and gun pods go on pointing ahead while the nose hangs down at speed, and at a chosen target within these degrees (as a guest in multiplayer only ahead). The aiming cross follows them. Flight itself doesn't change.
// Without this file the aircraft still flies: the abdomen stays folded, the gun looks backwards, the wings stand still, and the stinger fires at will.
// Written against game 0.35.4 and flown there. Not tried in multiplayer.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using BepInEx;
using HarmonyLib;
using UnityEngine;

[BepInDependency("com.nikkorap.blueprinter", BepInDependency.DependencyFlags.SoftDependency)]      // after it: it notes the game's version when it starts, and that must be the plain one
[BepInPlugin("project66.rules", "Project_66 Rules", "0.1.6")]
public class Project66Rules : BaseUnityPlugin
{
    public const string KeyMk2 = "Project_66_mk.2";   // jsonKey of Project_66_mk.2
    public const string KeyMk4 = "Project_66_mk.4";   // jsonKey of Project_66_mk.4
    public const string KeyMk1 = "Project_66_mk.1";   // jsonKey of Project_66_mk.1

    // metres of air under the wheels. The muzzle reaches 4.6 m below them on its way, and folding takes 2.8 s
    const float OutAbove = 9f, InBelow = 7f, OutAbove4 = 6.5f, InBelow4 = 4.8f;      // mk.4's smaller pod reaches 2.8 m below the wheels
    const float SwingsPerSecond = 36f / 110f;          // SWING_RATE / SWING in aircraft/flight/flight_numbers.py

    const float KeepOut = 1.2f;                        // seconds it stays out after another weapon was chosen: stepping through the weapons doesn't make it flap
    const float RollBack = 90f, BendBack = 60f;        // degrees a second, as the turret itself

    class State { public bool Out; public float Chosen = -99f; public Gunner[] Guns; public bool Told, Looked; public Transform RamA, RamB; public Transform Yaw, Pitch, Spin, Barrel; public Turret Laser, Gun; public Gun Small; public float Fed, Sought = -9f, Y, P; public int Tries; public Door[] Doors; public Wing[] Wings; public float WingAt, WingTo, WingLook = -9f; }
    class Wing { public Transform T; public Quaternion Rest; public UnitPart Of; }
    class Door { public Transform Leaf; public Quaternion Shut, Wide; public LandingGear Leg; public float Open; }
    class Gunner { public Turret T; public Transform Bend; public bool Stowed; public float Roll, Angle; }     // angles still to be taken back
    static readonly AccessTools.FieldRef<Turret, float> rollOf = AccessTools.FieldRefAccess<Turret, float>("traverseAngle"), bendOf = AccessTools.FieldRefAccess<Turret, float>("elevationAngle");
    static readonly AccessTools.FieldRef<Turret, Transform> jointOf = AccessTools.FieldRefAccess<Turret, Transform>("elevationTransform");
    static readonly ConditionalWeakTable<Aircraft, State> states = new ConditionalWeakTable<Aircraft, State>();
    static BepInEx.Logging.ManualLogSource log;
    static bool helps; static string mark = "";      // read once at the start: a setting that changes while the game runs would no longer be what the version says

    void Awake()
    {
        log = Logger; var h = new Harmony("project66.rules");
        guests = Config.Bind("Weapons of other packs", "Enabled", true, "Offer weapons of other installed packs on Project_66. In multiplayer everybody needs the same setting.");
        helps = Config.Bind("Laser", "LaserHelp", true, "The chin laser is told of every missile that flies at the aircraft, also of those that set off no warning or have lost their lock. Off: it only takes what the game itself shows it. In multiplayer everybody needs the same setting as the host.").Value; offers = guests.Value;
        // the mark comes first: without it nobody could tell in multiplayer who has this file, so then it does nothing at all. Kept short: with Blueprinter's part and no aircraft the whole text stays under 64 letters, which is all Steam takes from a server.
        // The two last digits are the settings: laser help, weapons of other packs
        mark = $"_p66r{Info.Metadata.Version}-{(helps ? 1 : 0)}{(offers ? 1 : 0)}"; string plain = Application.version, now = plain;
        try { h.Patch(AccessTools.PropertyGetter(typeof(Application), nameof(Application.version)), null, new HarmonyMethod(typeof(Project66Rules), nameof(Version))); now = Application.version; if (now == plain) throw new Exception("it still reads " + plain); log.LogInfo("active: the game's version now reads " + now); }          // not "contains the mark": Blueprinter turns a text of more than 100 letters into a short number, ours included
        catch (Exception e) { log.LogError("the game's version could not be marked, so this plugin stays off: " + e.Message); helps = offers = false; try { h.UnpatchSelf(); } catch (Exception q) { log.LogError(q.Message); } return; }
        Do(h, typeof(FoldingWing), "FixedUpdate", nameof(Swing), null);
        Do(h, typeof(Aircraft), "SetComplexPhysics", null, nameof(Balance));
        Do(h, typeof(Hardpoint), "SpawnMount", nameof(Calibre), null);
        Do(h, typeof(Gun), "Fire", nameof(MayFire), null);
        Do(h, typeof(Turret), "ChooseTarget", nameof(MayChoose), null, nameof(Chosen_));
        Do(h, typeof(Missile), "InterceptPriority", null, nameof(Worth)); Do(h, typeof(CombatAI), "InterceptViability", null, nameof(Same));
        Do(h, typeof(Turret), "SetManual", nameof(HandOver), null);
        Do(h, typeof(Turret), "SetTarget", nameof(MayTake), null);
        Do(h, typeof(TacScreen), "Initialize", null, nameof(Screens));
        Do(h, typeof(HUDBoresightState), "UpdateWeaponDisplay", nameof(Cross), null); Arc(h, typeof(HUDLaserGuidedState));
        foreach (var n in new[] { "Boresight", "LaserGuided" }) { var t = AccessTools.TypeByName("NuclearOption.PhysicalHUD.PhysicalHUD" + n + "State"); if (t == null) log.LogWarning("the game has changed: no 3D display for " + n); else if (n[0] == 'B') Do(h, t, "UpdateWeaponDisplay", nameof(Cross), null); else Arc(h, t); }
        Do(h, typeof(Aircraft), "FixedUpdate", null, nameof(EveryStep));
        Do(h, typeof(HardpointSet), "SpawnMounts", null, nameof(CowlOn));
        Do(h, typeof(HardpointSet), "RemoveMounts", null, nameof(CowlOff));
        // packs come in at different moments: look again whenever a scene is loaded, always before anybody can choose weapons
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => { try { if (offers) Offer(); } catch (Exception e) { log.LogWarning("weapons of other packs: " + e.Message); } };
    }

    // ---- 57 or 76 mm
    // mk.2 carries 57 or 76 mm, mk.4 57 or 30 mm rotary: the second gun's settings wait on a switched-off node beside the first
    static readonly string[] Twins = { "gun76", "gun30" }; static bool Second(string key) => key != null && (key == "P66_sting76_80" || key.StartsWith("P66m4_sting30"));
    static readonly string[] Growl = { "fireSustained", "fireEnd", "modifyPitch", "startPitchMultiplier", "pitchClimbRate", "spinRate" };      // what a rotary gun has beyond that
    static readonly string[] Settings = { "guidedProjectile", "fireSounds", "fireStart", "tracerColor", "tracerSize", "tracerRatio", "bulletSelfDestruct", "bulletSpread", "proximityTimer", "impactEffectGround", "impactEffectConcrete", "impactEffectArmor", "impactEffectWater", "selfDestructEffect", "fireRate", "magazineCapacity", "volume", "pitch", "pitchVariation", "recoilImpulse", "recoilTravel", "recoilRate", "recoilReturnRate" };
    class Bore { public object[] Own; public bool Big; }
    static readonly ConditionalWeakTable<Gun, Bore> bores = new ConditionalWeakTable<Gun, Bore>();
    static System.Reflection.FieldInfo Field(string n) => AccessTools.Field(typeof(Gun), n);

    // runs before the game hangs a load on one place. It must come first: the game makes the turret's weapon slot from the gun's data sheet before it looks at the load,
    // so a gun that is still 57 mm at that moment gets a slot of its own beside the 76 mm (seen in flight, 26 December)
    static void Calibre(Hardpoint __instance, Aircraft aircraft, NuclearOption.SavedMission.Loadout.Mount mount)
    {
        try
        {
            var m = mount.WeaponMount; if (m == null || m.info == null || !Ours(aircraft) || __instance.BuiltInWeapons == null) return;
            foreach (var w in __instance.BuiltInWeapons)
            {
                var gun = w as Gun; if (gun == null) continue; var node = Twins.Select(n => gun.transform.Find(n)).FirstOrDefault(n => n != null); var twin = node == null ? null : node.GetComponent<Gun>(); if (twin == null) continue; var all = node.name == "gun30" ? Settings.Concat(Growl).ToArray() : Settings;
                var b = bores.GetOrCreateValue(gun); if (b.Own == null) b.Own = all.Select(n => Field(n).GetValue(gun)).ToArray();
                bool big = Second(m.jsonKey); if (big != b.Big) log.LogInfo("the stinger now carries " + m.mountName); b.Big = big; gun.info = m.info;
                for (int i = 0; i < all.Length; i++) Field(all[i]).SetValue(gun, big ? Field(all[i]).GetValue(twin) : b.Own[i]);
                if (all.Length > Settings.Length) Voices(gun, big);
                Field("fireInterval").SetValue(gun, 60f / (float)Field("fireRate").GetValue(gun)); Field("muzzleVelocity").SetValue(gun, m.info.muzzleVelocity);
                AccessTools.Property(typeof(Gun), "ImpactEffectsPrefabs").SetValue(gun, new[] { "impactEffectGround", "impactEffectConcrete", "impactEffectArmor", "impactEffectWater", "selfDestructEffect" }.Select(n => (GameObject)Field(n).GetValue(gun)).ToArray(), null);
                foreach (var t in gun.GetComponentsInChildren<Transform>(true)) { if (t.name == "m_barrel" || t.name == "p66_barrels57") t.gameObject.SetActive(!big); else if (t.name == "m_barrel76" || t.name == "p66_barrels30") t.gameObject.SetActive(big); }
            }
            // the turret noted the data sheet when it was made
            if (__instance.BuiltInTurrets != null) foreach (var t in __instance.BuiltInTurrets) if (t != null && t.GetWeaponStations() != null) foreach (var st in t.GetWeaponStations()) if (st != null) st.WeaponInfo = m.info;
        }
        catch (Exception e) { log.LogWarning("calibre: " + e.Message); }
    }

    // the game tells a rotary gun from a slow one by its sound sources: with one it plays a bang for every shot, with two a long growl on the second. So the 57 mm gets one and the 30 mm two
    static void Voices(Gun gun, bool rotary)
    {
        var so = gun.GetComponents<AudioSource>(); if (so.Length == 0) return;
        if (rotary && so.Length < 2) { var n = gun.gameObject.AddComponent<AudioSource>(); var f = so[0]; n.outputAudioMixerGroup = f.outputAudioMixerGroup; n.spatialBlend = f.spatialBlend; n.minDistance = f.minDistance; n.maxDistance = f.maxDistance; n.rolloffMode = f.rolloffMode; n.dopplerLevel = f.dopplerLevel; n.spread = f.spread; n.priority = f.priority; n.playOnAwake = false; n.volume = f.volume; so = gun.GetComponents<AudioSource>(); }
        if (rotary) { so[1].clip = (AudioClip)Field("fireSustained").GetValue(gun); so[1].loop = true; float p = (float)Field("pitch").GetValue(gun) * ((bool)Field("modifyPitch").GetValue(gun) ? (float)Field("startPitchMultiplier").GetValue(gun) : 1f); so[1].pitch = p; Field("startPitch").SetValue(gun, p); }
        else if (so.Length > 1) so[1].Stop();
        Field("sources").SetValue(gun, rotary ? new[] { so[0], so[1] } : new[] { so[0] });
    }

    // set of pylons = weapons that fit there (the BB-500 would, too, but dropped slowly it can go off under her: out until its author has changed it), measured with wheels down, on their way and up, gun pod folded and out
    static readonly string[] Fits =
    {
        "Inner Pylons=KZ_HR80_x20 KZ_HR122_x5 KZ_HR340_x1 KZ_AG29_x1 KZ_AG88_x1 KZ_AR25_x1 KZ_AS35_x1 KZ_AA73_x1 KZ_AA73R_x1 KZ_AA9_x4 KZ_GB500_x1 KZ_CD30 KZ_GP23_pod KZ_TR90 KZ_RB8 KZ_DK5_x1",
        "Outer Pylons=KZ_HR80_x20 KZ_HR122_x5 KZ_HR340_x1 KZ_AG29_x1 KZ_AG88_x1 KZ_AR25_x1 KZ_AS35_x1 KZ_AA73_x1 KZ_AA73R_x1 KZ_AA9_x4 KZ_GB500_x1 KZ_CD30 KZ_GP23_pod KZ_TR90 KZ_RB8 KZ_DK5_x1",
        "Left Wingtip=KZ_AA73_x1",
        "Right Wingtip=KZ_AA73_x1",
    };
    // mk.4: the same wing and the same room, but rank 1 and a lower weight limit. Heavy ones (480 to 540 kg) only inside, so that no choice of theirs is more than 19 kg over the limit and one left alone tips her less (with jammer pods on both wingtips it can be 239 kg: she still flies, only heavier).
    // Not for her: the AS-35 (80 km anti-ship missile, nothing like it on the Chicane, 640 kg). Reckoned in aircraft/weapons/PLAN.md
    static readonly string[] Fits4 =
    {
        "Inner Pylons=KZ_HR80_x20 KZ_HR122_x5 KZ_HR340_x1 KZ_AG29_x1 KZ_AG88_x1 KZ_AR25_x1 KZ_AA73_x1 KZ_AA73R_x1 KZ_AA9_x4 KZ_GB500_x1 KZ_CD30 KZ_GP23_pod KZ_TR90 KZ_RB8 KZ_DK5_x1",
        "Outer Pylons=KZ_HR80_x20 KZ_HR122_x5 KZ_HR340_x1 KZ_AR25_x1 KZ_AA73_x1 KZ_AA73R_x1 KZ_AA9_x4 KZ_CD30 KZ_GP23_pod KZ_TR90 KZ_RB8 KZ_DK5_x1",
        "Left Wingtip=KZ_AA73_x1",
        "Right Wingtip=KZ_AA73_x1",
    };
    static BepInEx.Configuration.ConfigEntry<bool> guests; static bool offers;
    static void Version(ref string __result) { if (__result != null && !__result.Contains(mark)) __result += mark; }

    static void Offer()
    {
        var all = Encyclopedia.WeaponLookup; if (all == null || Encyclopedia.i == null || Encyclopedia.i.aircraft == null) return;
        foreach (var d in Encyclopedia.i.aircraft)
        {
            if (d == null || d.unitPrefab == null || (d.jsonKey != KeyMk2 && d.jsonKey != KeyMk4 && d.jsonKey != KeyMk1)) continue;
            var wm = d.unitPrefab.GetComponentInChildren<WeaponManager>(true); if (wm == null || wm.hardpointSets == null) continue; int n = 0;
            foreach (var line in d.jsonKey == KeyMk4 ? Fits4 : Fits)
            {
                int eq = line.IndexOf('='); var set = Array.Find(wm.hardpointSets, q => q != null && q.name == line.Substring(0, eq)); if (set == null) continue; if (set.weaponOptions == null) set.weaponOptions = new List<WeaponMount>();
                foreach (var key in line.Substring(eq + 1).Split(' ')) { WeaponMount m; if (all.TryGetValue(key, out m) && m != null && !set.weaponOptions.Contains(m)) { set.weaponOptions.Add(m); n++; } }
            }
            if (n > 0) log.LogInfo("weapons of other packs on " + d.jsonKey + ": " + n + " places");
        }
    }

    static void Do(Harmony h, Type t, string m, string pre, string post, string last = null)
    {
        try
        {
            var g = AccessTools.DeclaredMethod(t, m); if (g == null) { log.LogWarning("the game has changed: no " + t.Name + "." + m); return; }
            h.Patch(g, pre == null ? null : new HarmonyMethod(typeof(Project66Rules), pre), post == null ? null : new HarmonyMethod(typeof(Project66Rules), post), null, last == null ? null : new HarmonyMethod(typeof(Project66Rules), last), null);
            log.LogInfo("active: " + t.Name + "." + m);
        }
        catch (Exception e) { log.LogWarning(t.Name + "." + m + " not active: " + e.Message); }
    }

    static bool Ours(Aircraft a) => a != null && a.definition != null && (a.definition.jsonKey == KeyMk2 || a.definition.jsonKey == KeyMk4 || a.definition.jsonKey == KeyMk1);
    static bool Mk4(Aircraft a) => a.definition.jsonKey == KeyMk4;

    // where the abdomen should be. Two heights, so that it doesn't flap when she flies along the edge
    public static bool WantOut(bool was, bool wheelsUp, float air, bool mk4) => wheelsUp && air > (mk4 ? (was ? InBelow4 : OutAbove4) : was ? InBelow : OutAbove);

    // runs before each step of the folding part, on every computer: wheels and height are known everywhere, so all see the same
    static void Swing(Aircraft ___aircraft, ref float ___rotationSpeed, float ___progress, AeroPart ___part)
    {
        var a = ___aircraft; if (!Ours(a)) return;
        var s = states.GetOrCreateValue(a);
        if (a.disabled) { ___rotationSpeed = 0f; if (!ReferenceEquals(s.Small, null)) silent.Remove(s.Small); return; }      // a wreck does nothing any more
        if (s.Guns == null) s.Guns = Find(a);
        if (Chosen(a, s.Guns)) s.Chosen = Time.timeSinceLevelLoad;
        s.Out = Time.timeSinceLevelLoad - s.Chosen < KeepOut && WantOut(s.Out, a.gearState == LandingGear.GearState.LockedRetracted, a.radarAlt, Mk4(a));
        ___rotationSpeed = s.Out ? SwingsPerSecond : -SwingsPerSecond;
        Rams(a, s); Chin(a, s); if (Mk4(a)) Doors(a, s, Time.fixedDeltaTime); Wind(a, ___part, ___progress); bool stowed = !s.Out || ___progress < .98f;
        foreach (var g in s.Guns) if (g.T != null) Stow(g, stowed, Time.fixedDeltaTime);
    }

    // ---- the pod in the wind. Only on the computer that flies her, following the real angle of the pod
    // drag in m2; nose-down pull, swinging nose and gusts in m3 (times the air's pressure = Nm). Far more drag than a pod of that size would have: the game's top speed hardly answers to drag.
    // Not const, so that the test pilot can try others
    public static float[] Pod2 = { 6f, 3f, 45f, 15f }, Pod4 = { 3.4f, 1.5f, 25f, 8f };
    const float MostDip = 12000f, MostSwing = 15000f, Hovering = 900f, Gale = 5000f;      // Nm: full back stick always wins. Pa: what the downwash shakes in the hover (little: there she aims), and where the gusts stop growing
    static float Gust(float seed) { float t = Time.timeSinceLevelLoad; return 2f * Mathf.PerlinNoise(t * .8f, seed) - 1f + .5f * (2f * Mathf.PerlinNoise(t * 2.3f, seed + 50f) - 1f); }
    static void Wind(Aircraft a, AeroPart pod, float progress)
    {
        if (progress < .03f || !a.LocalSim || a.disabled || a.rb == null || pod == null || pod.IsDetached()) return;
        var k = Mk4(a) ? Pod4 : Pod2; float o = Mathf.Sin(Mathf.Min(progress * 110f, 90f) * Mathf.Deg2Rad); var v = a.rb.linearVelocity - a.GetWindVelocity(); float w = v.magnitude, q = .5f * a.GetAirDensity() * w * w * o; var l = w < 1f ? Vector3.zero : a.transform.InverseTransformDirection(v / w);
        a.rb.AddForce(-q * k[0] * (w < 1f ? Vector3.zero : v / w)); if (a.Player == null) return;      // computer pilots only get the drag: they keep the gun in hand for long
        float shake = Mathf.Min(q + Hovering * o, Gale) * k[3];
        a.rb.AddRelativeTorque(new Vector3(Mathf.Min(q * k[1], MostDip) * l.z + shake * Gust(3.3f), Mathf.Clamp(-q * k[2] * l.x, -MostSwing, MostSwing) + 1.2f * shake * Gust(17.7f), .5f * shake * Gust(31.1f)));
    }

    // the two halves of the swing rams: the cylinder sits on the hull, the rod on the neck, each looks at the other's pin
    static void Rams(Aircraft a, State s)
    {
        if (!s.Looked) { s.Looked = true; foreach (var p in a.partLookup) if (p != null) foreach (var t in p.GetComponentsInChildren<Transform>(true)) { if (t.name == "ramA") s.RamA = t; else if (t.name == "ramB") s.RamB = t; } }
        if (s.RamA == null || s.RamB == null) return; var d = s.RamB.position - s.RamA.position; if (d.sqrMagnitude < .01f || d.sqrMagnitude > 4f) return;      // over 2 m: shot off
        var x = a.transform.right; s.RamA.rotation = Quaternion.LookRotation(d, Vector3.Cross(d, x)); s.RamB.rotation = Quaternion.LookRotation(-d, Vector3.Cross(-d, x));
    }

    // ---- mk.4: the doors over the folded legs. Coming out, the game waits a second before a leg moves; going in, the legs start at once, so the doors take half a second
    static readonly AccessTools.FieldRef<LandingGear, float> folded = AccessTools.FieldRefAccess<LandingGear, float>("foldAmount");
    static void Doors(Aircraft a, State s, float dt)
    {
        if (s.Doors == null)
        {
            var all = a.partLookup.Where(p => p != null).SelectMany(p => p.GetComponentsInChildren<Transform>(true)).Distinct().ToArray(); var l = new List<Door>();
            foreach (var t in all.Where(t => t.name.StartsWith("p66_door_"))) { var q = t.name.Substring(9); var o = t.parent.Find("p66_open_" + q); var g = all.FirstOrDefault(x => x.name == "gear_" + q); if (o != null) l.Add(new Door { Leaf = t, Shut = t.localRotation, Wide = o.localRotation, Leg = g == null ? null : g.GetComponent<LandingGear>() }); }
            s.Doors = l.ToArray();
        }
        bool moving = a.gearState == LandingGear.GearState.Extending || a.gearState == LandingGear.GearState.Retracting;
        foreach (var d in s.Doors)
        {
            if (d.Leaf == null) continue; bool open = moving && d.Leg != null && !(a.gearState == LandingGear.GearState.Retracting && folded(d.Leg) >= .99f); float to = Mathf.MoveTowards(d.Open, open ? 1f : 0f, (open ? 2f : 1f) * dt);
            if (to == d.Open) continue; d.Open = to; d.Leaf.localRotation = Quaternion.Slerp(d.Shut, d.Wide, to * to * (3f - 2f * to));
        }
    }

    // ---- the wings turn on their round roots by a few degrees: rockets and gun pods go on pointing where she flies while the nose hangs down at speed, and at a chosen target as far as these degrees reach.
    // The flight path is known on every computer, so everywhere they stand the same way. A chosen target is not: when a pilot steps through the weapons, the host is not told which target goes with the new one, and a rocket starts the way the HOST has the wing.
    // So the wings follow a target only where pilot and host are one computer: alone, as host, and for computer pilots. Everybody else has the flight path. (Review of pull request 25)
    public static float WingUp = 15f, WingDown = 5f;               // degrees. At full speed the nose hangs 14 (calc, aircraft/flight/ENVELOPE.md). Not const, so that the test pilot can hold them still
    const float WingRate = 20f; static float warnedWings = -99f;   // degrees a second
    static void EveryStep(Aircraft __instance) { if (Ours(__instance) && !__instance.disabled) Wings(__instance, states.GetOrCreateValue(__instance), Time.fixedDeltaTime); }
    static void Wings(Aircraft a, State s, float dt)
    {
        if (s.Wings == null) s.Wings = a.partLookup.Where(p => p != null).SelectMany(p => p.GetComponentsInChildren<Transform>(true)).Distinct().Where(t => t.name.StartsWith("p66_wing")).Select(t => new Wing { T = t, Rest = t.localRotation, Of = t.GetComponentInParent<UnitPart>() }).ToArray();
        if (s.Wings.Length == 0) return;
        if (Time.timeSinceLevelLoad - s.WingLook > .1f || Time.timeSinceLevelLoad < s.WingLook)
        {
            s.WingLook = Time.timeSinceLevelLoad;
            try { s.WingTo = WingWish(a); } catch (Exception e) { s.WingTo = 0f; if (Time.realtimeSinceStartup - warnedWings > 30f) { warnedWings = Time.realtimeSinceStartup; log.LogWarning("wings: " + e); } }      // level for this moment, and another try next time
        }
        float to = Mathf.MoveTowards(s.WingAt, s.WingTo, WingRate * dt); if (to == s.WingAt) return; s.WingAt = to;
        foreach (var w in s.Wings) if (w.T != null && (w.Of == null || !w.Of.IsDetached())) w.T.localRotation = w.Rest * Quaternion.Euler(-to, 0f, 0f);
    }
    // degrees nose up against the hull
    static float WingWish(Aircraft a)
    {
        if (a.gearState != LandingGear.GearState.LockedRetracted || a.rb == null) return 0f;
        var speed = a.rb.linearVelocity; var v = a.transform.InverseTransformDirection(speed); float path = v.z < 15f ? 0f : Mathf.Clamp(Mathf.Atan2(v.y, v.z) * Mathf.Rad2Deg, -WingDown, WingUp) * Mathf.Clamp01((v.z - 15f) / 15f);      // none in the hover, all of it from 30 m/s on
        var wm = a.weaponManager; var st = wm == null ? null : wm.currentWeaponStation; if (!a.LocalSim || !a.IsServer || st == null || st.Ammo <= 0 || !Straight(st)) return path;
        Weapon w = null; foreach (var x in st.Weapons) if (Hangs(x) && OnWing(x.transform)) { w = x; break; }
        var list = wm.GetTargetList(); var u = list != null && list.Count > 0 ? list[0] : null; GlobalPosition at; if (w == null || u == null || u.disabled || a.NetworkHQ == null || !a.NetworkHQ.TryGetKnownPosition(u, out at)) return path;
        var from = w.transform.GlobalPosition(); float far = FastMath.Distance(at, from); if (far < 50f || far > st.WeaponInfo.targetRequirements.maxRange) return path;
        var l = a.transform.InverseTransformDirection(at - from); if (l.z <= 0f || Mathf.Abs(l.x) > .36f * l.z) return path;          // more than 20 degrees aside: she isn't aiming at it
        var goal = at; var tv = u.rb == null || u.speed < 1f ? Vector3.zero : u.rb.linearVelocity; var info = st.WeaponInfo;
        if (info.muzzleVelocity > 0f) // a gun: the game's own path of such a shot, three times: aim, see by how much it misses, aim that much beside
            for (int i = 0; i < 3; i++) { Vector3 miss; float t; Kinematics.TrajectorySim(false, info, speed + FastMath.NormalizedDirection(from, goal) * info.muzzleVelocity, from, at, tv, Vector3.zero, Mathf.Lerp(.02f, .1f, far * .0003f), out miss, out t); goal -= miss; }
        else // a rocket: the game has no path for it. Reckoned as if it had two thirds of its top speed from the start; it brings the speed of the aircraft with it, falls, and drifts with whatever of that speed doesn't lead to the target
        {
            var d = FastMath.NormalizedDirection(from, at); float along = Vector3.Dot(speed, d), t = far / Mathf.Max(150f, along + .67f * info.GetMaxSpeed()); goal = at + (tv - (speed - along * d)) * t + Vector3.up * (4.905f * t * t);
        }
        l = a.transform.InverseTransformDirection(goal - from); return l.z <= 0f ? path : Mathf.Clamp(Mathf.Atan2(l.y, l.z) * Mathf.Rad2Deg, -WingDown, WingUp);
    }
    // guns and rockets that fly where they are pointed (the game's own rockets also follow a laser). No missiles, bombs, jammers, no turrets
    static bool Straight(WeaponStation st) { var i = st.WeaponInfo; return i != null && !st.HasTurret() && !i.energy && !i.jammer && !i.missile && !i.bomb && !i.glideBomb && !i.cargo && !i.troops && !i.sling && (i.gun || i.boresight || i.laserGuided || i.muzzleVelocity > 0f); }
    static bool Hangs(Weapon w) => w != null && w.IsAttached();
    static bool OnWing(Transform t) { for (; t != null; t = t.parent) if (t.name.StartsWith("p66_wing")) return true; return false; }
    // the aiming cross, flat and 3D: the game notes the weapons' direction once, when they are chosen
    static void Cross(Aircraft aircraft, WeaponStation ___weaponStation, ref Vector3 ___gunDirectionRelative)
    {
        if (!Ours(aircraft) || ___weaponStation == null || ___weaponStation.Weapons == null) return; var d = Vector3.zero; foreach (var w in ___weaponStation.Weapons) if (Hangs(w) && OnWing(w.transform)) d += w.transform.forward;
        if (d != Vector3.zero) ___gunDirectionRelative = aircraft.transform.InverseTransformDirection(d.normalized);
    }
    // the hint "OUT OF ARC" beside the game's laser rockets: it measures from the nose. On ours, with such a weapon on the wings, from where the wings point. Only the hint: the game never kept a shot back for it
    static void Arc(Harmony h, Type t)
    {
        try
        {
            var fwd = AccessTools.PropertyGetter(typeof(Transform), nameof(Transform.forward)); int n = 0;
            foreach (var m in AccessTools.GetDeclaredMethods(t)) if (!m.IsAbstract && PatchProcessor.GetOriginalInstructions(m).Any(c => c.Calls(fwd))) { h.Patch(m, transpiler: new HarmonyMethod(typeof(Project66Rules), nameof(FromWings))); n++; }
            if (n > 0) log.LogInfo("active: " + t.Name + ", arc from the wings (" + n + ")"); else log.LogWarning("the game has changed: no arc in " + t.Name);
        }
        catch (Exception e) { log.LogWarning(t.Name + " arc not active: " + e.Message); }
    }
    static IEnumerable<CodeInstruction> FromWings(IEnumerable<CodeInstruction> code)
    {
        var fwd = AccessTools.PropertyGetter(typeof(Transform), nameof(Transform.forward));
        foreach (var c in code) { if (c.Calls(fwd)) { c.opcode = System.Reflection.Emit.OpCodes.Call; c.operand = AccessTools.Method(typeof(Project66Rules), nameof(Ahead)); } yield return c; }
    }
    static Vector3 Ahead(Transform t)
    {
        Aircraft a; State s; if (!t.TryGetComponent(out a) || !Ours(a) || !states.TryGetValue(a, out s) || s.WingAt == 0f) return t.forward; var st = a.weaponManager == null ? null : a.weaponManager.currentWeaponStation; if (st == null || !Straight(st)) return t.forward;
        foreach (var w in st.Weapons) if (Hangs(w) && OnWing(w.transform)) return Quaternion.AngleAxis(-s.WingAt, t.right) * t.forward; return t.forward;
    }

    // ---- mk.4: which engine cowl. The load itself is an empty object without weight. A new load also means: look for the chin weapons again
    static void CowlOn(HardpointSet __instance, Aircraft aircraft, NuclearOption.SavedMission.Loadout.Mount mount) { if (!Ours(aircraft)) return; states.GetOrCreateValue(aircraft).Tries = 0; if (__instance.name == "Engine Cowls") Cowl(aircraft, mount.WeaponMount != null && mount.WeaponMount.jsonKey != null && mount.WeaponMount.jsonKey.EndsWith("cowl_apache")); }
    static void CowlOff(HardpointSet __instance) { if (__instance.name != "Engine Cowls" || __instance.hardpoints.Count == 0 || __instance.hardpoints[0].part == null) return; var a = __instance.hardpoints[0].part.parentUnit as Aircraft; if (Ours(a)) Cowl(a, false); }
    static void Cowl(Aircraft a, bool apache)
    {
        try { foreach (var p in a.partLookup) if (p != null) foreach (var t in p.GetComponentsInChildren<Transform>(true)) { if (t.name.StartsWith("p66_cowlA_")) t.gameObject.SetActive(!apache); else if (t.name.StartsWith("p66_cowlB_")) t.gameObject.SetActive(apache); } }
        catch (Exception e) { log.LogWarning("cowls: " + e.Message); }
    }

    // is the stinger the weapon in hand? The game tells every computer which station a pilot has chosen, so all see the same
    static bool Chosen(Aircraft a, Gunner[] guns)
    {
        var w = a.weaponManager; var st = w == null ? null : w.currentWeaponStation; if (st == null || st.Turrets == null) return false;
        foreach (var g in guns) if (g.T != null && st.Turrets.Contains(g.T)) return true;
        return false;
    }

    // ---- the screen that shows which weapon hangs where: her own front view instead of the Chicane's, and our names for the pylons
    static void Screens(TacScreen __instance, Aircraft aircraft)
    {
        try { StartUp(__instance, aircraft); } catch (Exception e) { log.LogWarning("start-up of the monitors: " + e.Message); }
        try
        {
            if (!Ours(aircraft)) return; Transform own = null; foreach (var p in aircraft.partLookup) if (p != null) foreach (var t in p.GetComponentsInChildren<Transform>(true)) if (t.name == "p66_front") own = t; if (own == null) return;
            foreach (var t in __instance.GetComponentsInChildren<RectTransform>(true)) { if (t.name == "frontProfile") t.GetComponent<UnityEngine.UI.Image>().sprite = own.GetComponent<UnityEngine.UI.Image>().sprite; var at = own.Find("p66_" + t.name); if (at != null) t.anchoredPosition = at.localPosition; }
            foreach (var t in __instance.GetComponentsInChildren<TMPro.TextMeshProUGUI>(true)) switch (t.text) { case "R.BAY": t.text = "R.INNER"; break; case "L.BAY": t.text = "L.INNER"; break; case "R.PYLON": t.text = "R.OUTER"; break; case "L.PYLON": t.text = "L.OUTER"; break; }
        }
        catch (Exception e) { log.LogWarning("front view: " + e.Message); }
    }

    // ---- the monitors' start-up. The game writes lines on the main screen while it plays a short film; both belong to the operating system of the stock helicopters. Hers comes from the yard that built her.
    // The game makes the screens, then calls Initialize, and reads the text only a moment later: so it can be exchanged here. Its words in braces are filled in by the game, every OK is coloured by it; the sounds stay
    const string Title = "TASHIO DECK 5.1 / HULL 04-066 / <b>{platform_name}</b>";      // 55 letters fit on the line, the name counted: with KY_66_MK.4_SAWFLY it is 49
    static readonly object[][] Lines = { // at once (0) or line by line (1), its share of the time, the text
        new object[] { 0, 1f, "> TASHIO HEAVY WORKS, SHED 4\n{new_line}" },
        new object[] { 1, 2f, "  GEARBOX AND ROTOR    OK\n  TAIL JET FAN         OK\n  WEAPON STATIONS      {hardpoint_status}\n  CHIN LASER AND GUN   OK\n  JAMMER               {jammer_status}\n  LASER DESIGNATOR     {designator_status}" },
        new object[] { 0, 2f, "{hud_start}\n> Sting gun folded, safe on\n{new_line}" },
        new object[] { 1, 1f, "  Crew card <b>{player_name}</b> read\n  Joining the <b>{faction}</b> net\n  DATA LINK            OK" },
        new object[] { 0, 2f, "\n> Charts and tides\n{new_line}" },
        new object[] { 1, 1f, "  Unrolling {map_name}.CHART\n  Soundings compared\n  NAVIGATION           OK" },
        new object[] { 0, 3f, "\n> <b>Good tide, {player_name}.</b>" } };
    static BootSequence hers;      // one for all her starts
    static void StartUp(TacScreen screen, Aircraft a)
    {
        if (!Ours(a) || !Mk4(a)) return;
        foreach (var b in screen.GetComponentsInChildren<BootHandler>(true))
        {
            var text = AccessTools.FieldRefAccess<BootHandler, BootSequence>("bootSequence"); var old = text(b); if (old == null) continue; if (hers == null) hers = ScriptableObject.CreateInstance<BootSequence>(); var own = hers; own.name = "p66_start"; own.bootTitleText = Title; own.bootSequenceAudio = old.bootSequenceAudio; own.bootEndAudio = old.bootEndAudio; own.screenAnimationType = old.screenAnimationType;
            own.sequence = Lines.Select(l => new BootSequence.BootSequenceElement { type = (BootSequence.BootSequenceElementType)(int)l[0], duration = (float)l[1], text = (string)l[2] }).ToList(); text(b) = own;
            var film = AccessTools.FieldRefAccess<BootHandler, UnityEngine.UI.RawImage>("bootVideoImage")(b); if (film != null && film.GetComponent<Sign>() == null) film.gameObject.AddComponent<Sign>().On = film;
        }
    }
    // Tashio's sign, drawn stroke by stroke in the place of the film: a wide hollow chevron pointing down over two short bars, the name beneath. The film itself goes on unseen, the game waits for its end
    public class Sign : MonoBehaviour
    {
        const int N = 256; const float Takes = 3.4f; static float[] due; static float[] ink; public UnityEngine.UI.RawImage On; Texture2D pic; Color32[] dots; float since, last;
        static void Stroke(float x0, float y0, float x1, float y1, float half, float from, float takes)
        {
            float dx = x1 - x0, dy = y1 - y0, q = dx * dx + dy * dy; int a = Mathf.Max(0, (int)((Mathf.Min(x0, x1) - half) * N) - 2), b = Mathf.Min(N - 1, (int)((Mathf.Max(x0, x1) + half) * N) + 2), c = Mathf.Max(0, (int)((Mathf.Min(y0, y1) - half) * N) - 2), d = Mathf.Min(N - 1, (int)((Mathf.Max(y0, y1) + half) * N) + 2);
            for (int j = c; j <= d; j++) for (int i = a; i <= b; i++)
            {
                float x = (i + .5f) / N, y = (j + .5f) / N, t = Mathf.Clamp01(((x - x0) * dx + (y - y0) * dy) / q), ex = x - x0 - t * dx, ey = y - y0 - t * dy, k = Mathf.Clamp01((half - Mathf.Sqrt(ex * ex + ey * ey)) * N + .5f); int at = j * N + i;
                if (k > 0f) { ink[at] = Mathf.Max(ink[at], k); due[at] = Mathf.Min(due[at], from + t * takes); }
            }
        }
        static void Letter(string way, float x, float from) // way: corners on a grid of 0..2 by 0..2, a blank lifts the pen
        {
            const float W = .043f, H = .062f, Y = .025f; foreach (var line in way.Split(' ')) for (int i = 0; i + 3 < line.Length; i += 2) Stroke(x + (line[i] - '0') * W, Y + (line[i + 1] - '0') * H, x + (line[i + 2] - '0') * W, Y + (line[i + 3] - '0') * H, .0125f, from, .06f);
        }
        static void Prepare()
        {
            due = new float[N * N]; ink = new float[N * N]; for (int i = 0; i < due.Length; i++) due[i] = 9f; const float h = .021f;
            foreach (int s in new[] { -1, 1 })
            {
                Stroke(.5f + s * .44f, .96f, .5f, .68f, h, 0f, .24f); Stroke(.5f + s * .44f, .80f, .5f, .52f, h, .07f, .24f); Stroke(.5f + s * .44f, .96f, .5f + s * .44f, .80f, h, 0f, .07f);      // both arms run from their tips to the point
                Stroke(.5f, .425f, .5f + s * .16f, .425f, .026f, .34f, .08f); Stroke(.5f, .325f, .5f + s * .16f, .325f, .026f, .41f, .08f);
            }
            float t = .52f; float[] at = { .200f, .318f, .436f, .554f, .628f, .722f }; int n = 0; foreach (var w in new[] { "0222 1210", "001220 0121", "220201212000", "0002 2022 0121", "1012", "0002222000" }) { Letter(w, at[n++], t); t += .06f; }
        }
        void OnEnable()
        {
            if (due == null) Prepare(); if (On == null) On = GetComponent<UnityEngine.UI.RawImage>(); if (pic == null) { pic = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "p66_sign" }; dots = new Color32[N * N]; }
            since = Time.time; last = -1f; On.texture = pic; var r = On.rectTransform.rect; float w = r.height > 1f ? r.width / r.height : 1.7f; const float air = 1.35f; float across = w > 1.6f ? .77f : .5f; On.uvRect = new Rect(.5f - w * air * across, .5f - air / 2f, w * air, air); Draw(0f);      // square, with some air round it, to the right of the text; on a narrow screen in the middle
            var g = GetComponent<CanvasGroup>(); if (g != null) g.alpha = .75f;      // the game shows its film at .08, as a watermark behind the text
        }
        void Update() { if (Time.time - last < .033f) return; last = Time.time; Draw((Time.time - since) / Takes); }
        void Draw(float t)
        {
            float beam = Mathf.Repeat(t * .9f, 1.3f); for (int j = 0; j < N; j++)
            {
                float line = (j & 3) == 0 ? .72f : 1f, near = Mathf.Abs((float)j / N - (1.15f - beam)); if (t > .95f && near < .05f) line *= 1.25f - 5f * near;      // the picture tube: fine lines, and a brighter one that wanders down
                for (int i = 0; i < N; i++) { int at = j * N + i; float age = t - due[at]; byte a = 0; if (age >= 0f && ink[at] > 0f) a = (byte)(255f * Mathf.Clamp01(ink[at] * line * (.74f + .5f * Mathf.Exp(-age * 14f)))); dots[at] = new Color32(255, 255, 255, a); }
            }
            for (int i = 0; i < N; i++) dots[i].a = dots[(N - 1) * N + i].a = dots[i * N].a = dots[i * N + N - 1].a = 0;      // the edge is repeated beside the picture, so it stays empty
            pic.SetPixels32(dots); pic.Apply(false);
        }
        void OnDestroy() { if (pic != null) Destroy(pic); }
    }

    // ---- who may shoot without the trigger
    static readonly AccessTools.FieldRef<Turret, Unit> aimOf = AccessTools.FieldRefAccess<Turret, Unit>("target");
    static readonly AccessTools.FieldRef<Turret, bool> byHand = AccessTools.FieldRefAccess<Turret, bool>("manual");
    static readonly AccessTools.FieldRef<Turret, List<Unit>> seen = AccessTools.FieldRefAccess<Turret, List<Unit>>("potentialTargets");
    // the stinger and the laser of an aircraft of ours with a human pilot. The 20 mm isn't among them: it fires at will, as every turret of the game
    static bool Bound(Turret t, out bool stinger)
    {
        stinger = false; var a = t.GetAttachedUnit() as Aircraft; if (a == null || a.Player == null || !Ours(a)) return false;
        stinger = t.transform.parent != null && t.transform.parent.name == "turretAxis"; return stinger || t.name == "chinL";
    }

    // before a turret looks for a target of its own. The stinger finds none. In the pilot's hand neither may look: the game does it even there, when an older target is destroyed.
    // The laser gets its list from us: all missiles that fly at her, are in its field and in sight. The game then chooses among them, with two things changed for this one call: it would pass over a missile that has lost its lock,
    // because that has no target any more (onlyDefensive), and would call it worthless (InterceptPriority). It isn't: it flies on to where it last thought her
    static readonly AccessTools.FieldRef<Turret, FiringCone[]> fields = AccessTools.FieldRefAccess<Turret, FiringCone[]>("firingCones");
    static readonly AccessTools.FieldRef<Turret, bool> strict = AccessTools.FieldRefAccess<Turret, bool>("onlyDefensive");
    static bool choosing;
    // __state: 1 the turret's own rule is off for this call, 2 the game's choice really runs
    static bool MayChoose(Turret __instance, out int __state)
    {
        bool stinger; __state = 0; if (!Bound(__instance, out stinger)) return true; var l = seen(__instance); var a = (Aircraft)__instance.GetAttachedUnit();
        // not in the pilot's hand, not shot off, and in multiplayer only on the pilot's own computer, which tells the others: else server and pilot would undo each other's choice
        if (byHand(__instance) || !a.LocalSim || Dead(__instance)) { l.Clear(); return false; }
        __state = 2; if (stinger) { l.Clear(); return true; } if (!helps) return true;
        l.Clear(); if (a.disabled || a.NetworkHQ == null) return true; var from = __instance.transform.position;
        foreach (var u in UnitRegistry.allUnits)
        {
            var m = u as Missile; if (m == null || !AtHer(a, m) || !FiringConeChecker.VectorWithinFiringCones(fields(__instance), m.transform.position - from, out _) || !m.LineOfSight(from, 1000f)) continue;
            Track(a, m); l.Add(m);
        }
        if (strict(__instance)) { __state = 3; choosing = true; strict(__instance) = false; } return true;
    }
    static void Chosen_(Turret __instance, int __state, Exception __exception) // a finalizer: also after an error, and also when the game's choice was skipped
    {
        if ((__state & 1) != 0) { choosing = false; strict(__instance) = true; }
        if ((__state & 2) != 0 && __exception == null && !__instance.GetAttachedUnit().disabled) counted.GetOrCreateValue(__instance).On = aimOf(__instance);      // the game has just counted this turret among the attackers of its target
    }
    class Count { public Unit On; }
    static readonly ConditionalWeakTable<Turret, Count> counted = new ConditionalWeakTable<Turret, Count>();
    static readonly AccessTools.FieldRef<Turret, bool> gone = AccessTools.FieldRefAccess<Turret, bool>("disabled");
    // shot off? The game's own mark only knows parts a turret was built with. Ours under the chin hangs on a weapon place of the nose and never hears of it: its weapon does
    static bool Dead(Turret t) { if (gone(t)) return true; var st = t.GetWeaponStations(); var w = st == null || st.Length == 0 || st[0] == null || st[0].Weapons == null ? null : st[0].Weapons.FirstOrDefault(); return w != null && !w.IsAttached(); }
    static readonly System.Reflection.MethodInfo lost = AccessTools.Method(typeof(Turret), "Turret_OnTargetDisabled");
    static void Worth(Missile __instance, ref float __result) { if (choosing && __instance.targetID.NotValid) __result = 3f; }      // as much as the game adds for one that has her as its target
    static void Same(ref float __result) { if (choosing) __result = 1f; }      // the game asks this only about missiles without her as their target: a laser needs no head start. So both kinds count the same, and the nearer one wins
    static void Track(Aircraft a, Missile m) { if (a.NetworkHQ.GetTrackingData(m.persistentID) != null) return; if (a.IsServer) a.NetworkHQ.RpcUpdateTrackingInfo(m.persistentID); else a.NetworkHQ.CmdUpdateTrackingInfo(m.persistentID); }

    // does it fly at her? She is its target; or she was, it has lost its lock and still comes closer (it flies on to where it last thought her); or it has no target and will pass within 60 m of her in the next eight seconds
    static readonly ConditionalWeakTable<Missile, Aircraft> hunted = new ConditionalWeakTable<Missile, Aircraft>();
    static bool AtHer(Aircraft a, Missile m)
    {
        if (m.disabled || m.NetworkHQ == null || m.NetworkHQ == a.NetworkHQ) return false; var r = a.transform.position - m.transform.position; bool hears = r.sqrMagnitude < LaserHears * LaserHears; Aircraft of; bool known = hunted.TryGetValue(m, out of);
        if (m.targetID == a.persistentID) { if (known && of != a) { hunted.Remove(m); known = false; } if (!known) hunted.Add(m, a); return hears; } if (!hears) return false;
        if (m.targetID.IsValid || m.rb == null || a.rb == null) return false; var v = m.rb.linearVelocity - a.rb.linearVelocity; if (known && of == a) return Vector3.Angle(r, v) < 50f;
        float q = v.sqrMagnitude; if (q < 2500f) return false; float s = Vector3.Dot(r, v) / q; return s > 0f && s < 8f && (r - v * s).sqrMagnitude < 3600f;
    }

    // a turret that leaves the pilot's hand would keep the pilot's target and go on firing at it by itself: these two forget it
    static void HandOver(Turret __instance, bool enabled)
    {
        bool stinger; if (enabled || !byHand(__instance) || !Bound(__instance, out stinger)) return; aimOf(__instance) = null;
        // a target the turret had chosen itself before it was taken in hand still counts it among its attackers: take that back, as the game does when it chooses anew
        Count c; TrackingInfo i; var hq = __instance.GetAttachedUnit().NetworkHQ; if (!counted.TryGetValue(__instance, out c) || (object)c.On == null) return;
        if (hq != null && hq.trackingDatabase.TryGetValue(c.On.persistentID, out i) && i.attackers > 0) i.attackers--;
        c.On.onDisableUnit -= (Action<Unit>)Delegate.CreateDelegate(typeof(Action<Unit>), __instance, lost); c.On = null;
    }

    // in multiplayer a target takes the way over the server, a change of weapon doesn't: so a target may arrive for a turret that has left the hand meanwhile. The stinger then takes none, the laser only a missile.
    // Asks for the chosen weapon and not for `manual`: on other computers the game may not have set that yet
    static void MayTake(Turret __instance, ref PersistentID id)
    {
        bool stinger; if (!Bound(__instance, out stinger) || InHand((Aircraft)__instance.GetAttachedUnit(), __instance)) return;
        Unit u; if (stinger || !UnitRegistry.TryGetUnit(id, out u) || !(u is Missile)) id = PersistentID.None;
    }
    static bool InHand(Aircraft a, Turret t) { var st = a.weaponManager == null ? null : a.weaponManager.currentWeaponStation; return t != null && st != null && st.Turrets != null && st.Turrets.Contains(t); }

    // ---- the mount under the chin
    static readonly System.Reflection.MethodInfo heard = AccessTools.Method(typeof(Turret), "Turret_OnDetectTarget"), choose = AccessTools.Method(typeof(Turret), "ChooseTarget"), scanned = AccessTools.Method(typeof(Turret), "Turret_OnCompleteScan");
    static readonly HashSet<Gun> silent = new HashSet<Gun>(); static readonly object[] look = { true };
    const float BallRate = 220f, Beside = 3f, LaserHears = 6000f;      // degrees a second; degrees the ball may be off before the gun is silent; metres
    static bool MayFire(Gun __instance) => silent.Count == 0 || !silent.Contains(__instance);

    static void Chin(Aircraft a, State s)
    {
        if ((s.Yaw == null || s.Laser == null || s.Gun == null) && s.Tries < 5 && Time.timeSinceLevelLoad - s.Sought > 1f)      // one of them may have been left at the base or shot off: five looks after each new load, no more
        {
            s.Sought = Time.timeSinceLevelLoad; s.Tries++; silent.RemoveWhere(g => g == null);
            foreach (var p in a.partLookup) if (p != null) foreach (var t in p.GetComponentsInChildren<Transform>(true)) switch (t.name) { case "chinYaw": s.Yaw = t; break; case "chinPitch": s.Pitch = t; break; case "chinSpin": s.Spin = t; break; case "chinG_barrel": s.Barrel = t; break; case "chinL": s.Laser = t.GetComponent<Turret>(); break; case "chinG": s.Gun = t.GetComponent<Turret>(); s.Small = t.GetComponentInChildren<Gun>(true); break; }
        }
        if (s.Yaw == null || s.Pitch == null) return;
        // the laser is told of every missile that has her as its target and is in sight. Its own turret then chooses
        if (s.Laser != null && a.LocalSim && !Dead(s.Laser) && Time.timeSinceLevelLoad - s.Fed > .25f)
        {
            s.Fed = Time.timeSinceLevelLoad; int n = 0;
            if (a.Player != null) { if (helps && !byHand(s.Laser)) choose.Invoke(s.Laser, look); }      // MayChoose makes the list
            else if (helps) foreach (var u in UnitRegistry.allUnits)
            {
                var m = u as Missile; if (m == null || m.disabled || m.targetID != a.persistentID || a.NetworkHQ == null || m.NetworkHQ == null || m.NetworkHQ == a.NetworkHQ || (m.transform.position - a.transform.position).sqrMagnitude > LaserHears * LaserHears || !m.LineOfSight(a.transform.position, 1000f)) continue;
                Track(a, m); heard.Invoke(s.Laser, new object[] { m }); n++;
            }
            if (n > 0) scanned.Invoke(s.Laser, null);
        }
        bool threat = s.Laser != null && s.Laser.enabled && s.Laser.GetTarget() is Missile, down = a.gearState != LandingGear.GearState.LockedRetracted;
        var lead = down ? null : threat ? s.Laser : InHand(a, s.Laser) ? s.Laser : InHand(a, s.Gun) || (s.Gun != null && s.Gun.GetTarget() != null) ? s.Gun : null;
        var dir = lead != null ? jointOf(lead).forward : s.Yaw.parent.forward; var d = s.Yaw.parent.InverseTransformDirection(dir); float step = BallRate * Time.fixedDeltaTime;
        s.Y = Mathf.MoveTowards(s.Y, Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -100f, 100f), step); s.P = Mathf.MoveTowards(s.P, Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(d.y, -1f, 1f)) * Mathf.Rad2Deg, Mk4(a) ? -8f : -12f, 55f), step);
        s.Yaw.localRotation = Quaternion.Euler(0f, s.Y, 0f); s.Pitch.localRotation = Quaternion.Euler(s.P, 0f, 0f); if (s.Spin != null && s.Barrel != null) s.Spin.localRotation = Quaternion.Euler(0f, 0f, s.Barrel.localEulerAngles.z);
        if (s.Small != null) { if (lead == s.Gun && Vector3.Angle(s.Pitch.forward, dir) < Beside) silent.Remove(s.Small); else silent.Add(s.Small); }
    }

    static void Stow(Gunner g, bool stowed, float dt)
    {
        var t = g.T;
        if (stowed && !g.Stowed)
        {
            g.Roll = Mathf.DeltaAngle(0f, rollOf(t)); g.Angle = bendOf(t);      // the roll adds up without end; back the short way
            rollOf(t) = 0f; bendOf(t) = 0f;                                     // so the game's own stowing finds nothing to do
        }
        if (stowed != g.Stowed) { g.Stowed = stowed; t.SetStowed(stowed); }
        if (!stowed) return;
        g.Roll = Mathf.MoveTowards(g.Roll, 0f, RollBack * dt); g.Angle = Mathf.MoveTowards(g.Angle, 0f, BendBack * dt);
        t.transform.localEulerAngles = new Vector3(0f, 0f, g.Roll); if (g.Bend != null) g.Bend.localEulerAngles = new Vector3(g.Angle, 0f, 0f);
        var w = t.GetWeapon(); if (w != null) w.Safety = true;                  // the turret takes it off again once it's on its mark
    }

    // in full physics the hull parts are no longer children of the aircraft, so ask each part
    static Gunner[] Find(Aircraft a)
    {
        var l = new List<Gunner>(); foreach (var p in a.partLookup) if (p != null) foreach (var t in p.GetComponentsInChildren<Turret>(true)) if (!t.name.StartsWith("chin") && !l.Exists(g => g.T == t)) l.Add(new Gunner { T = t, Bend = jointOf(t) });
        return l.ToArray();
    }

    static void Balance(Aircraft __instance)
    {
        if (!Ours(__instance) || __instance.rb == null) return;
        var p = __instance.GetComponent<UnitPart>(); if (p == null || p.CenterOfMass == null) return;
        var was = __instance.rb.centerOfMass; __instance.rb.centerOfMass = __instance.rb.transform.InverseTransformPoint(p.CenterOfMass.position);
        var s = states.GetOrCreateValue(__instance); if (s.Told) return; s.Told = true; log.LogInfo("hull balance " + was + " -> " + __instance.rb.centerOfMass);
    }
}
