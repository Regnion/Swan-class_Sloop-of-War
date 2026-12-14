// jollyboat: Swan's ship's boat, an independent boat (never a clone of a game boat). Stage J1, trials only.
// Owner direction (L, 28 Nov 2026; DECISIONS D731zzzb): shipyard option of Swan only; until the 0.9.42 live shipyard exists she
// is tested from a trials spawn beside Swan. Systems map: coder/jollyboat/JOLLYBOAT_SYSTEMS_MAP.md. Bundle: BUNDLE_RECIPE.md.
//
// This file is its own BepInEx plugin inside Swan.dll (GUID com.swan.jollyboat, after com.swan.ship). It does nothing
// until the bundle BepInEx/plugins/Swan/bundles/jollyboat is present, so it can sit beside any Swan release.
//
// J1 covers (systems map rows): 1 save slot, 3 physics body, 4 buoyancy, 5 boarding and walking (with items), 6 seated rowing,
// 10 damage and water (game BoatDamage, no water visual yet), 11 distance (BoatHorizon), 11b Swan's materials by name,
// 14e/14f Recover and passing out bring back Swan, never the jolly boat. Later: 7 rudder, 8 ropes and cleats, 12 sounds,
// 14b shipyard row, 14c/14d recall, 14g stowing, 16 towing.
//
// How a game boat is laid out (game code read in the private copy, D657): the root (Rigidbody, BoatProbes, SaveableObject,
// BoatDamage, CapsuleCollider, BoatLocalItems, BoatMass, BoatKeel, BoatCustomParts, ShiftingRigidbody, BoatPhysicsSwitcher,
// BoatMooringRopes, BoatRefs, HullDrag) holds one child, the "world boat" (GameState.currentBoat; BoatHorizon), which holds the
// embark trigger (tag EmbarkCol, BoatEmbarkCollider: its parent's parent must have BoatDamage and a CapsuleCollider) and the
// model. The player and items walk on a still copy, the walk col (tag WalkColBoat, layer 8), and PlayerEmbarkerNew maps
// world-boat local positions onto walk-col local positions. BoatMass treats an item's world-boat local position turned by
// Euler(0,-90,0) as root local, so the world boat sits at local rotation Euler(0,-90,0) (model x forward, as in game boats)
// and her bundle model (z forward) sits under it at Euler(0,90,0). The walk col copies that inner frame exactly.
// Every component is added to inactive objects and filled in before the first Awake, then the root is switched on.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Swan.Jolly
{
    [BepInPlugin(GUID, "Swan jolly boat", VERSION)]
    [BepInDependency(SwanPlugin.GUID, BepInDependency.DependencyFlags.HardDependency)]
    public class JollyPlugin : BaseUnityPlugin
    {
        public const string GUID = "com.swan.jollyboat", VERSION = "1.0.4";   // Release 1.0.1: IgnoreSwan no longer walks both boats every 0.5 s while she is held.   // Release 1.0 (L 14 Dec 00:24Z): renamed throughout to Swan.   // 0.2.5 (Swan Alpha 1.8.4.2, L 23:57Z): towing creeps under a knot (TowTargetKnots 0.8, TowMaxKnots 1.0, the line's pull ahead fades) and a sideways pull below 1 knot swings her head (TowTurnMult 3); (L 00:11Z) no hull damage, she can still swamp and sink, and comes new when bought again; (L 14 Dec 00:06Z) the hoist-in button glows in her hull's shape.   // 0.2.4 (Swan Alpha 1.8.4.1, L 23:23Z): the hawse holes' click points and the tow line's end raised by her model offset (0.5 m) onto the real holes; (L 23:29Z) Swan's anchor slung in her is saved and slung again after a load.   // 0.2.3 (Swan Alpha 1.8.3, L 13 Dec 22:40Z): steady to board (her own leverage 0.3, righting arm 2.0, roll damping 9) and she holds her place when not rowed; touching her slung anchor no longer puts the player off; the oars never hold a player who is off her.   // 0.2.2 (Swan Alpha 1.8): oar click boxes over her gunwale.   // 0.2.1 (Swan Alpha 1.4): save slots 246-248.   // 0.2.0 (Swan Alpha 1.3, stage 5): Swan ids; settings and tow-slot files carried over once.   // 0.1.9 (L 13 Dec 08:27Z): never let go while the shipyard is open; back on her mount after browsing. 0.1.8 (L 13 Dec 07:21Z): the lashings deploy her (port / starboard; davits down) and hoist her in.   // 0.1.7 (13 Dec): the hoist-in button gets the hidden Renderer GoPointerButton needs (the log flood).   // 0.1.6 (L 13 Dec 04:42Z: "spawns as a fixed, static object floating in the air, striking the ship. There is no interaction to stow it, or row it"): held and carried on every mounting; sitting at her oars swings her out over the side (cradles, skids) or lowers her (davits); a click on her empty mounting hoists her back in.   // 0.1.5 (11 Dec, L 21:27Z/21:31Z, TOWING_DESIGN_v1): she tows Swan - a tow line from her stern-sheets cleat to a hawse hole. 0.1.4 (11 Dec): the oars highlight (together); 'Atlas' slots on her atlas (Painter uvs); dead PlaceBeside removed. 0.1.3 (L 10 Dec 20:59Z: "remove the jolly boat from being spawned in ... enable it in the shipyard properly")
        internal static JollyPlugin I;
        // 0.2.5 (PC: the game's outline draws once per material slot; none = no hover glow): one plain material for the hidden glow renderers
        internal static Material[] GlowMats() { Material m = null; try { m = SwanPlugin.I != null ? SwanPlugin.I.OutlineFallbackMat() : null; } catch { } return m != null ? new[] { m } : new Material[0]; }
        internal static ManualLogSource L;

        internal ConfigEntry<int> SaveIndex;
        internal ConfigEntry<float> RowForce, MaxRowSpeed, ForwardDrag, SideDrag, TurnAssist, SeatRaise, ComHeight, RightingArm, RollDamping, DrainRate, SprintForce, SprintSpeed, SprintThirst, TurnBoost;
        internal ConfigEntry<bool> WaterMask;
        internal ConfigEntry<float> TowLength, TowForceMult, TowTargetKnots, TowMaxKnots, TowTurnMult;
        internal ConfigEntry<Vector3> TrialOffset, WalkOffset;

        internal JollyBoat boat;
        bool tried;

        static string BundlePath => Path.Combine(Path.Combine(SwanPlugin.Dir, "bundles"), "jollyboat");
        static string DataPath => Path.Combine(Path.Combine(SwanPlugin.Dir, "bundles"), "jollyboat_data.txt");

        // 0.9.42.2: is there a jolly boat for Swan's chocks? (read by PartsSet.Select at each spawn)
        internal static bool BoatAvailable(out string why)
        {
            why = "";
            if (I == null) { why = "the jolly boat module did not start"; return false; }
            if (!File.Exists(BundlePath)) { why = "her bundle is not installed"; return false; }
            return true;
        }

        void Awake()
        {
            I = this; L = Logger;
            SaveIndex = Config.Bind("Trials", "SaveIndex", 246, "Internal: her save slot. 247 and 248 stay free for her painter and tow line. Applies after restarting the game.");
            if (SaveIndex.Value == 226) { SaveIndex.Value = 246; L.LogInfo("save slot: 226 -> 246 (Swan Alpha 1.4: clear of Age of Exploration's ships)"); }
            TrialOffset = Config.Bind("Trials", "SpawnOffset", new Vector3(7f, 0f, 0f), "Where she first appears, in Swan's axes (x starboard, z forward), metres.");
            WalkOffset = Config.Bind("Internal", "WalkColOffset", new Vector3(0f, 0f, -60f), "Internal: her walk-collider copy, from Swan's walk copy (m); moved on if that spot is taken. Applies after restarting the game.");
            RowForce = Config.Bind("Handling", "RowForce", 900f, "Rowing push of both oars together (newtons), falling off toward MaxRowSpeed. Changes live.");
            MaxRowSpeed = Config.Bind("Handling", "MaxRowSpeed", 3.0f, "Speed (m/s) at which the oars stop adding push. Changes live.");
            ForwardDrag = Config.Bind("Handling", "ForwardDrag", 0.10f, "Her hull drag ahead (game BoatProbes._dragInWaterForward). Changes live.");
            SideDrag = Config.Bind("Handling", "SideDrag", 2.0f, "Her drag sideways (game BoatProbes._dragInWaterRight). Changes live.");
            TurnAssist = Config.Bind("Handling", "TurnAssist", 1.0f, "Multiplier on the turning push when one oar pulls and the other backs. Changes live.");
            TurnBoost = Config.Bind("Handling", "TurnBoost", 1.5f, new ConfigDescription("0.9.42.6: turning with A/D is this times what the two oars alone give (1 = oars only). Changes live.", new AcceptableValueRange<float>(1f, 4f)));
            // 0.9.42.3 (owner 28 Nov 23:21 UTC: "she started leaning, then capsized"; 23:24 UTC: "She should be very forgiving", sinking "not impossible"): her 9 probes span only +-0.70 m at one height, so
            // her righting fails near 18 deg (the high bilge probes leave the water) while the seated player (160 kg about 1.2 m up)
            // raises the centre of mass. Real form stability of a 1.87 m beam cutter is added as a righting moment, her empty centre
            // of mass is lowered (the J2 proposal: floors, ballast and stores sit low) and roll is damped
            ComHeight = Config.Bind("Handling", "CentreOfMass", 0.20f, new ConfigDescription("Her empty centre of mass above the keel (m; the real empty boat is 0.43). Lower = steadier. Applies after restarting the game.", new AcceptableValueRange<float>(-0.3f, 0.6f)));
            RightingArm = Config.Bind("Handling", "RightingArm", 2.00f, new ConfigDescription("Form stability added on top of the float points: righting moment = her mass x g x this (m) x sin(heel), the metacentric height of a laden 18 ft cutter. 0 = float points only. Changes live.", new AcceptableValueRange<float>(0f, 2f)));
            // 0.1.5 towing (L 11 Dec 21:27Z: "stronger than rowing force, but not wildly so. Maybe 1-2 knots at most")
            TowLength = Config.Bind("Towing", "TowLineLength", 30f, new ConfigDescription("Her tow line's length (m). It runs out and casts off 3 m past this. Changes live.", new AcceptableValueRange<float>(10f, 60f)));
            TowForceMult = Config.Bind("Towing", "TowForceMult", 3f, new ConfigDescription("Pull on Swan while the line is taut and she rows away from her, as a multiple of RowForce (the boat itself feels only her own rowing). Changes live.", new AcceptableValueRange<float>(1f, 5f)));
            TowTargetKnots = Config.Bind("Towing", "TowTargetKnots", 0.8f, new ConfigDescription("Swan's speed along the line (knots) at which the tow pull has faded to nothing. Changes live.", new AcceptableValueRange<float>(0.5f, 3f)));
            TowMaxKnots = Config.Bind("Towing", "TowMaxKnots", 1f, new ConfigDescription("Above this speed of Swan ahead (knots) the tow gives no pull at all; between TowTargetKnots and this the line's pull ahead on her fades out. Changes live.", new AcceptableValueRange<float>(0.5f, 4f)));
            TowTurnMult = Config.Bind("Towing", "TowTurnMult", 3f, new ConfigDescription("Below 1 knot, how many times the line's sideways pull at her bow turns Swan's head (1 = the pull alone). Changes live.", new AcceptableValueRange<float>(1f, 6f)));
            WaterMask = Config.Bind("Handling", "WaterMask", true, "Keep the sea surface out of her hull (a copy of Swan's water clip on her hull_col shape). Applies after restarting the game.");
            DrainRate = Config.Bind("Flooding", "DrainRate", 0.005f, new ConfigDescription("How fast water in her drains away while her hull is sound (the game's waterDrainRate; Swan and the Brig 0.005: a full boat empties in about 33 minutes at the game's normal time speed; 0 = she never drains). The game stops draining as hull damage rises to 20%. Changes at her next spawn.", new AcceptableValueRange<float>(0f, 0.05f)));
            RollDamping = Config.Bind("Handling", "RollDamping", 9.0f, new ConfigDescription("Damping of her roll (per second, on the roll rate only). Changes live.", new AcceptableValueRange<float>(0f, 12f)));
            SeatRaise = Config.Bind("Handling", "SeatedEyeHeight", 0.80f, new ConfigDescription("0.9.42.5: the seated rower's eye height above the thwart top (m; an adult sits with the eyes about 0.8 m over the seat). Changes live.", new AcceptableValueRange<float>(0.4f, 1.4f)));
            SprintForce = Config.Bind("Handling", "SprintForce", 1.6f, new ConfigDescription("0.9.42.5: hold Shift while rowing = this times the push and a quicker stroke. Changes live.", new AcceptableValueRange<float>(1f, 3f)));
            SprintSpeed = Config.Bind("Handling", "SprintSpeed", 1.4f, new ConfigDescription("Sprint: MaxRowSpeed is multiplied by this while Shift is held. Changes live.", new AcceptableValueRange<float>(1f, 2f)));
            SprintThirst = Config.Bind("Handling", "SprintThirst", 3f, new ConfigDescription("Sprint: water it costs, as a multiple of the game's oar (0.4 a second; 3 = 1.2 a second). Plain rowing costs no water or food. No sprint below 10 water. Changes live.", new AcceptableValueRange<float>(1f, 10f)));
            // 0.9.42.6 (owner 29 Nov 00:09 UTC: "Let's adjust the jolly boats normal speed to be as fast as its current sprint, then make the
            // sprint a little more notable"): the old sprint (600 N x 1.5, 2.2 m/s x 1.35) becomes plain rowing; sprint x1.6 push, x1.4 speed.
            // A config file written before keeps its old values, so they are moved on once
            var dv = Config.Bind("Internal", "DefaultsVersion", 0, "Internal: which handling defaults have been applied to this config file.");
            // 0.9.42.6 (owner 29 Nov 02:10 UTC, simplify F1): only her rowing speed and turning stay in F1; the rest stays in the .cfg file
            var rowKeys = new HashSet<string> { "RowForce","MaxRowSpeed","TurnBoost","SprintForce","SprintSpeed" };
            SwanPlugin.SimplifyF1(Config, e => !SwanPlugin.PublicRelease && e.Definition.Section == "Handling" && rowKeys.Contains(e.Definition.Key), L, "jolly boat");
            if (dv.Value < 1) { RowForce.Value = 900f; MaxRowSpeed.Value = 3.0f; SprintForce.Value = 1.6f; SprintSpeed.Value = 1.4f; dv.Value = 1; L.LogInfo("handling defaults v1: RowForce 900, MaxRowSpeed 3.0, sprint x1.6 push, x1.4 speed"); }
            // 0.2.3 (L 13 Dec 22:40Z: "She rocks too much when boarding, while realistic it makes her unreliable as a tool"): moved on once
            if (dv.Value < 2) { RightingArm.Value = 2.0f; RollDamping.Value = 9.0f; dv.Value = 2; L.LogInfo("handling defaults v2: RightingArm 2.0, RollDamping 9"); }
            // 0.2.5 (L 13 Dec 23:57Z: "the ship gains too much speed, and the boat can't make it turn"; Historian 3: one jolly boat towed her
            // well under a knot and could swing her head with no way on): moved on once
            if (dv.Value < 3) { TowTargetKnots.Value = 0.8f; TowMaxKnots.Value = 1.0f; dv.Value = 3; L.LogInfo("handling defaults v3: TowTargetKnots 0.8, TowMaxKnots 1.0"); }

            var h = new Harmony(GUID);
            Patch(h, typeof(PlayerEmbarkerNew), "ObserverTriggerEnter", nameof(BeforeObserverTouch), null);   // 0.2.3: her slung anchor does not put the player off
            Patch(h, typeof(PlayerEmbarkerNew), "PlayerEmbark", nameof(BeforeEmbark), nameof(AfterEmbark));
            Patch(h, typeof(PlayerEmbarkTriggerNew), "EnterBoat", nameof(BeforeEmbark), nameof(AfterEmbark));
            Patch(h, typeof(Recovery), nameof(Recovery.RecoverPlayer), nameof(BeforeRecover), null);
            Patch(h, typeof(BoatHorizon), "UpdateKinematic", null, nameof(AfterHorizonKinematic));   // 0.1.6: held on her mounting = kinematic, whatever the game's horizon decides
            Patch(h, typeof(SaveLoadManager), nameof(SaveLoadManager.LoadGame), nameof(BeforeLoad), null, Priority.Low);
            // 0.1.5: the tow line's state is written beside the config when the game saves (else each time it changes)
            JollyTow.SaveHooked = AccessTools.Method(typeof(SaveLoadManager), "SaveGame") != null;
            if (JollyTow.SaveHooked) Patch(h, typeof(SaveLoadManager), "SaveGame", null, nameof(AfterSave));
            else L.LogWarning("SaveLoadManager.SaveGame not found: the tow line's state is written each time it changes");
            // 0.9.42.2 (L's Player.log, 28 Nov 20:58 UTC): Shipyard Expansion converts every saved boat that has BoatRefs and reads its
            // customization data, which she has none of (no shipyard parts): a NullReferenceException that also stopped its pass for every
            // boat saved after her. Her own boat is left out of those two SE steps; nothing of SE changes for any other boat.
            var se = SwanTypes.Find("ShipyardExpansion.SaveCleaner");
            if (se != null) { Patch(h, se, "ConvertSave", nameof(SkipForJolly), null, Priority.First); Patch(h, se, "CleanLoad", nameof(SkipForJollyClean), null, Priority.First); }
            L.LogInfo("jolly boat " + VERSION + ": bundle " + (File.Exists(BundlePath) ? "present" : "not installed (nothing spawns)") + "; she comes only with the shipyard Boat part (0.1.3)");
        }

        // 0.1.6: the game's BoatHorizon sets the body kinematic or not about once a second (distance, loading, items); while she is held on
        // her mounting she stays kinematic and is carried with Swan by JollyBoat.Hold
        static void AfterHorizonKinematic(BoatHorizon __instance)
        {
            var b = I != null ? I.boat : null;
            if (b == null || !b.HeldNow || b.root == null || __instance == null || __instance.transform.parent != b.root.transform) return;
            var rb = b.root.GetComponent<Rigidbody>(); if (rb != null && !rb.isKinematic) rb.isKinematic = true;
        }
        static bool IsJolly(BoatRefs refs) => refs != null && refs.gameObject.name.StartsWith("BOAT jollyboat");
        static bool SkipForJolly(BoatRefs refs) => !IsJolly(refs);
        static bool SkipForJollyClean(SaveBoatCustomizationData __0, BoatRefs __1, ref SaveBoatCustomizationData __result) { if (!IsJolly(__1)) return true; __result = __0; return false; }

        void Patch(Harmony h, Type t, string m, string pre, string post, int prio = Priority.Normal)
        {
            try
            {
                var mi = AccessTools.Method(t, m);
                if (mi == null) { L.LogWarning("patch skipped, game member not found: " + t.Name + "." + m); return; }
                h.Patch(mi, prefix: pre != null ? new HarmonyMethod(typeof(JollyPlugin).GetMethod(pre, BindingFlags.Static | BindingFlags.NonPublic)) { priority = prio } : null,
                            postfix: post != null ? new HarmonyMethod(typeof(JollyPlugin).GetMethod(post, BindingFlags.Static | BindingFlags.NonPublic)) : null);
            }
            catch (Exception e) { L.LogError("patch " + t.Name + "." + m + ": " + e.Message); }
        }

        void Update()
        {
            if (!tried) TrySpawn("Update");
            boat?.Tick();
        }
        void FixedUpdate() { boat?.Hold(); }

        void TrySpawn(string from)
        {
            var peg = SwanPlugin.I;
            if (tried || peg == null || !peg.spawned || peg.boat == null || peg.walk == null || SaveLoadManager.instance == null) return;
            tried = true;
            if (!File.Exists(BundlePath)) return;
            // 0.1.3: always built before the save is read (so her saved place and items come back), then shown or put away by the shipyard
            // Boat part once the load is in (JollyBoat.FollowShipyard): (no boat) = none, a mounting = a boat at that mounting
            try { boat = JollyBoat.Build(peg, BundlePath, DataPath); if (boat != null) L.LogInfo("jolly boat spawned (" + from + ")"); }
            catch (Exception e) { L.LogError("jolly boat not spawned: " + e); boat = null; }
        }

        // the save is read after this, so her SaveableObject is registered first (Swan's own prefix runs before ours)
        static void BeforeLoad()
        {
            if (I == null) return;
            var t = I.boat?.tow; if (t != null) { t.Stow(null); I.StartCoroutine(t.RestoreAfterLoad()); }   // a later load (her first comes through AfterLoad)
            I.TrySpawn("the save load");
        }
        static void AfterSave() { try { I?.boat?.tow?.Write(); } catch (Exception e) { L.LogWarning("tow line save: " + e.Message); } }

        // 0.2.3 (L 13 Dec 22:44Z; PC log: "Disembarking from touching anchor_M (swan_class)", six times this session): the game puts the
        // player off their boat on touching any solid collider not under it (layers 8 and 12 aside); Swan's anchor slung in her (within
        // 3 m of her) counts as hers while the player is in her, and Swan's anchor held kinematic (stowed) counts as Swan's while the
        // player is aboard Swan. Its layer is left (it must stay clickable). Logged once each.
        static bool anchorSkipLoggedJ, anchorSkipLoggedS;
        static bool BeforeObserverTouch(object[] __args)
        {
            try
            {
                Collider c = null; if (__args != null) foreach (var a in __args) if (a is Collider ac) { c = ac; break; }
                if (c == null || c.isTrigger) return true;
                var an = c.GetComponentInParent<Anchor>(); if (an == null) return true;
                var b = I != null ? I.boat : null; var cur = GameState.currentBoat;
                if (b != null && b.root != null && cur == b.world && (an.transform.position - b.root.transform.position).sqrMagnitude < 9f)
                { if (!anchorSkipLoggedJ) { anchorSkipLoggedJ = true; L.LogInfo("anchor: touching it in the jolly boat no longer puts the player off (" + c.name + ")"); } return false; }
                var peg = SwanPlugin.I != null ? SwanPlugin.I.boat : null; var arb = an.GetComponent<Rigidbody>();
                if (peg != null && cur != null && cur.IsChildOf(peg.transform) && arb != null && arb.isKinematic)
                { if (!anchorSkipLoggedS) { anchorSkipLoggedS = true; L.LogInfo("anchor: touching it stowed aboard Swan no longer puts the player off (" + c.name + ")"); } return false; }
            }
            catch (Exception e) { L.LogWarning("anchor touch: " + e.Message); }
            return true;
        }

        // 14e/14f (L 28 Nov 07:02-07:04 UTC): boarding her never makes her the owned boat; Swan stays GameState.lastOwnedBoat
        static void BeforeEmbark(out Transform __state) { __state = GameState.lastOwnedBoat; }
        static void AfterEmbark(Transform __state)
        {
            var b = I != null ? I.boat : null;
            if (b == null || b.root == null || GameState.lastOwnedBoat != b.root.transform) return;
            var peg = SwanPlugin.I != null && SwanPlugin.I.boat != null ? SwanPlugin.I.boat.transform : null;
            GameState.lastOwnedBoat = __state != null && __state != b.root.transform ? __state : peg;
        }

        // Recover button, passing out and the world border all come here. Recovery moves lastOwnedBoat to the last port: make that
        // Swan. If the player is aboard her or within 1 km, she comes back too (J1: beside Swan; J3: on her chocks).
        static void BeforeRecover()
        {
            var b = I != null ? I.boat : null; if (b == null || b.root == null || !b.root.activeSelf) return;
            try
            {
                var peg = SwanPlugin.I != null && SwanPlugin.I.boat != null ? SwanPlugin.I.boat.transform : null;
                if (GameState.lastOwnedBoat == b.root.transform && peg != null) { GameState.lastOwnedBoat = peg; L.LogInfo("recovery: owned boat set back to Swan"); }
                bool aboard = GameState.currentBoat == b.world;
                float d = Refs.observerMirror != null ? Vector3.Distance(Refs.observerMirror.transform.position, b.root.transform.position) : 0f;
                b.oars?.StandUp();
                if (aboard) b.ForceDisembark();
                if (aboard || d <= 1000f) I.StartCoroutine(b.ReturnAfterRecovery());
                else L.LogInfo("recovery: jolly boat left where she is (" + d.ToString("0", CultureInfo.InvariantCulture) + " m away)");
            }
            catch (Exception e) { L.LogError("recovery: " + e); }
        }
    }

    // her numbers: jollyboat_data.txt beside the bundle (key|value lines, from the Lead's handoff); defaults are for trials only
    internal class JollyData
    {
        public float mass = 700f, draught = 0.30f, restDepth = 0.15f;
        public Vector3 com = new Vector3(0f, 0.25f, 0f);
        public List<Vector4> probes = new List<Vector4>();
        public Dictionary<string, string> roles = new Dictionary<string, string>();
        public Dictionary<string, KeyValuePair<Vector3, Quaternion>> oarRow = new Dictionary<string, KeyValuePair<Vector3, Quaternion>>();   // oar group -> rowing local pose
        public List<string> notes = new List<string>();

        static readonly CultureInfo ci = CultureInfo.InvariantCulture;
        static float F(string s) => float.Parse(s.Trim(), ci);
        static Vector3 V3(string s) { var p = s.Split(','); return new Vector3(F(p[0]), F(p[1]), F(p[2])); }

        public static JollyData Load(string path)
        {
            var d = new JollyData();
            if (!File.Exists(path)) { d.notes.Add("no jollyboat_data.txt: trial defaults"); }
            else foreach (var raw in File.ReadAllLines(path))
            {
                var line = raw.Trim(); if (line.Length == 0 || line.StartsWith("#")) continue;
                var c = line.Split('|');
                try
                {
                    switch (c[0])
                    {
                        case "mass": d.mass = F(c[1]); break;
                        case "draught": d.draught = F(c[1]); break;
                        case "rest_depth": d.restDepth = F(c[1]); break;
                        case "com": d.com = V3(c[1]); break;
                        case "probe": { var v = V3(c[1]); d.probes.Add(new Vector4(v.x, v.y, v.z, c.Length > 2 ? F(c[2]) : 1f)); break; }
                        case "role": d.roles[c[1].Trim()] = c[2].Trim(); break;
                        case "oar_row": { var q = c[3].Split(','); d.oarRow[c[1].Trim()] = new KeyValuePair<Vector3, Quaternion>(V3(c[2]), new Quaternion(F(q[0]), F(q[1]), F(q[2]), F(q[3]))); break; }
                        default: d.notes.Add("unknown key " + c[0]); break;
                    }
                }
                catch (Exception e) { d.notes.Add("bad line '" + line + "': " + e.Message); }
            }
            if (d.probes.Count == 0)   // 3 stations x 2 sides along the bottom, in her bundle frame (z forward, keel underside y 0)
                foreach (var z in new[] { -1.7f, 0f, 1.7f }) foreach (var x in new[] { -0.45f, 0.45f }) d.probes.Add(new Vector4(x, 0f, z, 1f));
            return d;
        }
    }

    internal class JollyBoat
    {
        internal GameObject root, walkRoot;
        internal Transform world, model, walkModel;
        internal JollyOars oars;
        internal SaveableObject save;
        internal Transform seat, oarP, oarS; internal MeshCollider hullCol;
        internal JollyData data;
        internal readonly List<JollyOars.Oar> oarParts = new List<JollyOars.Oar>();

        internal JollyTow tow;   // 0.1.5
        internal SwanAnchorMount anchorMount;   // 0.1.5
        internal const string CoverPrefab = "jollyboat_cover";   // 0.1.5 (L 11 Dec 22:03Z: "The tarp is meant to show while it is stowed")
        internal GameObject cover;
        static readonly string[] ThPins = { "JB_Thole_PA", "JB_Thole_PF", "JB_Thole_SA", "JB_Thole_SF" };
        internal Renderer[] tholes = new Renderer[0];   // 0.1.5 (Lead 15, 22:09Z): JB_Thole_PA/PF/SA/SF, unshipped (hidden) while the cover shows
        internal Transform vis;  // 0.1.5: her bundle model (bundle frame: z forward, y up)
        static readonly string[] Markers = { "seat", "oarlock_P", "oarlock_S", "moor_bow", "moor_stern", "tow_stern", "cleat_bow", "cleat_stern", "embark", "walk" };
        static ManualLogSource L => JollyPlugin.L;
        static FieldInfo Fld(Type t, string n) { for (; t != null; t = t.BaseType) { var f = t.GetField(n, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly); if (f != null) return f; } return null; }
        static void Set(object o, string n, object v, List<string> miss) { var f = Fld(o.GetType(), n); if (f == null) { miss.Add(o.GetType().Name + "." + n); return; } f.SetValue(o, v); }
        static object Get(object o, string n) { var f = o != null ? Fld(o.GetType(), n) : null; return f != null ? f.GetValue(o) : null; }
        // Crest types by reflection: Swan.csproj references no Crest.dll (as in SwanPlugin's buoyancy code)
        internal static readonly Type ProbesT = SwanTypes.Find("Crest.BoatProbes"), ForceT = SwanTypes.Find("Crest.FloaterForcePoints"), OceanT = SwanTypes.Find("Crest.OceanRenderer");
        internal static float SeaLevel()
        {
            try { var inst = OceanT?.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.GetValue(null, null); var sl = inst != null ? OceanT.GetProperty("SeaLevel")?.GetValue(inst, null) : null; return sl is float f ? f : 0f; }
            catch { return 0f; }
        }
        static string Fmt(Vector3 v) => string.Format(CultureInfo.InvariantCulture, "({0:0.00}, {1:0.00}, {2:0.00})", v.x, v.y, v.z);

        internal static JollyBoat Build(SwanPlugin peg, string bundlePath, string dataPath)
        {
            var miss = new List<string>();
            int idx = JollyPlugin.I.SaveIndex.Value;
            for (int k = idx; k <= idx + 2; k++)
                if (SaveLoadManager.instance.GetObject(k) != null) { L.LogError("save slot " + k + " is used by " + SaveLoadManager.instance.GetObject(k).name + " - change [Trials] SaveIndex. Jolly boat not spawned."); return null; }

            var bundle = AssetBundle.LoadFromFile(bundlePath);
            if (bundle == null) { L.LogError("bundle could not be opened: " + bundlePath); return null; }
            var prefab = bundle.LoadAsset<GameObject>("jollyboat") ?? bundle.LoadAllAssets<GameObject>().FirstOrDefault(g => g.name != CoverPrefab);
            if (prefab == null) { L.LogError("bundle holds no prefab"); bundle.Unload(true); return null; }

            var b = new JollyBoat { data = JollyData.Load(dataPath) };
            foreach (var n in b.data.notes) L.LogWarning("data: " + n);

            // ---- the root, inactive until every component is filled in
            var shifting = peg.boat.transform.parent;
            var pr = peg.boat.GetComponent<Rigidbody>();
            b.root = new GameObject("BOAT jollyboat (" + idx + ")");
            b.root.SetActive(false);
            b.root.layer = peg.boat.layer;
            b.root.transform.SetParent(shifting, false);
            b.world = new GameObject("jollyboat").transform; b.world.gameObject.layer = peg.boat.layer;
            b.world.SetParent(b.root.transform, false); b.world.localRotation = Quaternion.Euler(0f, -90f, 0f);
            b.model = new GameObject("model").transform; b.model.gameObject.layer = peg.boat.layer;
            b.model.SetParent(b.world, false); b.model.localRotation = Quaternion.Euler(0f, 90f, 0f);
            var vis = Object.Instantiate(prefab, b.model, false); vis.name = "jollyboat_mesh"; b.vis = vis.transform;
            // 0.9.42.2 (L's shot 28 Nov 21:06 UTC: she lay sunk under Swan): the bundle's prefab root was saved at (1.41, -1.12, -0.51) in
            // the Unity scene, which carried her hull 1.12 m below her float points. The bundle frame's origin is the keel at mid-length.
            var off = vis.transform.localPosition;
            if (off.sqrMagnitude > 1e-6f || vis.transform.localRotation != Quaternion.identity) L.LogWarning("bundle prefab root was at " + Fmt(off) + " - set back to the bundle origin (keel, mid-length)");
            vis.transform.localPosition = Vector3.zero; vis.transform.localRotation = Quaternion.identity; vis.transform.localScale = Vector3.one;

            // 0.1.5: her tarpaulin cover (JB_Tarpaulin, gables, hooks, lacings; jollyboat_cover.fbx), the bundle's 'jollyboat_cover' prefab,
            // in her bundle frame like the boat; shown only while she is stowed (ShowCover). No colliders: it is never walked or clicked
            var coverPrefab = bundle.LoadAsset<GameObject>(CoverPrefab);
            if (coverPrefab == null) L.LogWarning("no '" + CoverPrefab + "' prefab in the bundle: no tarpaulin while she is stowed");
            else
            {
                b.cover = Object.Instantiate(coverPrefab, b.model, false); b.cover.name = "jollyboat_cover";
                b.cover.transform.localPosition = Vector3.zero; b.cover.transform.localRotation = Quaternion.identity; b.cover.transform.localScale = Vector3.one;
                int nc = 0; foreach (var c in b.cover.GetComponentsInChildren<Collider>(true)) { Object.Destroy(c); nc++; }
                b.tholes = vis.GetComponentsInChildren<Renderer>(true).Where(r => ThPins.Contains(r.name.Split('.')[0])).ToArray();   // the four pins only, never JB_Thole_Chock_P/S
                L.LogInfo("cover: " + b.cover.GetComponentsInChildren<MeshFilter>(true).Length + " meshes" + (nc > 0 ? ", " + nc + " collider(s) removed" : "") + "; " + b.tholes.Length + " of 4 thole pins unshipped while it shows");
                if (b.tholes.Length != 4) L.LogWarning("cover: expected thole pins JB_Thole_PA/PF/SA/SF as their own objects, found " + b.tholes.Length + " (merged in the cut?)");
            }

            // markers
            var found = new Dictionary<string, Transform>();
            foreach (var t in vis.GetComponentsInChildren<Transform>(true)) if (Markers.Contains(t.name) && !found.ContainsKey(t.name)) found[t.name] = t;
            var missing = Markers.Where(m => !found.ContainsKey(m)).ToList();
            L.LogInfo("bundle check: " + vis.GetComponentsInChildren<MeshFilter>(true).Length + " meshes, markers " + (missing.Count == 0 ? "all present" : "MISSING " + string.Join(", ", missing.ToArray())));
            foreach (var mf in vis.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null && !mf.sharedMesh.isReadable) L.LogWarning("mesh " + mf.name + " is not Read/Write enabled (recipe step 3)");
            foreach (var kv in b.data.oarRow)
            {
                var g = vis.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == kv.Key);
                if (g == null) { L.LogWarning("oar group " + kv.Key + " not in the bundle"); continue; }
                // 0.9.42.5 (owner 28 Nov 23:45 UTC: "The oars should be rotated about 90 degrees as well, they're flat"): the handoff pose
                // (jollyboat_markers.json, JB015) maps the group's z onto the loom (outboard, 12 deg down) and its y, the blade's face normal,
                // nearly vertical, so the blade lay flat. A quarter turn about the loom (group z) squares the blade: its face now looks fore and aft
                b.oarParts.Add(new JollyOars.Oar { t = g, restP = g.localPosition, restQ = g.localRotation, rowP = kv.Value.Key, rowQ = kv.Value.Value * Quaternion.AngleAxis(90f, Vector3.forward), port = kv.Key.EndsWith("_P") });
            }
            found.TryGetValue("seat", out b.seat); found.TryGetValue("oarlock_P", out b.oarP); found.TryGetValue("oarlock_S", out b.oarS);

            var hullBounds = LocalBounds(vis.transform, vis.GetComponentsInChildren<Renderer>(true).Where(r => r.name != "walk" && r.name != "hull_col" && r.name != "embark"));
            float length = Mathf.Max(hullBounds.size.z, 3f), beam = Mathf.Max(hullBounds.size.x, 1f);

            // materials: Swan's live ones by name; roles (JB_ROLE_*) through the data file's role lines
            var live = new Dictionary<string, Material>();
            foreach (var r in peg.boat.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials) if (m != null && !live.ContainsKey(m.name)) live[m.name] = m;
            int swapped = 0, atlasSlots = 0; var unmatched = new HashSet<string>();
            foreach (var r in b.cover != null ? vis.GetComponentsInChildren<Renderer>(true).Concat(b.cover.GetComponentsInChildren<Renderer>(true)) : vis.GetComponentsInChildren<Renderer>(true))
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++)
                {
                    if (ms[i] == null) continue;
                    var want = ms[i].name.Replace(" (Instance)", "");
                    // 0.1.4 (Painter 2 / Lead 15, 11 Dec: l15_uv_jolly): an 'Atlas' slot takes her one atlas material, so the boat band and
                    // boat upper follow her shipyard paint rows; the rope slots (cover lacing, oar leathers) keep the swap by name below
                    if ((want == "Atlas" || want.StartsWith("Atlas_", StringComparison.Ordinal)) && peg.AtlasMaterial != null) { ms[i] = peg.AtlasMaterial; swapped++; atlasSlots++; continue; }
                    if (b.data.roles.TryGetValue(want, out var mapped)) want = mapped;
                    if (live.TryGetValue(want, out var lm)) { ms[i] = lm; swapped++; } else unmatched.Add(want);
                }
                r.sharedMaterials = ms;
            }
            L.LogInfo("materials: " + swapped + " slots on Swan's materials (" + atlasSlots + " on her atlas)" + (unmatched.Count > 0 ? "; not found on Swan (bundle placeholder kept): " + string.Join(", ", unmatched.ToArray()) : ""));
            // 0.9.42.3 (owner's screenshot 28 Nov 23:19 UTC: a white lid over the whole boat): hull_col is not a marker, so its renderer was
            // never found and stayed on. Helper meshes are hidden by name, wherever they sit
            int hid = 0;
            foreach (var t in vis.GetComponentsInChildren<Transform>(true))
                if (t.name == "walk" || t.name == "hull_col" || t.name == "embark") { var r = t.GetComponent<Renderer>(); if (r != null && r.enabled) { r.enabled = false; hid++; } }
            L.LogInfo("helper meshes hidden: " + hid + " (walk, hull_col, embark)");
            {   // 0.9.42.6: hull_col as her collider (following her capsule: off while boarding and when sunk)
                Transform hc0 = vis.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "hull_col");
                var hm = hc0 != null ? hc0.GetComponent<MeshFilter>()?.sharedMesh : null;
                if (hm == null) L.LogWarning("hull collider: no hull_col mesh - only the capsule");
                else { var mc = hc0.gameObject.AddComponent<MeshCollider>(); mc.convex = true; mc.sharedMesh = hm; b.hullCol = mc; L.LogInfo(string.Format(CultureInfo.InvariantCulture, "hull collider: hull_col convex, {0} triangles, size {1:0.00} x {2:0.00} x {3:0.00} m", hm.triangles.Length / 3, hm.bounds.size.x, hm.bounds.size.y, hm.bounds.size.z)); }
            }
            // 0.9.42.5 (owner 28 Nov 23:39 UTC: "I think it needs a watermask ... I think this water is just ocean, no flooding"): the sea
            // surface showed through her bottom boards. Her water mask is a copy of Swan's clip object (the game's Crest
            // RegisterClipSurfaceInput, the Brig's renderer and material) carrying her hull_col mesh: closed and convex, the hull of her outside
            // up to the sheer, at most 3.3 cm off her skin (handoff README). It sits on hull_col itself, so it follows her exactly; it is made
            // while her root is still inactive, so the clip input registers with her mesh on its first enable.
            if (JollyPlugin.I.WaterMask.Value)
            {
                Transform hc = vis.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "hull_col");
                var hcMesh = hc != null ? hc.GetComponent<MeshFilter>()?.sharedMesh : null;
                var proto = typeof(SwanPlugin).GetField("maskProto", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(peg) as MeshRenderer;   // Swan file unchanged
                if (hcMesh == null) L.LogWarning("water mask: no hull_col mesh in the bundle - the sea is not kept out of her");
                else if (proto == null) L.LogWarning("water mask: Swan has no clip object to copy - the sea is not kept out of her");
                else
                {
                    var wm = Object.Instantiate(proto.gameObject, hc, false); wm.name = "JB_watermask";
                    wm.transform.localPosition = Vector3.zero; wm.transform.localRotation = Quaternion.identity; wm.transform.localScale = Vector3.one;
                    foreach (Transform ch in wm.transform) Object.Destroy(ch.gameObject);
                    wm.GetComponent<MeshFilter>().sharedMesh = hcMesh; wm.GetComponent<MeshRenderer>().enabled = true; wm.SetActive(true);
                    var bb = hcMesh.bounds;
                    L.LogInfo(string.Format(CultureInfo.InvariantCulture, "water mask: hull_col on Swan's clip object, {0} vertices, {1} triangles, her frame {2:0.00},{3:0.00},{4:0.00} to {5:0.00},{6:0.00},{7:0.00}",
                        hcMesh.vertexCount, hcMesh.triangles.Length / 3, bb.min.x, bb.min.y, bb.min.z, bb.max.x, bb.max.y, bb.max.z));
                }
            }

            // ---- root components
            var rb = b.root.AddComponent<Rigidbody>();
            rb.mass = b.data.mass; rb.drag = 0f; rb.angularDrag = pr != null ? pr.angularDrag : 0.5f;
            rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = pr != null ? pr.collisionDetectionMode : CollisionDetectionMode.Discrete;
            rb.isKinematic = true;
            var cap = b.root.AddComponent<CapsuleCollider>();
            if (b.hullCol != null) { b.hullCol.gameObject.layer = b.root.layer; var hf = b.root.AddComponent<SwanHullCols>(); hf.cap = cap; hf.cols = new Collider[] { b.hullCol }; }
            {   // 0.9.42.6 (owner 29 Nov 00:22 UTC: "Can we make a sort of mount for the anchor on the jolly boat to afix it to?"): Swan's anchor
                // let go within 2 m of this point hangs from her transom, ring up, crown down (SwanAnchorKit), for rowing it out to kedge.
                // The point: her tow_stern marker (transom top, inboard), 0.15 m aft and 0.05 m up, so the ring sits on the transom's edge
                var mgo = new GameObject("JB_anchor_mount"); mgo.transform.SetParent(vis.transform, false);
                // 0.1.5 (L 11 Dec 21:53Z, Lead 15 pose B "ring aft"): laid in her, not hung over the transom. The ring at (0, 1.057, -1.600) in her
                // bundle frame, the shank running forward to the crown at z 1.19, the stock athwart over the stern-sheet benches (about 0.73 m
                // out each side), clear of the thwarts, benches, transom and JB_Tow_Cleat. SwanAnchorMount.Rot: anchor z = the mount's up
                mgo.transform.localPosition = new Vector3(0f, 1.057f, -1.600f);
                mgo.transform.localRotation = Quaternion.LookRotation(new Vector3(-1f, 0f, 0f), new Vector3(0f, -0.036f, -0.999f));
                var mnt = mgo.AddComponent<SwanAnchorMount>(); mnt.body = rb; b.anchorMount = mnt; mnt.cols = b.root.GetComponentsInChildren<Collider>(true).Where(c => !c.isTrigger).ToArray();
                L.LogInfo("anchor mount: laid in her stern sheets (ring aft), bundle " + mgo.transform.localPosition.ToString("F2") + " (" + mnt.cols.Length + " of her colliders kept clear of a slung anchor)");
            }
            // 0.9.42.6 (owner 29 Nov 00:11 UTC: the collision box too large): the capsule (r 0.45 x beam = 0.84, full length) stood 0.5 m outside
            // her bow. It now lies inside her (r 0.30 at 0.50 over the keel, 60% of her length); her hull_col (convex, closed, at most 3.3 cm off
            // her skin) is her collider against boats and land, set up below with the helper meshes
            cap.direction = 2; cap.radius = 0.30f; cap.height = length * 0.6f; cap.center = new Vector3(0f, 0.50f, hullBounds.center.z);

            var so = b.root.AddComponent<SaveableObject>(); b.save = so;
            so.sceneIndex = idx; so.extraSetting = true;   // 0.1.3: set again by Show/Hide once the save is in (false = not Swan's)

            if (ProbesT == null || ForceT == null) { L.LogError("Crest.BoatProbes not found (game update?) - jolly boat not spawned"); Object.Destroy(b.root); return null; }
            var probes = b.root.AddComponent(ProbesT);
            var arr = Array.CreateInstance(ForceT, b.data.probes.Count);
            b.data.com.y = JollyPlugin.I.ComHeight.Value;   // 0.9.42.3: the probes below keep their heights (their offsets subtract comY)
            float comY = b.data.com.y, mult = b.data.mass / (1000f * b.data.restDepth);
            for (int i = 0; i < arr.Length; i++)
            {
                var p = b.data.probes[i]; var fp = Activator.CreateInstance(ForceT);
                // query point = offset + (0, comY, 0): rest restDepth under her design waterline (y = draught above the keel)
                Set(fp, "_weight", p.w, miss); Set(fp, "_offsetPosition", new Vector3(p.x, b.data.draught - b.data.restDepth - comY, p.z), miss);
                arr.SetValue(fp, i);
            }
            Set(probes, "_forcePoints", arr, miss);
            Set(probes, "_forceMultiplier", mult, miss);
            Set(probes, "_centerOfMass", b.data.com, miss);
            Set(probes, "customScale", Vector3.one, miss);
            Set(probes, "_playerControlled", false, miss);
            Set(probes, "_enginePower", 0f, miss);
            Set(probes, "_turnPower", 0f, miss);
            Set(probes, "_minSpatialLength", Mathf.Max(length, 4f), miss);
            Set(probes, "_dragInWaterForward", JollyPlugin.I.ForwardDrag.Value, miss); Set(probes, "_dragInWaterRight", JollyPlugin.I.SideDrag.Value, miss);
            var hd = b.root.AddComponent<HullDrag>(); var phd = peg.boat.GetComponent<HullDrag>(); hd.baseSideDragMult = phd != null ? phd.baseSideDragMult : 1f;

            var keel = b.root.AddComponent<BoatKeel>(); keel.centerOfMass = b.data.com;
            var jr = b.root.AddComponent<JollyRighting>();   // 0.9.42.3
            if (jr != null) jr.size = new Vector3(beam, Mathf.Clamp(hullBounds.size.y, 0.6f, 1.2f), length);   // 0.1.5: her fixed inertia (JollyRighting.Start)
            var dmg = b.root.AddComponent<BoatDamage>(); var pdmg = peg.boat.GetComponent<BoatDamage>();
            if (pdmg != null) foreach (var f in typeof(BoatDamage).GetFields(BindingFlags.Instance | BindingFlags.Public))
                    if (f.FieldType == typeof(float) && f.Name != "waterLevel" && f.Name != "hullDamage" && f.Name != "oakum" && f.Name != "waterIntakeChunk") f.SetValue(dmg, f.GetValue(pdmg));
            dmg.waterLevel = 0f; dmg.hullDamage = 0f; dmg.sinkVerticalPos = -2f;
            { var fi = typeof(BoatDamage).GetField("impactDamageMult", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic); if (fi != null && fi.FieldType == typeof(float)) fi.SetValue(dmg, 0f); }   // 0.2.5 (L 00:11Z): no hull damage
            dmg.waterDrainRate = JollyPlugin.I.DrainRate.Value;   // 0.9.42.5 (owner: "it should drain flood water at a slow rate")
            L.LogInfo(string.Format(CultureInfo.InvariantCulture, "flooding: drain {0:0.####} (water level per game-time unit; Swan {1:0.####}), capacity {2:0}, intake {3:0.###}",
                dmg.waterDrainRate, pdmg != null ? pdmg.waterDrainRate : 0f, dmg.waterUnitsCapacity, dmg.waterIntakeRate));
            var items = b.root.AddComponent<BoatLocalItems>(); Set(items, "itemsLoaded", true, miss);
            var parts = b.root.AddComponent<BoatCustomParts>(); parts.availableParts = new List<BoatPart>();
            var mass = b.root.AddComponent<BoatMass>(); mass.leverageMult = 0.3f;   // 0.2.3 (PC: BoatMass moved her centre of mass by 160/450 of the player's position, eye height included - about 10 deg at 0.6 m off centre; Swan's value was copied): her own, about 1.4 deg with the new righting
            var sr = b.root.AddComponent<ShiftingRigidbody>(); var psr = peg.boat.GetComponent<ShiftingRigidbody>();
            if (psr != null) foreach (var f in typeof(ShiftingRigidbody).GetFields(BindingFlags.Instance | BindingFlags.Public)) if (f.FieldType == typeof(bool) || f.FieldType == typeof(int)) f.SetValue(sr, f.GetValue(psr));
            b.root.AddComponent<BoatPhysicsSwitcher>();
            var ropes = b.root.AddComponent<BoatMooringRopes>(); ropes.ropes = new PickupableBoatMooringRope[0];   // J2: painter and tow line
            var refs = b.root.AddComponent<BoatRefs>(); refs.masts = new Mast[0]; refs.boatModel = b.model;   // walkCol set below

            var hz = b.world.gameObject.AddComponent<BoatHorizon>(); hz.sails = new HingeJoint[0];

            // ---- the walk col: a still copy of her inner frame, at a free spot beside Swan's walk copy
            b.walkRoot = new GameObject("WALK jollyboat"); b.walkRoot.SetActive(false);
            b.walkRoot.layer = 8; b.walkRoot.tag = "WalkColBoat";
            b.walkRoot.transform.SetParent(peg.walk.transform.parent, false);
            b.walkRoot.transform.rotation = peg.walk.transform.rotation;
            b.walkModel = new GameObject("model").transform; b.walkModel.gameObject.layer = 8;
            b.walkModel.SetParent(b.walkRoot.transform, false); b.walkModel.localRotation = Quaternion.Euler(0f, 90f, 0f);
            refs.walkCol = b.walkRoot.transform;
            int walkCols = 0;
            if (found.TryGetValue("walk", out var walkSrc))
                foreach (var mf in walkSrc.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null) continue;
                    var w = new GameObject("walk_" + mf.name); w.layer = 8; w.transform.SetParent(b.walkModel, false);
                    w.transform.localPosition = vis.transform.InverseTransformPoint(mf.transform.position);
                    w.transform.localRotation = Quaternion.Inverse(vis.transform.rotation) * mf.transform.rotation;
                    w.transform.localScale = mf.transform.lossyScale;
                    w.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh; walkCols++;
                }
            if (walkCols == 0) L.LogError("no walk mesh in the bundle: she can't be boarded");
            var spot = peg.walk.transform.position + JollyPlugin.I.WalkOffset.Value;
            b.walkRoot.transform.position = FreeWalkSpot(spot, peg.walk.transform.rotation, new Vector3(beam + 2f, 4f, length + 2f));

            // ---- embark trigger (tag EmbarkCol: the player and items both use it)
            var pemb = peg.boat.GetComponentInChildren<BoatEmbarkCollider>(true);
            var emb = new GameObject("embark_col"); emb.layer = pemb != null ? pemb.gameObject.layer : peg.boat.layer; emb.tag = "EmbarkCol";
            emb.transform.SetParent(b.world, false);
            var box = emb.AddComponent<BoxCollider>(); box.isTrigger = true;
            Bounds eb = EmbarkBounds(found, vis.transform, hullBounds);
            // the box lives in world-boat axes: map the bundle-frame bounds through the model's turn
            emb.transform.localRotation = b.model.localRotation;
            box.center = eb.center; box.size = eb.size;
            var ec = emb.AddComponent<BoatEmbarkCollider>(); ec.walkCollider = b.walkRoot.transform;

            // ---- oars (seated rowing): a button over thwart 1
            if (b.seat != null && b.oarP != null && b.oarS != null)
            {
                // 0.9.42.3 (owner 28 Nov 23:27 UTC): the oars themselves are the button (one per oar), not a box over the thwart
                var pbtn = peg.boat.GetComponentInChildren<GoPointerButton>(true);
                var pcol = pbtn != null ? pbtn.GetComponent<Collider>() : null;
                b.oars = b.root.AddComponent<JollyOars>();
                int made = 0;
                if (b.oars != null)
                {
                    b.oars.boat = b;
                    foreach (var o in b.oarParts)
                    {
                        if (o.t == null) continue;
                        var rs = o.t.GetComponentsInChildren<Renderer>(true); if (rs.Length == 0) continue;
                        var lb = LocalBounds(o.t, rs);
                        var go = o.t.gameObject; if (pbtn != null) go.layer = pbtn.gameObject.layer;
                        var bc = go.AddComponent<BoxCollider>(); bc.center = lb.center; bc.size = lb.size + Vector3.one * 0.08f; bc.isTrigger = true;   // 0.2.2 (L 21:00Z, PC log: touching a solid oar box took the player off her, 17 times): a trigger
                        // 0.2.2 (Swan Alpha 1.8, L 13 Dec 20:59Z: "the oar interaction point is off, the oars are difficult to select"): the oars lie
                        // inside her convex hull collider, which the pointer ray hit first. Each oar's box now reaches 5 cm over the top of hull_col
                        // along her up axis, so a look down into her finds the oar box before the hull; 0.6 m across the oar, so it is in reach from a thwart (PC: the oars on the bottom
                        // boards were beyond the game's 1.8 m reach unless looking 60 deg down).
                        if (b.hullCol != null && b.hullCol.sharedMesh != null)
                            try
                            {
                                var hb = b.hullCol.sharedMesh.bounds; var upW = b.root.transform.up;
                                var topW = b.hullCol.transform.TransformPoint(new Vector3(hb.center.x, hb.max.y, hb.center.z)) + upW * 0.05f;
                                var upL = go.transform.InverseTransformDirection(upW).normalized; int ax = 0;
                                for (int k = 1; k < 3; k++) if (Mathf.Abs(upL[k]) > Mathf.Abs(upL[ax])) ax = k;
                                if (Mathf.Abs(upL[ax]) > 0.9f)
                                {
                                    float tL = go.transform.InverseTransformPoint(topW)[ax], lo = bc.center[ax] - bc.size[ax] * 0.5f, hi = bc.center[ax] + bc.size[ax] * 0.5f;
                                    if (upL[ax] > 0f) hi = Mathf.Max(hi, tL); else lo = Mathf.Min(lo, tL);
                                    var c = bc.center; var z = bc.size; c[ax] = (lo + hi) * 0.5f; z[ax] = hi - lo;
                                    int a1 = (ax + 1) % 3, a2 = (ax + 2) % 3, wa = z[a1] < z[a2] ? a1 : a2;   // across the oar: 0.6 m, so it is found from a thwart
                                    z[wa] = Mathf.Max(z[wa], 0.6f / Mathf.Max(1e-4f, go.transform.lossyScale[wa])); bc.center = c; bc.size = z;
                                    L.LogInfo(string.Format(CultureInfo.InvariantCulture, "oar {0}: click box raised over her gunwale - centre {1}, size {2}", go.name, bc.center.ToString("F3"), bc.size.ToString("F3")));
                                }
                                else L.LogInfo("oar " + go.name + ": not level in her frame - click box left on the oar");
                            }
                            catch (Exception e) { L.LogWarning("oar " + go.name + " click box: " + e.Message); }
                        if (go.GetComponent<Renderer>() == null)
                        {   // GoPointerButton requires a Renderer. 0.1.4 (L 11 Dec 19:37Z, 20:31Z: the oars highlight, both together - one click
                            // works them as a pair): the hover glow outlines both oars' meshes at rest (renderer off; the game's glow draws hidden
                            // renderers), else this oar's box
                            var gmf = go.AddComponent<MeshFilter>(); var gmr = go.AddComponent<MeshRenderer>(); gmr.sharedMaterials = JollyPlugin.GlowMats(); gmr.enabled = false;
                            try
                            {
                                var ci = new List<CombineInstance>();
                                foreach (var oo in b.oarParts) if (oo.t != null) foreach (var cmf in oo.t.GetComponentsInChildren<MeshFilter>(true)) if (cmf.sharedMesh != null && cmf.sharedMesh.isReadable && !cmf.sharedMesh.name.StartsWith("JOLLY_oar_glow_", StringComparison.Ordinal)) ci.Add(new CombineInstance { mesh = cmf.sharedMesh, transform = go.transform.worldToLocalMatrix * cmf.transform.localToWorldMatrix });
                                var gm = new Mesh { name = "JOLLY_oar_glow_" + go.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                                if (ci.Count > 0) gm.CombineMeshes(ci.ToArray(), true, true);
                                else { var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube); var cm = tmp.GetComponent<MeshFilter>().sharedMesh; Object.Destroy(tmp); gm.CombineMeshes(new[] { new CombineInstance { mesh = cm, transform = Matrix4x4.TRS(lb.center, Quaternion.identity, lb.size) } }, true, true); }
                                gm.RecalculateBounds(); gmf.sharedMesh = gm;
                            }
                            catch (Exception e) { L.LogWarning("oar " + go.name + " glow: " + e.Message); }
                        }
                        var btn = go.AddComponent<JollyOarsButton>();
                        if (btn == null) { L.LogWarning("oar " + go.name + ": Unity would not add the button"); continue; }
                        btn.oars = b.oars; btn.lookText = "oars"; made++;
                    }
                }
                if (b.oars == null || made == 0) L.LogError("rowing off: " + (b.oars == null ? "Unity would not add the rowing component" : "no oar took a button"));
                else L.LogInfo("oars: " + made + " oar button(s) - click an oar to row, click again to stow");
            }
            else L.LogWarning("no seat/oarlock markers: rowing off");

            try { b.tow = JollyTow.Setup(b, peg); } catch (Exception e) { L.LogError("tow line not set up: " + e); }

            if (miss.Count > 0) L.LogWarning("game fields not found (game update?): " + string.Join(", ", miss.ToArray()));
            b.walkRoot.SetActive(true);
            b.PlaceAtStow(peg);
            b.root.SetActive(true);   // Awake runs now, with every field filled in
            L.LogInfo(string.Format(CultureInfo.InvariantCulture, "jolly boat: slot {0}, mass {1:0} kg, {2} probes x{3:0.0}, length {4:0.00} m, beam {5:0.00} m, walk col {6} ({7} colliders)",
                idx, b.data.mass, arr.Length, mult, length, beam, Fmt(b.walkRoot.transform.position), walkCols));
            JollyPlugin.I.StartCoroutine(b.AfterLoad(peg));
            return b;
        }

        internal static Bounds LocalBounds(Transform frame, IEnumerable<Renderer> rs)
        {
            bool any = false; var bb = new Bounds();
            foreach (var r in rs)
            {
                var mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = frame.InverseTransformPoint(r.transform.TransformPoint(c));
                    if (!any) { bb = new Bounds(p, Vector3.zero); any = true; } else bb.Encapsulate(p);
                }
            }
            return any ? bb : new Bounds(new Vector3(0f, 0.4f, 0f), new Vector3(1.8f, 0.8f, 5.5f));
        }

        // the recipe's 'embark' box: a mesh box (its bounds), or an empty whose scale is the box size; else her hull box, raised
        static Bounds EmbarkBounds(Dictionary<string, Transform> found, Transform frame, Bounds hull)
        {
            if (found.TryGetValue("embark", out var e))
            {
                var r = e.GetComponent<Renderer>();
                if (r != null) return LocalBounds(frame, new[] { r });
                var s = e.lossyScale; if (s.x > 0.2f && s.z > 0.5f) return new Bounds(frame.InverseTransformPoint(e.position), s);
            }
            return new Bounds(hull.center + new Vector3(0f, 0.6f, 0f), new Vector3(hull.size.x * 0.95f, hull.size.y + 1.6f, hull.size.z * 0.95f));
        }

        static Vector3 FreeWalkSpot(Vector3 p, Quaternion rot, Vector3 size)
        {
            for (int i = 0; i < 30; i++, p += new Vector3(0f, 0f, -15f))
            {
                var hits = Physics.OverlapBox(p + Vector3.up * size.y * 0.5f, size * 0.5f + Vector3.one * 2f, rot, 1 << 8, QueryTriggerInteraction.Collide);
                if (hits.Length == 0) return p;
            }
            L.LogWarning("no clear walk-col spot found; using the last tried");
            return p;
        }

        // trials: beside Swan, same heading, on the sea
        // ---- 0.1.3: the shipyard Boat part decides whether she exists and where she starts
        int lastOpt = -1; bool following;
        bool held, heldKin, deploying; float lowered; int side; float ignoreAt; JollyStowButton stowBtn;   // 0.1.6: side +1 starboard / -1 port of the swing-out
        internal bool HeldNow => held;   // 0.1.3 davits: griped under the arms (kinematic, carried with Swan) until lowered
        // 0.1.5 (L 11 Dec 21:44Z: "the jolly boat will reject stowing if it has the anchor aboard or the tow line"): the check every stow
        // takes. A player's stow click refuses with the reason; a shipyard change or recovery, which cannot be refused, first casts off the
        // tow line and lets the anchor go from her mount (so nothing is dragged with her)
        // 0.1.5: the tarpaulin shows while she is stowed (griped at the davits, or within 1 m of her mounting on the cradles or skids, in
        // the shipyard or at sea) and nobody is aboard her; launched, crewed or with her tow line out, it is off
        bool coverOn = true;
        internal bool Stowed
        {
            get
            {
                var peg = SwanPlugin.I;
                if (root == null || !root.activeSelf || peg == null || peg.boat == null || peg.BoatOption <= 0) return false;
                if (GameState.currentBoat == world || (oars != null && oars.Seated) || (tow != null && tow.state != JollyTow.State.Stowed)) return false;
                if (held) return lowered < 0.05f;
                return (root.transform.position - peg.BoatStowWorld).sqrMagnitude < 1f;
            }
        }
        void ShowCover()
        {
            if (cover == null) return;
            bool on = Stowed; if (on == coverOn && cover.activeSelf == on) return;
            coverOn = on; cover.SetActive(on); foreach (var t in tholes) if (t != null) t.enabled = !on; L.LogInfo("cover: " + (on ? "on (stowed)" : "off"));
        }
        internal bool CanStow(out string why)
        {
            why = null;
            if (tow != null && tow.state != JollyTow.State.Stowed) why = tow.state == JollyTow.State.Fast ? "her tow line is made fast - cast it off first" : "her tow line is out - stow it first";
            else if (SwanAnchorKit.SlungOn(anchorMount)) why = "the anchor is stowed in her - take it out first";
            else if (root != null) foreach (var an in Object.FindObjectsOfType<Anchor>())
                    if (an != null && an.held == null && (an.transform.position - root.transform.position).sqrMagnitude < 9f && an.transform.position.y > root.transform.position.y - 0.2f) { why = "an anchor is aboard her - take it out first"; break; }
            return why == null;
        }
        internal void ClearForStow(string by)
        {
            if (CanStow(out var why)) return;
            tow?.Stow("cast off (" + by + ")");
            if (anchorMount != null && anchorMount.cols != null)
                foreach (var k in Object.FindObjectsOfType<SwanAnchorKit>()) if (k != null && k.SlungAt == anchorMount) k.Unmount("her " + by);
            L.LogInfo("jolly boat: cleared before " + by + " (" + why + ")");
        }
        // her mounting: the option's boat_stow_centre (or stowed_boat_root) in Swan's axes, square with Swan. On the deck cradles and
        // skid beams she rests on them (a free body, moving with her); at the stern davits she is held griped under the arms (Lead 14,
        // 21:02Z) and lowered to the water when someone sits at her oars, then let go.
        internal void PlaceAtStow(SwanPlugin peg)
        {
            if (peg == null || peg.boat == null || root == null) return;
            ClearForStow("her mounting");
            var pt = peg.boat.transform; var pos = peg.BoatStowWorld; Quaternion rot;
            var rb = root.GetComponent<Rigidbody>(); var prb = peg.boat.GetComponent<Rigidbody>();
            // 0.1.6: held (kinematic, carried with Swan) on every mounting, not only the davits: a free body on the cradles or skids had
            // nothing under her (Swan's decks are walk colliders in their own space), so the game's horizon kept her kinematic where she was put
            rot = peg.BoatStowRotWorld; held = true; lowered = 0f; side = 0; deploying = false; if (rb != null) { rb.isKinematic = true; heldKin = true; }
            if (peg.BoatOption != 3) pos += pt.up * 0.03f;
            IgnoreSwan(true);
            root.transform.position = pos; root.transform.rotation = rot;
            if (rb != null && !rb.isKinematic) { rb.velocity = prb != null ? prb.GetPointVelocity(pos) : Vector3.zero; rb.angularVelocity = prb != null ? prb.angularVelocity : Vector3.zero; }
            L.LogInfo("jolly boat: at her mounting (" + (peg.BoatOption == 1 ? "deck cradles; click a side's lashings to swing her out" : peg.BoatOption == 2 ? "skid beams; click a side's lashings to swing her out" : peg.BoatOption == 3 ? "griped under the stern davits; click her lashings to lower her" : "?") + ")");
        }
        void Release()
        {
            if (!held) return; held = false; deploying = false;
            var rb = root != null ? root.GetComponent<Rigidbody>() : null;
            if (rb != null && heldKin) { rb.isKinematic = false; var prb = SwanPlugin.I?.boat?.GetComponent<Rigidbody>(); if (prb != null) { rb.velocity = prb.GetPointVelocity(rb.position); rb.angularVelocity = Vector3.zero; } }
            heldKin = false;
            IgnoreSwan(false);
        }
        // 0.1.6: while she is held on (or swung from) her mounting she sits inside Swan's capsule and hull colliders: no contacts between the two
        // (else Swan is shoved by a kinematic body, and every contact rang her impact sounds). Unity drops an ignore when a collider is
        // switched off and on, so it is set again every half second while held; let go beside her, contacts come back
        Collider[] ignMine, ignHers; int ignHierA = -1, ignHierB = -1; bool ignOn, yardWasOpen;
        void IgnoreSwan(bool on)
        {
            var peg = SwanPlugin.I; if (root == null || peg == null || peg.boat == null) return;
            // Release 1.0.1 (L 14 Dec 01:55Z: "That regular hitch is the issue"): both boats' colliders were collected and every pair set every
            // 0.5 s while she is held; now collected once and set again only when either hierarchy changes or the shipyard is open (its option
            // switches turn colliders off and on, which clears their ignore pairs); a let-go (on false) always applies
            int ha = SwanPlugin.ColGen, hb = ha;   // Release 1.0.1 (PC review): change counter, not hierarchyCount (that counts the whole shifting world)
            bool fresh = ignMine == null || ha != ignHierA || hb != ignHierB || GameState.currentShipyard != null || yardWasOpen;
            yardWasOpen = GameState.currentShipyard != null;
            if (!fresh && on && ignOn) { ignoreAt = Time.time + 0.5f; return; }
            if (fresh)
            {
                ignMine = root.GetComponentsInChildren<Collider>(true).Where(c => c != null && !c.isTrigger).ToArray();
                ignHers = peg.boat.GetComponentsInChildren<Collider>(true).Where(c => c != null && !c.isTrigger).ToArray();
                ignHierA = ha; ignHierB = hb;
            }
            ignOn = on;
            var mine = ignMine; var hers = ignHers;
            foreach (var a in mine) foreach (var b in hers) if (a != null && b != null && a.enabled && b.enabled && a.gameObject.activeInHierarchy && b.gameObject.activeInHierarchy) Physics.IgnoreCollision(a, b, on);
            ignoreAt = Time.time + 0.5f;
        }
        // her mounting's side points (jolly_spawn_port / _stbd, Swan space): where she is set in the water beside Swan
        Vector3 SideLocal(SwanPlugin peg, int sd)
        {
            var st = peg.BoatStowLocal;
            if (peg.BoatInfoLocal(sd > 0 ? "jolly_spawn_stbd" : "jolly_spawn_port", out var v)) return v;
            return new Vector3(sd * 7.03f, -0.256f, st.z);
        }
        // physics frames: carried at the davit arms; once someone sits at her oars she is lowered (0.6 m/s) to her waterline, then let go
        bool yardChanged;   // 0.1.9: the Boat part was browsed while the shipyard was open
        internal void Hold()
        {
            var peg = SwanPlugin.I;
            if (!held || root == null || !root.activeSelf || peg == null || peg.boat == null) return;
            if (peg.BoatOption <= 0) { if (GameState.currentShipyard != null) { yardChanged = true; return; } Release(); return; }   // 0.1.9 (L 13 Dec 08:27Z, davits): never let go while the shipyard is open (browsing "(no boat)"); FollowShipyard settles it on leaving
            if (Time.time >= ignoreAt) IgnoreSwan(true);
            var pt = peg.boat.transform; var rot = peg.BoatStowRotWorld; var rb = root.GetComponent<Rigidbody>();
            if (rb != null && !rb.isKinematic) rb.isKinematic = true;
            if (deploying) lowered += 0.6f * Time.fixedDeltaTime;   // 0.1.8: only the lashings launch her (sitting at her oars no longer does)
            Vector3 pos; bool done;
            if (peg.BoatOption == 3)
            {   // davits: straight down from the arms to her waterline
                var top = peg.BoatStowWorld; float drop = top.y - (SeaLevel() - data.draught);
                pos = top - pt.up * Mathf.Min(lowered, Mathf.Max(0f, drop)); done = lowered >= drop;
            }
            else
            {   // 0.1.6 cradles / skid beams: hoisted 1.2 m clear of her mounting, swung out athwartships to her side point (to leeward: the lower side), lowered to her waterline
                var stL = peg.BoatStowLocal + Vector3.up * 0.03f;
                if (side == 0)
                {
                    if (lowered <= 0f) { pos = peg.SwanPointWorld(stL); MoveHeld(rb, pos, rot); return; }
                    float yp = peg.SwanPointWorld(SideLocal(peg, -1)).y, ys = peg.SwanPointWorld(SideLocal(peg, 1)).y; side = ys < yp ? 1 : -1;
                    L.LogInfo("jolly boat: swung out to " + (side > 0 ? "starboard" : "port") + " (the lee side)");
                }
                const float lift = 1.2f;
                var sideL = SideLocal(peg, side);
                var a = stL + Vector3.up * lift; var bL = new Vector3(sideL.x, a.y, sideL.z);
                float s1 = lift, s2 = (bL - a).magnitude;
                var bW = peg.SwanPointWorld(bL); float s3 = Mathf.Max(0f, bW.y - (SeaLevel() - data.draught));
                float d = lowered;
                if (d < s1) pos = peg.SwanPointWorld(Vector3.Lerp(stL, a, d / s1));
                else if (d < s1 + s2) pos = peg.SwanPointWorld(Vector3.Lerp(a, bL, (d - s1) / Mathf.Max(s2, 1e-3f)));
                else pos = bW - pt.up * Mathf.Min(d - s1 - s2, s3);
                done = d >= s1 + s2 + s3;
            }
            MoveHeld(rb, pos, rot);
            if (done) { Release(); L.LogInfo(peg.BoatOption == 3 ? "jolly boat: lowered from the davits and let go" : "jolly boat: swung out and lowered beside her, let go"); }
        }
        void MoveHeld(Rigidbody rb, Vector3 pos, Quaternion rot)
        {
            if (rb != null && rb.isKinematic) { rb.MovePosition(pos); rb.MoveRotation(rot); } else { root.transform.position = pos; root.transform.rotation = rot; }
        }
        // 0.1.6: the hoist-in click: a box over her empty mounting on Swan, live while she is afloat within reach of it
        static void Say(string s) { try { NotificationUi.instance.ShowNotification(s); } catch { JollyPlugin.L.LogInfo(s); } }
        internal const float HoistReach = 15f;
        // 0.1.8 (L 13 Dec 07:21Z: "no interaction point to deploy the jolly boat. It should be the lashings, stored or deployed, split between port
        // and starboard. For the davits, just the lashings with no direction (it only goes down), the hanging lashings to bring it up"): Swan's
        // lashing click boxes call these. Cradles / skid beams: the securing lashings on a side swing her out to that side; davits: any lashing
        // lowers her. Once she is away the hanging lashings hoist her in (HoistIn)
        internal void Deploy(int sd, string by)
        {
            var peg = SwanPlugin.I; if (peg == null || peg.boat == null || root == null || !root.activeSelf) return;
            if (!held) { HoistIn(); return; }
            if (deploying || lowered > 0f) { Say("The jolly boat is already going out."); return; }
            if (GameState.currentBoat == world) { Say("Get out of the jolly boat first."); return; }
            if (peg.BoatOption != 3) side = sd >= 0 ? 1 : -1;
            deploying = true; L.LogInfo("jolly boat: lashings cast off (" + by + ") - " + (peg.BoatOption == 3 ? "lowering from the davits" : "swinging out to " + (side > 0 ? "starboard" : "port")));
        }
        internal void HoistIn()
        {
            var peg = SwanPlugin.I; if (peg == null || peg.boat == null || root == null || !root.activeSelf || held) return;
            if (GameState.currentBoat == world || (oars != null && oars.Seated)) { Say("Get out of the jolly boat first."); return; }
            if ((root.transform.position - peg.BoatStowWorld).magnitude > HoistReach) { Say("The jolly boat is too far off to hoist in - bring her alongside."); return; }
            if (!CanStow(out var why)) { Say("The jolly boat can't be hoisted in: " + why + "."); return; }
            PlaceAtStow(peg); Say("Jolly boat hoisted in and stowed."); L.LogInfo("jolly boat: hoisted in by hand");
        }
        bool stowBtnFailed;
        void StowButtonTick()
        {
            var peg = SwanPlugin.I; if (peg == null || peg.boat == null) return;
            if (stowBtn == null)
            {
                var go = new GameObject("JB_hoist_in"); go.transform.SetParent(peg.boat.transform, false);
                var bx = go.AddComponent<BoxCollider>(); bx.isTrigger = true; bx.size = new Vector3(1.9f, 1.2f, 5.5f); bx.center = new Vector3(0f, 0.6f, 0f); bx.enabled = false;
                // 0.1.7 (Player.log 13 Dec: "Adding component failed ... 'JB_hoist_in'" x29372): GoPointerButton needs a Renderer on its object;
                // a hidden one with a one-point mesh (no glow) is given first, and a failed add is not retried every frame
                if (stowBtnFailed) return;
                var nm = new Mesh { name = "JB_no_glow" }; nm.vertices = new[] { Vector3.zero, Vector3.zero, Vector3.zero }; nm.triangles = new[] { 0, 1, 2 }; nm.RecalculateBounds();
                // 0.2.5 (L 14 Dec 00:06Z: "make sure the boat deploy and stow interactions have highlights"): the hidden renderer draws her
                // own hull where she will sit (her meshes in her root's frame; the button stands at her stowed pose), so the hover glow shows it
                try
                {
                    var ci = new List<CombineInstance>();
                    if (root != null) foreach (var cmf in root.GetComponentsInChildren<MeshFilter>(true)) if (cmf != null && cmf.sharedMesh != null && cmf.sharedMesh.isReadable && cmf.GetComponent<MeshRenderer>() != null && !cmf.sharedMesh.name.StartsWith("JOLLY_oar_glow_", StringComparison.Ordinal)) ci.Add(new CombineInstance { mesh = cmf.sharedMesh, transform = root.transform.worldToLocalMatrix * cmf.transform.localToWorldMatrix });
                    if (ci.Count > 0) { var gm = new Mesh { name = "JB_hoist_in_glow", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; gm.CombineMeshes(ci.ToArray(), true, true); gm.RecalculateBounds(); nm = gm; L.LogInfo("jolly boat: hoist-in glow traces her hull (" + ci.Count + " meshes)"); }
                }
                catch (Exception e) { L.LogWarning("hoist-in glow: " + e.Message); }
                go.AddComponent<MeshFilter>().sharedMesh = nm; var nr = go.AddComponent<MeshRenderer>(); nr.sharedMaterials = JollyPlugin.GlowMats(); nr.enabled = false;
                stowBtn = go.AddComponent<JollyStowButton>(); if (stowBtn == null) { stowBtnFailed = true; L.LogWarning("jolly boat: Unity would not add the hoist-in button"); Object.Destroy(go); return; }
                L.LogInfo("jolly boat: hoist-in button made");
                stowBtn.boat = this; stowBtn.box = bx; stowBtn.lookText = "hoist in the jolly boat";
                foreach (var t in peg.boat.GetComponentsInChildren<GoPointerButton>(true)) if (t != null && t != stowBtn && t.gameObject.layer != 0) { go.layer = t.gameObject.layer; break; }
            }
            bool live = root != null && root.activeSelf && !held && peg.BoatOption > 0 && (root.transform.position - peg.BoatStowWorld).sqrMagnitude < HoistReach * HoistReach;
            if (stowBtn.box.enabled != live) stowBtn.box.enabled = live;
            if (live) { stowBtn.transform.position = peg.BoatStowWorld; stowBtn.transform.rotation = peg.BoatStowRotWorld; }
        }
        void Hide(string why)
        {
            if (root == null || !root.activeSelf) return;
            try { tow?.Stow(null); oars?.StandUp(); if (GameState.currentBoat == world) ForceDisembark(); } catch (Exception e) { L.LogWarning("jolly boat: " + e.Message); }
            if (save != null) save.extraSetting = false;                             // saved as not purchased: her old place is not loaded again
            Release(); root.SetActive(false); if (walkRoot != null) walkRoot.SetActive(false);
            L.LogInfo("jolly boat: put away (" + why + ")");
        }
        // 0.2.5 (L 14 Dec 00:11Z: "selling it and rebuying at the shipyard needs to be a fresh boat"): dry, sound and afloat
        internal void MakeNew(string why)
        {
            var dmg = root != null ? root.GetComponent<BoatDamage>() : null; if (dmg == null) return;
            bool was = dmg.sunk || dmg.waterLevel > 0.01f;
            dmg.waterLevel = 0f; dmg.hullDamage = 0f; dmg.oakum = 0f; dmg.waterIntakeChunk = 0f; dmg.sunk = false;
            if (was) L.LogInfo("jolly boat: made new (" + why + ")");
        }
        // a confirmed shipyard order that buys her (from no boat to a mounting), even sold and bought again in one visit: made new on leaving
        int? confirmedOpt; bool boughtInYard;
        internal void OrderConfirmed(int now)
        {
            int prior = confirmedOpt ?? lastOpt; if (prior <= 0 && now > 0) boughtInYard = true; confirmedOpt = now;
        }
        void Show()
        {
            if (root == null || root.activeSelf) return;
            if (save != null) save.extraSetting = true;
            MakeNew("bought");
            if (walkRoot != null) walkRoot.SetActive(true); root.SetActive(true);
        }
        // each frame once the load is in: a change of the Boat part (bought, changed or removed at the shipyard) shows, moves or puts her away
        internal void FollowShipyard()
        {
            var peg = SwanPlugin.I;
            if (!following || peg == null || peg.boat == null || GameState.currentlyLoading || GameState.recovering || !GameState.playing || GameState.currentShipyard != null) return;   // never while the shipyard is open: browsing or a cancelled order changes nothing
            int o = peg.BoatOption; confirmedOpt = null;
            var dm = root != null ? root.GetComponent<BoatDamage>() : null;
            if (o > 0 && (boughtInYard || (o != lastOpt && dm != null && dm.sunk))) { boughtInYard = false; MakeNew(o == lastOpt ? "sold and bought again at the shipyard" : "bought or moved at the shipyard"); if (o == lastOpt) { Show(); PlaceAtStow(peg); yardChanged = false; return; } }
            boughtInYard = false;
            if (o == lastOpt)
            {   // 0.1.9: the same mounting as before the visit, but the yard was browsed: held on it again if she came loose
                if (yardChanged) { yardChanged = false; if (o > 0 && !held) { Show(); PlaceAtStow(peg); L.LogInfo("jolly boat: back on her mounting after the shipyard"); } }
                return;
            }
            lastOpt = o; yardChanged = false;
            if (o <= 0) { Hide("shipyard: (no boat)"); return; }
            Show(); PlaceAtStow(peg);
        }

        // a first trial (no saved place): once the save is in, put her beside Swan where Swan now is
        IEnumerator AfterLoad(SwanPlugin peg)
        {
            while (GameState.currentlyLoading || !GameState.playing) yield return new WaitForSeconds(0.5f);
            yield return new WaitForSeconds(2f);
            bool loaded = Get(save, "loaded") is bool lb && lb;
            // SaveableObject.Load clears BoatLocalItems.itemsLoaded; with no items saved aboard nothing sets it again, and physics waits
            // for 10 kinematic fixed frames counted only while it is set (game boats have counted them before the load; she may not have)
            var li = root.GetComponent<BoatLocalItems>();
            if (li != null && !li.HasLocalItems() && !(Get(li, "itemsLoaded") is bool il && il)) { li.SetItemsLoaded(true); L.LogInfo("jolly boat: no items saved aboard, physics released"); }
            if (!loaded && peg.boat != null && peg.BoatJolly) { PlaceAtStow(peg); L.LogInfo("jolly boat: not in the save, put at her mounting at " + Fmt(root.transform.position - FloatingOriginManager.instance.outCurrentOffset)); }
            else if (loaded) L.LogInfo("jolly boat: loaded from the save at " + Fmt(root.transform.position - FloatingOriginManager.instance.outCurrentOffset));
            if (loaded && peg.boat != null && peg.BoatOption > 0 && (root.transform.position - peg.BoatStowWorld).sqrMagnitude < 2.5f * 2.5f) PlaceAtStow(peg);   // saved on her mounting: held again (0.1.6: every mounting)
            lastOpt = peg.BoatOption; following = true;
            if (!peg.BoatJolly) Hide("the shipyard Boat part is (no boat)");
            else { tow?.Restore(); if (loaded) try { tow?.RestoreAnchor(); } catch (Exception e) { L.LogWarning("anchor sling: " + e.Message); } }   // 0.1.5: made fast again if it was saved fast and she is still within reach; 0.2.4: the anchor slung again
        }

        internal IEnumerator ReturnAfterRecovery()
        {
            while (!GameState.recovering) yield return null;
            while (GameState.recovering || GameState.currentlyLoading) yield return new WaitForSeconds(0.5f);
            yield return new WaitForSeconds(1f);
            var peg = SwanPlugin.I; if (peg == null || peg.boat == null) yield break;
            MakeNew("recovery");
            if (!root.activeSelf) yield break;
            PlaceAtStow(peg);   // 0.1.3: back on her mounting
            L.LogInfo("recovery: jolly boat brought back to her mounting");
        }

        internal void ForceDisembark()
        {
            var e = Object.FindObjectOfType<PlayerEmbarkerNew>();
            var m = e != null ? AccessTools.Method(typeof(PlayerEmbarkerNew), "PlayerDisembark") : null;
            if (m != null) { m.Invoke(e, null); L.LogInfo("recovery: player taken off the jolly boat first"); }
        }

        internal void Tick()
        {
            if (root == null) return;
            var p = ProbesT != null ? root.GetComponent(ProbesT) : null;
            FollowShipyard();
            ShowCover();
            try { StowButtonTick(); } catch (Exception e) { L.LogWarning("hoist-in button: " + e.Message); }
            if (p != null) { var miss = new List<string>(); Set(p, "_dragInWaterForward", JollyPlugin.I.ForwardDrag.Value, miss); Set(p, "_dragInWaterRight", JollyPlugin.I.SideDrag.Value, miss); }
        }
    }

    // seated rowing (JB013/JB020; L 28 Nov "oars only for now"): click the oars to sit at thwart 1 facing forward.
    // W/S pull/back both oars; A/D pull one side and back the other to turn; Space stands up. Push at the oarlocks, falling off
    // toward MaxRowSpeed, as the game's oar item does (ShipItemOar.OnAltHeld); plain rowing costs nothing; the sprint costs water (owner 28 Nov).
    public class JollyOars : MonoBehaviour   // 0.9.42.1: public (internal: AddComponent gave null on L's PC, 28 Nov 20:2x UTC)
    {
        internal JollyBoat boat;
        internal bool seated;
        float inP, inS, phase, turnIn;
        Rigidbody rb;
        internal class Oar { public Transform t; public Vector3 restP, rowP; public Quaternion restQ, rowQ; public bool port; }

        // the oars: stowed on the bottom boards at rest (JB020); in the tholes when seated (JB015, the Lead's rowing pose); a stroke
        // is a sweep about the thole (boat up), 25 deg each way, a little lift on the return
        void Pose(bool row)
        {
            foreach (var o in boat.oarParts) if (o.t != null) { o.t.localPosition = row ? o.rowP : o.restP; o.t.localRotation = row ? o.rowQ : o.restQ; }
        }
        void Stroke()
        {
            foreach (var o in boat.oarParts)
            {
                if (o.t == null) continue;
                float pull = o.port ? inP : inS; if (pull == 0f) continue;
                float sweep = Mathf.Sin(phase) * 25f * Mathf.Sign(pull), lift = Mathf.Max(0f, Mathf.Cos(phase)) * 6f;
                o.t.localRotation = Quaternion.AngleAxis(o.port ? -sweep : sweep, Vector3.up) * Quaternion.AngleAxis(o.port ? lift : -lift, Vector3.forward) * o.rowQ;
            }
        }

        void Awake() { rb = GetComponent<Rigidbody>(); }

        JollyOarsButton holder; float sittingSince; bool eyeLogged, sprinting;
        internal bool Seated => seated;
        internal float Pull => seated ? (inP + inS) * 0.5f : 0f;
        internal bool Rowing => seated && (Mathf.Abs(inP) > 0.01f || Mathf.Abs(inS) > 0.01f || turnIn != 0f);   // 0.2.3: any oar input   // 0.1.5: forward rowing, -1..1 (the tow pull reads it)
        internal void SitDown(JollyOarsButton by = null)
        {
            if (seated || GameState.currentBoat != boat.world || GameState.inBed || GameState.currentShipyard != null) { if (by != null) by.Release(); return; }
            holder = by; sittingSince = Time.time; offSince = -1f;
            seated = true; eyeLogged = false; Refs.SetPlayerControl(false); phase = 0f; Pose(true);
            JollyPlugin.L.LogInfo("at the oars");
        }

        float offSince = -1f;
        internal void StandUp(string why = "")
        {
            if (!seated) return;
            seated = false; sprinting = false; inP = inS = turnIn = 0f; Refs.SetPlayerControl(true); Pose(false);
            var h = holder; holder = null; if (h != null) h.Release();
            JollyPlugin.L.LogInfo("left the oars" + (why.Length > 0 ? " (" + why + ")" : ""));
        }

        void Update()
        {
            if (!seated) return;
            // 0.2.2 (Swan Alpha 1.8, L 13 Dec 21:00Z: "it briefly works then kicks you off the controls"): a lost sticky click or a change of
            // current boat must last 0.5 s before she stands the player up (a one-frame flicker no longer does), and the reason is logged
            bool offBoat = GameState.currentBoat != boat.world, dropped = holder != null && !holder.Held && Time.time - sittingSince > 0.2f;
            if (dropped) { if (offSince < 0f) offSince = Time.time; } else offSince = -1f;   // 0.2.3: the grace is for a dropped click only; off the boat stands them up at once
            string why = GameState.recovering ? "recovering" : GameState.sleeping ? "sleeping" : GameState.inBed ? "in bed" : Input.GetKeyDown(KeyCode.Space) ? "Space"
                : offBoat ? "current boat is " + (GameState.currentBoat != null ? GameState.currentBoat.name : "none") : offSince >= 0f && Time.time - offSince >= 0.5f ? "the oars click let go" : null;
            if (why != null) { offSince = -1f; StandUp(why); return; }
            float fwd = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
            float turn = ((Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f)) * JollyPlugin.I.TurnAssist.Value; turnIn = Mathf.Clamp(turn, -1f, 1f);
            inP = Mathf.Clamp(fwd + turn, -1f, 1f); inS = Mathf.Clamp(fwd - turn, -1f, 1f);
            if (inP != 0f || inS != 0f)
            {
                // 0.9.42.5 sprint (owner 28 Nov 23:42 UTC: 'a "sprint" function that dehydrates the player and makes the boat row and move a
                // little faster'): Shift held while pulling, and water left
                bool sp = (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) && PlayerNeeds.water > 10f;
                if (sp != sprinting) { sprinting = sp; JollyPlugin.L.LogInfo(sp ? "sprint" : "sprint off"); }
                float th = sprinting ? JollyPlugin.I.SprintThirst.Value : 1f;
                phase += Time.deltaTime * Mathf.PI * 2f / (sprinting ? 1.0f : 1.5f); Stroke();   // a stroke every 1.5 s, 1.0 s sprinting (0.9.42.6)
                // owner 28 Nov 23:44 UTC: "rowing should not copy the effects of using an oar ... It should not remove nutrition, and only a
                // "sprint" should remove hydration": plain rowing costs nothing; the sprint costs water only
                if (sprinting) { PlayerNeeds.water -= Time.deltaTime * 0.4f * th; PlayerNeedsMinibar.instance?.ShowMinibars(1f, waterOnly: true); }
            }
        }

        void LateUpdate()
        {
            if (!seated || boat.seat == null || Refs.charController == null) return;
            // 0.2.3 (L 13 Dec 22:44Z: "grabbing the oars teleports you here (you fall after a moment)"; PC log: disembarked by the anchor's
            // touch, then for 0.5 s the seat put the now world-space player on her walk copy, about 200 m up): never moved off the boat
            if (GameState.currentBoat != boat.world) return;
            // keep the player on thwart 1, facing forward, in walk-col space (PlayerEmbarkerNew maps it back to the boat)
            var local = boat.world.InverseTransformPoint(boat.seat.position);
            var ctl = Refs.charController.transform;   // the controller's object (OVRPlayerController sits on it too)
            // 0.9.42.5: 0.9.42.4 put the controller's origin 0.55 m over the thwart, which left the eye higher than standing. Now the eye is
            // placed: the camera's own height over the controller (head height, bob, crouch) is measured each frame and taken off
            var up = boat.walkRoot.transform.up; var cam = Camera.main != null ? Camera.main.transform : null;
            float eye = cam != null && cam.IsChildOf(ctl) ? Vector3.Dot(cam.position - ctl.position, up) : 0f;
            ctl.position = boat.walkRoot.transform.TransformPoint(local) + up * (JollyPlugin.I.SeatRaise.Value - eye);
            if (!eyeLogged && cam != null) { eyeLogged = true; JollyPlugin.L.LogInfo(string.Format(CultureInfo.InvariantCulture, "seated: eye {0:0.00} m over the thwart (camera {1:0.00} m over the controller{2})", JollyPlugin.I.SeatRaise.Value, eye, cam.IsChildOf(ctl) ? "" : "; camera not under the controller, offset 0")); }
            ctl.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(boat.walkModel.forward, Vector3.up), Vector3.up);
        }

        void FixedUpdate()
        {
            if (!seated || rb == null || rb.isKinematic || boat.oarP == null || boat.oarS == null) return;
            // the push falls off with speed in the direction it pushes (ShipItemOar: InverseLerp(maxBoatSpeed, 0, speed)); backing water
            // against her way is never cut
            float vf = Vector3.Dot(rb.velocity, transform.forward), dir = Mathf.Sign(inP + inS);
            bool sp = sprinting && (inP != 0f || inS != 0f);
            float vmax = JollyPlugin.I.MaxRowSpeed.Value * (sp ? JollyPlugin.I.SprintSpeed.Value : 1f);
            float fall = dir * vf > 0f ? Mathf.InverseLerp(vmax, 0f, Mathf.Abs(vf)) : 1f;
            float half = JollyPlugin.I.RowForce.Value * (sp ? JollyPlugin.I.SprintForce.Value : 1f) * 0.5f * fall;
            if (inP != 0f) rb.AddForceAtPosition(transform.forward * half * inP, boat.oarP.position);
            if (inS != 0f) rb.AddForceAtPosition(transform.forward * half * inS, boat.oarS.position);
            // 0.9.42.6: extra turning, a yaw torque of (TurnBoost - 1) x the oars' own couple (each oar's push x its thole's distance off her middle line)
            if (turnIn != 0f && JollyPlugin.I.TurnBoost.Value > 1f)
            {
                float arm = Mathf.Abs(transform.InverseTransformPoint(boat.oarS.position).x - transform.InverseTransformPoint(boat.oarP.position).x) * 0.5f;
                float baseHalf = JollyPlugin.I.RowForce.Value * (sp ? JollyPlugin.I.SprintForce.Value : 1f) * 0.5f;
                rb.AddTorque(transform.up * (turnIn * 2f * baseHalf * arm * (JollyPlugin.I.TurnBoost.Value - 1f)), ForceMode.Force);
            }
        }

        void OnDisable() { StandUp(); }
    }

    public class JollyOarsButton : GoPointerButton   // 0.9.42.1: public, like every component of Swan's own
    {
        internal JollyOars oars;
        // 0.9.42.3 (owner 28 Nov 23:27 UTC): "Clicking the oars will be what activates the oars, dropping them stows them ... The oars will
        // seat the player and lock them centered, similar to grabbing the wheel": a sticky click like the game's wheel; the next click
        // lets go (GoPointer releases the sticky button), and letting go stows the oars and stands the player up
        public override void OnActivate(GoPointer activatingPointer)
        {
            if (oars == null || oars.Seated) return;
            if (activatingPointer != null) StickyClick(activatingPointer);
            oars.SitDown(this);
        }
        internal bool Held => IsStickyClicked();
        internal void Release() { if (IsStickyClicked()) UnStickyClick(); }
    }

    // 0.9.42.3: form stability and roll damping the float-point grid cannot give her, and a capsized, empty boat is righted
    public class JollyRighting : MonoBehaviour
    {
        Rigidbody rb; float overSince = -1f;
        public Vector3 size;   // her hull box (beam, depth, length), her root axes
        void Awake() { rb = GetComponent<Rigidbody>(); }
        // 0.1.5 (L 11 Dec 22:08Z: "it took a small nudge and capsized immediately"): Unity works her inertia out from her colliders
        // until it is set; boarding sets her capsule's radius to 0 and SwanHullCols then switches hull_col off, which leaves the body
        // with no collider to work it from (Unity's fallback is about 1 kg m^2 per axis), so her righting and float forces spun her
        // over in a frame or two. Her inertia is now fixed from her hull box and mass, whatever her colliders do
        int resets; bool quiet;   // 0.1.9
        void Start() { FixInertia(); }
        internal void FixInertia()
        {
            if (rb == null || size.sqrMagnitude < 1e-4f) return;
            var before = rb.inertiaTensor; float m = rb.mass, b2 = size.x * size.x, h2 = size.y * size.y, l2 = size.z * size.z;
            rb.inertiaTensor = new Vector3(m * (h2 + l2) / 12f, m * (b2 + l2) / 12f, m * (b2 + h2) / 12f);   // pitch (x), yaw (y), roll (z)
            rb.inertiaTensorRotation = Quaternion.identity;
            if (quiet) return;
            JollyPlugin.L.LogInfo(string.Format(CultureInfo.InvariantCulture, "stability: inertia fixed at pitch {0:0} / yaw {1:0} / roll {2:0} kg m^2 (from colliders it was {3:0.0} / {4:0.0} / {5:0.0}); righting arm {6:0.00} m, roll damping {7:0.0}, centre of mass {8:0.00} m",
                rb.inertiaTensor.x, rb.inertiaTensor.y, rb.inertiaTensor.z, before.x, before.y, before.z, JollyPlugin.I.RightingArm.Value, JollyPlugin.I.RollDamping.Value, JollyPlugin.I.ComHeight.Value));
        }
        void FixedUpdate()
        {
            if (rb == null || rb.isKinematic || JollyPlugin.I == null) return;
            if (rb.inertiaTensor.z < 10f && size.sqrMagnitude > 1e-4f) { resets++; bool say = resets <= 3 || (resets & (resets - 1)) == 0; if (say) JollyPlugin.L.LogWarning("stability: her inertia was reset (" + rb.inertiaTensor.ToString("F1") + ") - fixed again (" + resets + " times)"); quiet = !say; FixInertia(); quiet = false; }   // 0.1.9: logged 1, 2, 3, 4, 8, 16 ... times (7,399 lines in one session)
            var up = transform.up; var fwd = transform.forward;
            // heel about her own fore-and-aft axis: the part of "up" across her, against world up
            var across = Vector3.Cross(Vector3.up, fwd); float side = Vector3.Dot(up, across.sqrMagnitude > 1e-6f ? across.normalized : transform.right);
            float k = rb.mass * Physics.gravity.magnitude * JollyPlugin.I.RightingArm.Value;
            if (up.y > 0f) rb.AddTorque(fwd * (k * side), ForceMode.Force);                       // sin(heel), toward upright
            float rollRate = Vector3.Dot(rb.angularVelocity, fwd);
            rb.AddTorque(-fwd * rollRate * JollyPlugin.I.RollDamping.Value * rb.mass * 0.5f, ForceMode.Force);
            Hold(fwd);
            // capsized (upside-down past 100 deg) for 4 s with nobody aboard: turned back upright, as a crew would right her
            bool aboard = GameState.currentBoat != null && GameState.currentBoat.IsChildOf(transform);   // her world boat is a child of this root
            if (up.y < -0.17f && !aboard) { if (overSince < 0f) overSince = Time.time; else if (Time.time - overSince > 4f) Right(); }
            else overSince = -1f;
        }
        // 0.2.3 (L 13 Dec 22:40Z: "too slippery and slidey, I'm currently sliding sideways away from the ship because I nudged her in the
        // water"; PC: the probes' side drag works against the moving water surface, so waves carry her, and ahead she has 0.2 + 0.1 v^2
        // per second, coasting 4-5 m from a nudge): a hold on her speed over the ground (over Swan's own point speed within about 3 m of
        // her side, so she keeps station alongside), as an acceleration: across 6 /s always; ahead 2 /s below 0.3 m/s fading to 0 by
        // 1.5 m/s, and yaw 2 /s, both only with no oar input. Off while kinematic (davits, skids, held), capsized, swamped or the tow line
        // is taut. Logged every 5 s while she is afloat and not rowed.
        JollyOars oars; JollyTow tow; BoatDamage dmg; Rigidbody swanRb; float holdLogAt;
        void Hold(Vector3 fwd)
        {
            if (oars == null) oars = GetComponentInChildren<JollyOars>(true); if (tow == null) tow = GetComponentInChildren<JollyTow>(true); if (dmg == null) dmg = GetComponent<BoatDamage>();
            if (swanRb == null && SwanPlugin.I != null && SwanPlugin.I.boat != null) swanRb = SwanPlugin.I.boat.GetComponent<Rigidbody>();
            // 0.2.5 (L 14 Dec 00:11Z: "there is no way to repair a jolly boat ... Or, no boat damage at all, but the ability to swamp and sink"):
            // her hull never takes damage; she still ships water over her gunwale, swamps and sinks, and a sunk boat bought again comes new
            if (dmg != null) { if (dmg.hullDamage > 0f) dmg.hullDamage = 0f; if (dmg.oakum > 0f) dmg.oakum = 0f; }
            bool rowing = oars != null && oars.Rowing, swamped = dmg != null && (dmg.sunk || dmg.waterLevel > 0.5f), towing = tow != null && tow.taut;
            if (transform.up.y < 0.5f || swamped || towing) return;
            var pos = rb.worldCenterOfMass; var refV = Vector3.zero; bool alongside = false;
            if (swanRb != null)
            {
                var lp = swanRb.transform.InverseTransformPoint(pos);
                if (Mathf.Abs(lp.z) < 18f && Mathf.Abs(lp.x) < 7.5f) { refV = swanRb.GetPointVelocity(pos); alongside = true; }
            }
            var v = rb.velocity - refV; v.y = 0f; var fh = fwd; fh.y = 0f; fh = fh.sqrMagnitude > 1e-6f ? fh.normalized : Vector3.forward;
            float ahead = Vector3.Dot(v, fh); var across = v - fh * ahead; float sp = Mathf.Abs(ahead);
            float kA = rowing ? 0f : sp < 0.3f ? 2f : 2f * Mathf.Clamp01((1.5f - sp) / 1.2f);
            rb.AddForce(-(across * 6f + fh * (ahead * kA)), ForceMode.Acceleration);
            if (!rowing) { float yr = rb.angularVelocity.y - (alongside ? swanRb.angularVelocity.y : 0f); rb.AddTorque(Vector3.up * (-yr * 2f), ForceMode.Acceleration); }
            if (!rowing && Time.time >= holdLogAt)
            {
                holdLogAt = Time.time + 5f; var hc = transform.Find("hull_col"); var hcc = hc != null ? hc.GetComponent<Collider>() : null;
                JollyPlugin.L.LogInfo(string.Format(CultureInfo.InvariantCulture, "jolly hold: over the {0} ahead {1:0.00} across {2:0.00} m/s, yaw {3:0.00} rad/s; hull_col {4}", alongside ? "ship" : "ground", ahead, Vector3.Dot(across, Vector3.Cross(Vector3.up, fh)), rb.angularVelocity.y, hcc == null ? "not found" : hcc.enabled ? "on" : "off"));
            }
        }
        void Right()
        {
            overSince = -1f;
            var f = transform.forward; f.y = 0f; if (f.sqrMagnitude < 1e-4f) f = Vector3.forward;
            rb.angularVelocity = Vector3.zero; rb.velocity = Vector3.zero;
            rb.MoveRotation(Quaternion.LookRotation(f.normalized, Vector3.up)); rb.MovePosition(rb.position + Vector3.up * 0.3f);
            JollyPlugin.L.LogInfo("jolly boat: capsized and empty for 4 s - righted");
        }
    }

    // 0.1.5 towing (TOWING_DESIGN_v1; L 11 Dec 21:27Z pull, 21:31Z cleat on the stern-sheets thwart): her own tow line, from the cleat
    // JB_Tow_Cleat to one of Swan's four hawse holes. Click the cleat: take the line / stow it / cast off; holding it, click a hawse hole
    // to make it fast. Taut, it holds the two together (a spring-damper on both); while she rows away from Swan, Swan gets up to
    // TowForceMult x RowForce along the line, fading out by TowTargetKnots. Past its length + 3 m it runs out and casts off. Standalone:
    // no game mooring classes, no towing mod.
    public class JollyTow : MonoBehaviour
    {
        internal enum State { Stowed, Held, Fast }
        internal static bool SaveHooked;
        const float K = 4000f, C = 1500f, RunOut = 3f, Radius = 0.014f, Knot = 0.514444f;   // 28 mm tarred hawser
        const int Segs = 16, Sides = 6;
        // her model frame (hull_core info hawse_*; 0.2.4: + ModelOffset into Swan's transform), inboard lip -> outboard lip (Lead 15, 11 Dec 21:24Z; the same on every hull and deck)
        static readonly string[] HawseIds = { "P1", "P2", "S1", "S2" };
        static readonly string[] HawseNames = { "port hawse (fore)", "port hawse (aft)", "starboard hawse (fore)", "starboard hawse (aft)" };
        static readonly Vector3[] HawseIn = { new Vector3(-0.803f, 2.049f, 13.666f), new Vector3(-1.221f, 2.015f, 13.417f), new Vector3(0.800f, 2.049f, 13.668f), new Vector3(1.226f, 2.017f, 13.414f) };
        static readonly Vector3[] HawseOut = { new Vector3(-0.898f, 2.017f, 13.838f), new Vector3(-1.392f, 1.976f, 13.643f), new Vector3(0.887f, 2.020f, 13.827f), new Vector3(1.395f, 1.978f, 13.638f) };
        // her bundle frame (z forward, y up): the cleat's centre and the lead point (where the line leaves it, aft over the transom)
        static readonly Vector3 CleatCentre = new Vector3(0f, 0.708f, -2.242f), CleatLead = new Vector3(0f, 0.694f, -2.273f);

        internal JollyBoat boat;
        internal State state; internal bool taut;   // 0.2.3: the line is pulling (JollyRighting's hold stands off)
        internal int at = -1;                     // hawse index while Fast
        Transform lead, ship; Rigidbody rb;
        JollyTowCleat cleatBtn; readonly SwanTowHawse[] hawse = new SwanTowHawse[4];
        Mesh ropeMesh; MeshRenderer ropeR; Vector3[] rv; Vector3[] rn;

        internal static JollyTow Setup(JollyBoat b, SwanPlugin peg)
        {
            var t = b.root.AddComponent<JollyTow>(); t.boat = b; t.ship = peg.boat.transform;
            var pbtn = peg.boat.GetComponentInChildren<GoPointerButton>(true);
            var pcol = pbtn != null ? pbtn.GetComponent<Collider>() : null;
            int btnLayer = pbtn != null ? pbtn.gameObject.layer : peg.boat.layer; bool trig = true;   // 0.2.2: click boxes are triggers (a solid one put the player off her)
            var JL = JollyPlugin.L; var ci = CultureInfo.InvariantCulture;

            // the cleat: her bundle's JB_Tow_Cleat (the davit fall cleat library part); its own mesh is the button and the glow
            var cl = b.vis.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == "JB_Tow_Cleat" || x.name.StartsWith("JB_Tow_Cleat.", StringComparison.Ordinal));
            var clR = cl != null ? cl.GetComponent<Renderer>() : null; var clMf = cl != null ? cl.GetComponent<MeshFilter>() : null;
            Vector3 centre = CleatCentre;
            if (clR != null && clMf != null && clMf.sharedMesh != null) centre = JollyBoat.LocalBounds(b.vis, new[] { clR }).center;
            var lgo = new GameObject("JB_tow_lead"); lgo.transform.SetParent(b.vis, false); lgo.transform.localPosition = centre + (CleatLead - CleatCentre); t.lead = lgo.transform;
            GameObject bgo;
            if (clR != null && clMf != null && clMf.sharedMesh != null)
            {
                bgo = cl.gameObject; bgo.layer = btnLayer;
                var bc = bgo.AddComponent<BoxCollider>(); var mb = clMf.sharedMesh.bounds; bc.center = mb.center; bc.size = mb.size + Vector3.one * 0.06f; bc.isTrigger = trig;
            }
            else
            {   // no cleat in this bundle: a hidden box where it goes (300 x 70 x 86 mm), the box its glow
                JL.LogWarning("tow line: no JB_Tow_Cleat in the bundle - its button sits at the planned place, unseen");
                bgo = new GameObject("JB_tow_cleat_btn"); bgo.layer = btnLayer; bgo.transform.SetParent(b.vis, false); bgo.transform.localPosition = CleatCentre;
                var size = new Vector3(0.086f, 0.07f, 0.30f);
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube); var cube = tmp.GetComponent<MeshFilter>().sharedMesh; Object.Destroy(tmp);
                var gm = new Mesh { name = "JOLLY_tow_cleat_glow" }; gm.CombineMeshes(new[] { new CombineInstance { mesh = cube, transform = Matrix4x4.Scale(size) } }, true, true);
                bgo.AddComponent<MeshFilter>().sharedMesh = gm; var gr = bgo.AddComponent<MeshRenderer>(); gr.sharedMaterials = JollyPlugin.GlowMats(); gr.enabled = false;
                var bc = bgo.AddComponent<BoxCollider>(); bc.size = size + Vector3.one * 0.06f; bc.isTrigger = trig;
            }
            t.cleatBtn = bgo.AddComponent<JollyTowCleat>(); if (t.cleatBtn != null) { t.cleatBtn.tow = t; t.cleatBtn.lookText = "take tow line"; }
            else JL.LogWarning("tow line: Unity would not add the cleat button");

            // the four hawse holes: a click capsule along each bore, glowing only its own ring at the inboard lip (L: the side cue)
            var ring = Ring(0.06f, 0.02f);
            for (int i = 0; i < 4; i++)
            {
                var dir = HawseOut[i] - HawseIn[i];
                var h = new GameObject("PEG_tow_hawse_" + HawseIds[i]); h.layer = btnLayer;
                h.transform.SetParent(t.ship, false); h.transform.localPosition = HawseIn[i] + ModelOff; h.transform.localRotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
                h.AddComponent<MeshFilter>().sharedMesh = ring; var hr = h.AddComponent<MeshRenderer>(); hr.sharedMaterials = JollyPlugin.GlowMats(); hr.enabled = false;
                var cc = h.AddComponent<CapsuleCollider>(); cc.direction = 2; cc.radius = 0.09f; cc.height = dir.magnitude + 0.18f; cc.center = new Vector3(0f, 0f, dir.magnitude * 0.5f); cc.isTrigger = trig; cc.enabled = false;
                var hb = h.AddComponent<SwanTowHawse>(); if (hb == null) { JL.LogWarning("tow line: Unity would not add hawse button " + HawseIds[i]); continue; }
                hb.tow = t; hb.index = i; hb.col = cc; hb.lookText = "make fast (" + HawseNames[i] + ")"; t.hawse[i] = hb;
            }

            // the line: a 16-segment tube on Swan's rope material, built each frame only while it is out
            var rope = peg.boat.GetComponentsInChildren<MeshRenderer>(true).SelectMany(r => r.sharedMaterials).FirstOrDefault(m => m != null && m.name.ToLowerInvariant().Contains("rope"));
            var rgo = new GameObject("JB_tow_line"); rgo.layer = peg.boat.layer; rgo.transform.SetParent(b.root.transform.parent, false);
            t.ropeMesh = new Mesh { name = "JOLLY_tow_line" }; t.ropeMesh.MarkDynamic();
            int nv = (Segs + 1) * Sides; t.rv = new Vector3[nv]; t.rn = new Vector3[nv]; var tri = new List<int>();
            for (int s = 0; s < Segs; s++) for (int k = 0; k < Sides; k++) { int a = s * Sides + k, a1 = s * Sides + (k + 1) % Sides, b0 = a + Sides, b1 = a1 + Sides; tri.AddRange(new[] { a, b0, a1, a1, b0, b1 }); }
            t.ropeMesh.vertices = t.rv; t.ropeMesh.normals = t.rn; t.ropeMesh.SetTriangles(tri, 0);
            rgo.AddComponent<MeshFilter>().sharedMesh = t.ropeMesh; t.ropeR = rgo.AddComponent<MeshRenderer>(); if (rope != null) t.ropeR.sharedMaterial = rope; t.ropeR.enabled = false;
            JL.LogInfo(string.Format(ci, "tow line: cleat {0} ({1}), lead {2} in her frame; 4 hawse holes; rope material {3}; length {4:0} m",
                cl != null ? cl.name : "not in the bundle", clR != null ? "its mesh glows" : "hidden box", t.lead.localPosition.ToString("F3"), rope != null ? rope.name : "none (default)", JollyPlugin.I.TowLength.Value));
            return t;
        }

        static Mesh Ring(float R, float r)   // a torus about local z (square to the bore)
        {
            int nu = 16, nv = 6; var v = new List<Vector3>(); var tr = new List<int>();
            for (int i = 0; i <= nu; i++) for (int j = 0; j <= nv; j++)
            {
                float u = i * 2f * Mathf.PI / nu, w = j * 2f * Mathf.PI / nv; var c = new Vector3(Mathf.Cos(u), Mathf.Sin(u), 0f);
                v.Add(c * (R + r * Mathf.Cos(w)) + Vector3.forward * (r * Mathf.Sin(w)));
            }
            for (int i = 0; i < nu; i++) for (int j = 0; j < nv; j++) { int a0 = i * (nv + 1) + j, b0 = a0 + nv + 1; tr.AddRange(new[] { a0, a0 + 1, b0, b0, a0 + 1, b0 + 1 }); }
            var m = new Mesh { name = "PEG_tow_hawse_ring" }; m.SetVertices(v); m.SetTriangles(tr, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }

        static void Say(string s) { try { NotificationUi.instance.ShowNotification(s); } catch { JollyPlugin.L.LogInfo(s); } }
        // 0.2.4 (L 13 Dec 23:23Z: "I can't attach the tow line to a hawse hole from within the forecastle"; PC: HawseIn / HawseOut are in her
        // model frame (hull_core info hawse_*), not Swan's root frame, so the click capsules, rings and the line's end sat 0.5 m low, inside
        // the hull): her ModelOffset is added wherever they are placed
        static Vector3 ModelOff => SwanPlugin.I != null && SwanPlugin.I.ModelOffset != null ? SwanPlugin.I.ModelOffset.Value : new Vector3(0f, 0.5f, 0f);
        Vector3 HawseWorld(int i) => ship.TransformPoint(HawseOut[i] + ModelOff);
        Rigidbody ShipBody() { var p = SwanPlugin.I; return p != null && p.herBody != null ? p.herBody : ship != null ? ship.GetComponent<Rigidbody>() : null; }
        Vector3 Hand() { var c = Camera.main; return c != null ? c.transform.position + c.transform.forward * 0.35f - c.transform.up * 0.35f : lead.position; }

        void Awake() { rb = GetComponent<Rigidbody>(); }

        // ---- clicks
        internal void CleatClick()
        {
            if (state == State.Stowed) { state = State.Held; Say("Tow line in hand. Click a hawse hole on Swan's bow to make it fast."); JollyPlugin.L.LogInfo("tow line: taken"); }
            else if (state == State.Held) Stow("stowed");
            else Stow("cast off");
            Changed();
        }
        internal void HawseClick(int i)
        {
            if (state == State.Held) { state = State.Fast; at = i; Say("Tow line made fast to the " + HawseNames[i] + "."); JollyPlugin.L.LogInfo("tow line: fast to hawse " + HawseIds[i]); Changed(); }
            else if (state == State.Fast && at == i) { Stow("cast off"); Changed(); }
        }
        internal void Stow(string why)
        {
            if (state == State.Stowed) return;
            state = State.Stowed; at = -1; if (ropeR != null) ropeR.enabled = false;
            if (why != null) JollyPlugin.L.LogInfo("tow line: " + why);
        }
        void Changed() { Labels(); if (!SaveHooked) Write(); }
        void Labels()
        {
            if (cleatBtn != null) cleatBtn.lookText = state == State.Stowed ? "take tow line" : state == State.Held ? "stow tow line" : "cast off tow line";
            for (int i = 0; i < 4; i++)
            {
                var h = hawse[i]; if (h == null || h.col == null) continue;
                bool on = state == State.Held || (state == State.Fast && at == i);
                if (h.col.enabled != on) h.col.enabled = on;
                h.lookText = state == State.Fast ? "cast off tow line" : "make fast (" + HawseNames[i] + ")";
            }
        }

        // ---- save: one line per save slot beside the config ("none" or "fast P1"); a line in hand comes back stowed
        static string SlotKey()
        {
            try
            {
                var st = SwanTypes.Find("SaveSlots");
                var f = st != null ? AccessTools.Field(st, "currentSlot") : null; if (f != null) return Convert.ToString(f.GetValue(null), CultureInfo.InvariantCulture);
                var pp = st != null ? AccessTools.Property(st, "currentSlot") : null; if (pp != null) return Convert.ToString(pp.GetValue(null, null), CultureInfo.InvariantCulture);
            }
            catch { }
            return "0";
        }
        static string FilePath => Path.Combine(Paths.ConfigPath, "Swan_jolly_tow_slot" + SlotKey() + ".txt");
        internal void Write()
        {
            File.WriteAllText(FilePath, state == State.Fast && at >= 0 ? "fast " + HawseIds[at] : "none");
            try { WriteAnchor(); } catch (Exception e) { JollyPlugin.L.LogWarning("anchor sling: save not written: " + e.Message); }
        }
        // 0.2.4 (L 13 Dec 23:29Z: "the anchor returned to the ship and fell to the sea floor, the jolly boat is still out there"): Swan's anchor
        // slung in her is saved beside the tow line (per save slot) and slung again after a load, its cable paid out to reach her
        static string AnchorPath => Path.Combine(Paths.ConfigPath, "Swan_jolly_anchor_slot" + SlotKey() + ".txt");
        void WriteAnchor()
        {
            var m = boat != null ? boat.anchorMount : null; bool slung = m != null && SwanAnchorKit.SlungOn(m);
            // 1.8.4.1: with her real place at the save, so a stale record (another save or a new game in the same slot) is never acted on
            string at = "";
            if (slung && boat.root != null && FloatingOriginManager.instance != null) { var r = boat.root.transform.position - FloatingOriginManager.instance.outCurrentOffset; at = string.Format(System.Globalization.CultureInfo.InvariantCulture, " {0:0.00} {1:0.00} {2:0.00}", r.x, r.y, r.z); }
            File.WriteAllText(AnchorPath, slung ? "slung" + at : "none");
        }
        internal void RestoreAnchor()
        {
            string line; try { line = File.Exists(AnchorPath) ? File.ReadAllText(AnchorPath).Trim() : "none"; } catch (Exception e) { JollyPlugin.L.LogWarning("anchor sling: save not read: " + e.Message); return; }
            var parts = line.Split(' '); if (parts[0] != "slung") return;
            if (parts.Length < 4 || boat == null || boat.root == null || FloatingOriginManager.instance == null) { JollyPlugin.L.LogInfo("anchor sling: saved slung with no place recorded - left"); return; }
            var ic = System.Globalization.CultureInfo.InvariantCulture;
            var was = new Vector3(float.Parse(parts[1], ic), float.Parse(parts[2], ic), float.Parse(parts[3], ic));
            var now = boat.root.transform.position - FloatingOriginManager.instance.outCurrentOffset;
            if (Vector3.Distance(new Vector3(was.x, 0f, was.z), new Vector3(now.x, 0f, now.z)) > 3f) { JollyPlugin.L.LogInfo("anchor sling: the record is for a boat at " + was + ", she is at " + now + " - another save or a new game in this slot; left"); return; }
            // 1.8.4.1 (PC review): the record is per slot, not per save - only for a boat out on the water, never one on her mounting
            var pg = SwanPlugin.I; if (pg != null && boat != null && boat.root != null && (boat.root.transform.position - pg.BoatStowWorld).sqrMagnitude < 2.5f * 2.5f) { JollyPlugin.L.LogInfo("anchor sling: saved slung, but she is on her mounting - left"); return; }
            var m = boat != null ? boat.anchorMount : null; if (m == null || !m.isActiveAndEnabled) { JollyPlugin.L.LogInfo("anchor sling: saved slung, but her mount is not out - left"); return; }
            if (SwanAnchorKit.SlungOn(m)) return;
            foreach (var an in UnityEngine.Object.FindObjectsOfType<Anchor>())
            {
                var k = SwanAnchorKit.For(an); if (k == null) continue;
                string why = k.SlingAgain(m);
                JollyPlugin.L.LogInfo("anchor sling: from the save - " + why);
                return;
            }
            JollyPlugin.L.LogInfo("anchor sling: saved slung, but Swan's anchor was not found - left");
        }
        internal IEnumerator RestoreAfterLoad()
        {
            yield return null;
            while (GameState.currentlyLoading || !GameState.playing) yield return new WaitForSeconds(0.5f);
            yield return new WaitForSeconds(3f);
            var peg = SwanPlugin.I; if (isActiveAndEnabled && peg != null && peg.BoatJolly) { Restore(); try { RestoreAnchor(); } catch (Exception e) { JollyPlugin.L.LogWarning("anchor sling: " + e.Message); } }
        }
        internal void Restore()
        {
            Stow(null); Labels();
            string line; try { line = File.Exists(FilePath) ? File.ReadAllText(FilePath).Trim() : "none"; } catch (Exception e) { JollyPlugin.L.LogWarning("tow line: save not read: " + e.Message); return; }
            if (!line.StartsWith("fast ", StringComparison.Ordinal)) return;
            int i = Array.IndexOf(HawseIds, line.Substring(5).Trim());
            if (i < 0) { JollyPlugin.L.LogWarning("tow line: saved hawse '" + line + "' unknown - stowed"); return; }
            float d = Vector3.Distance(lead.position, HawseWorld(i)), max = JollyPlugin.I.TowLength.Value + RunOut;
            if (d > max) { JollyPlugin.L.LogInfo(string.Format(CultureInfo.InvariantCulture, "tow line: saved fast to {0}, but she is {1:0.0} m off (over {2:0.0}) - stowed", HawseIds[i], d, max)); return; }
            state = State.Fast; at = i; Labels(); JollyPlugin.L.LogInfo("tow line: made fast again to hawse " + HawseIds[i] + " (from the save)");
        }

        // ---- each frame: the line in hand slips back past its length; the labels; the rope drawn
        void Update()
        {
            if (state == State.Held)
            {
                if (GameState.recovering || GameState.sleeping || GameState.inBed || Vector3.Distance(Hand(), lead.position) > JollyPlugin.I.TowLength.Value)
                { Stow("slipped back to the boat"); Say("The tow line slipped back to the jolly boat."); Changed(); }
            }
            if (Time.frameCount % 10 == 0) Labels();
        }
        void LateUpdate()
        {
            if (state == State.Stowed || lead == null || ropeMesh == null) { if (ropeR != null && ropeR.enabled) ropeR.enabled = false; return; }
            Vector3 a = lead.position, b = state == State.Fast ? HawseWorld(at) : Hand();
            float D = Vector3.Distance(a, b); if (D < 1e-3f) { ropeR.enabled = false; return; }
            float slack = state == State.Fast ? Mathf.Max(0f, JollyPlugin.I.TowLength.Value - D) : 0f;
            // a parabola for the catenary: its length is about D + 8h^2/(3D), so h = sqrt(3 D slack / 8); taut, 1% of the span
            float h = Mathf.Max(0.01f * D, Mathf.Sqrt(3f * D * slack / 8f));
            float sea = JollyBoat.SeaLevel() - 0.03f; var tf = ropeR.transform;
            var pts = new Vector3[Segs + 1];
            for (int s = 0; s <= Segs; s++)
            {
                float u = s / (float)Segs; var p = Vector3.Lerp(a, b, u) + Vector3.down * (4f * h * u * (1f - u));
                if (p.y < sea && s > 0 && s < Segs) p.y = sea;   // a slack line floats on the surface
                pts[s] = p;
            }
            for (int s = 0; s <= Segs; s++)
            {
                var fwd = (pts[Mathf.Min(s + 1, Segs)] - pts[Mathf.Max(s - 1, 0)]).normalized; if (fwd.sqrMagnitude < 1e-6f) fwd = (b - a).normalized;
                var side = Vector3.Cross(fwd, Vector3.up); if (side.sqrMagnitude < 1e-6f) side = Vector3.Cross(fwd, Vector3.right); side.Normalize();
                var up = Vector3.Cross(side, fwd);
                for (int k = 0; k < Sides; k++)
                {
                    float w = k * 2f * Mathf.PI / Sides; var n = side * Mathf.Cos(w) + up * Mathf.Sin(w);
                    rv[s * Sides + k] = tf.InverseTransformPoint(pts[s] + n * Radius); rn[s * Sides + k] = tf.InverseTransformDirection(n);
                }
            }
            ropeMesh.vertices = rv; ropeMesh.normals = rn; ropeMesh.RecalculateBounds();
            if (!ropeR.enabled) ropeR.enabled = true;
        }

        // ---- physics: taut, a spring-damper on both; rowing away, the tow pull on Swan; past length + 3 m it runs out
        void FixedUpdate()
        {
            taut = false;
            if (state != State.Fast || at < 0 || rb == null || lead == null) return;
            var sb = ShipBody(); var JP = JollyPlugin.I;
            Vector3 a = lead.position, hp = HawseWorld(at), d = a - hp; float dist = d.magnitude, len = JP.TowLength.Value;
            if (dist > len + RunOut) { Stow("ran out (" + dist.ToString("0.0", CultureInfo.InvariantCulture) + " m)"); Say("The tow line ran out and was cast off."); Changed(); return; }
            taut = dist > len;
            if (dist <= len || dist < 1e-3f) return;
            var dir = d / dist;   // from the hawse toward her cleat
            Vector3 vb = rb.GetPointVelocity(a), vs = sb != null ? sb.GetPointVelocity(hp) : Vector3.zero;
            float F = Mathf.Clamp(K * (dist - len) + C * Vector3.Dot(vb - vs, dir), 0f, K * RunOut * 2f);
            if (!rb.isKinematic) rb.AddForceAtPosition(-dir * F, a);
            if (sb == null || sb.isKinematic) return;
            // 0.2.5 (L 23:57Z): the line's pull ahead on Swan fades out between TowTargetKnots and TowMaxKnots of her speed ahead (the boat
            // still feels all of it), so she creeps at under a knot; its sideways part is kept, and below 1 knot it turns her head
            // TowTurnMult times as hard (her keel and damping swallowed the bare pull), about her up axis only
            Vector3 fw = sb.transform.forward, Fv = dir * F; float fA = Vector3.Dot(Fv, fw); Vector3 side = Fv - fw * fA;
            float vAhead = Vector3.Dot(sb.velocity, fw);
            if (fA > 0f) fA *= Mathf.InverseLerp(JP.TowMaxKnots.Value * Knot, Mathf.Min(JP.TowTargetKnots.Value, JP.TowMaxKnots.Value - 0.05f) * Knot, vAhead);
            sb.AddForceAtPosition(fw * fA + side, hp);
            if (Mathf.Abs(vAhead) < Knot && JP.TowTurnMult.Value > 1f) sb.AddTorque(Vector3.Project(Vector3.Cross(hp - sb.worldCenterOfMass, side), sb.transform.up) * (JP.TowTurnMult.Value - 1f));
            // the tow pull: she rows away from Swan; the line carries her rowing (above); Swan gets the rest up to TowForceMult x RowForce
            var oars = boat.oars; float pull = oars != null ? oars.Pull : 0f;
            if (pull <= 0f || Vector3.Dot(transform.forward, dir) < 0.5f) return;
            float vAlong = Vector3.Dot(sb.velocity, dir), target = JP.TowTargetKnots.Value * Knot;
            if (vAlong > JP.TowMaxKnots.Value * Knot || vAhead > JP.TowMaxKnots.Value * Knot) return;
            float fade = vAlong <= 0f ? 1f : Mathf.InverseLerp(target, 0f, vAlong);
            float extra = Mathf.Max(0f, JP.TowForceMult.Value - 1f) * JP.RowForce.Value * pull * fade;
            if (extra > 0f)
            {
                sb.AddForceAtPosition(dir * extra, hp);
                // 0.2.5 (PC review): the turning boost covers this pull's sideways part too
                Vector3 sideX = dir * extra - fw * Vector3.Dot(dir * extra, fw);
                if (Mathf.Abs(vAhead) < Knot && JP.TowTurnMult.Value > 1f) sb.AddTorque(Vector3.Project(Vector3.Cross(hp - sb.worldCenterOfMass, sideX), sb.transform.up) * (JP.TowTurnMult.Value - 1f));
            }
        }

        void OnDisable() { Stow(null); }
    }

    public class JollyStowButton : GoPointerButton
    {
        internal JollyBoat boat; internal BoxCollider box;
        public override void OnActivate() { if (boat != null) boat.HoistIn(); }
    }

    public class JollyTowCleat : GoPointerButton
    {
        internal JollyTow tow;
        public override void OnActivate() { if (tow != null) tow.CleatClick(); }
    }

    public class SwanTowHawse : GoPointerButton
    {
        internal JollyTow tow; internal int index; internal CapsuleCollider col;
        public override void OnActivate() { if (tow != null) tow.HawseClick(index); }
    }
}
