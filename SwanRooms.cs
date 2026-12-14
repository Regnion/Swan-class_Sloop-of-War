// 0.9.42 (owner 28 Nov 2026 13:41 UTC, D731zzzb): muffled sound per room, rooms linked through their openings.
// "If the stern or badge windows are open in the great cabin, it should sound as outdoors. If the bed place closes its doors to the
// great cabin with open windows, it should muffle. If the bed place opens its gun port, outdoors. Same if the coach opens the forward
// door, aft door to the great cabin with open windows, or gun port. The forecastle, if installed, gets the same treatment."
// Plan: coder/room_audio/ROOM_AUDIO_PLAN.md. Records (Lead, 28 Nov; coder/room_audio/lead/README.md):
//   rooms.bin  PEGM groups room_<name>, closed convex volumes in Swan space (as interior.bin), shared_great_cabin_rudder
//              (great_cabin, coach, bedplace) and forecastle_on (forecastle);
//   rooms.txt  opening_id|room A|room B or outside, one line per leaf; an opening may feed several rooms; a line whose opening is
//              not built (another hull or stern) is dropped.
// How it works: the camera point (head, not feet: the volumes start 5-18 cm above the deck) is tested against the volumes ten times a
// second. The room it is in is kept through a doorway (a 9-13 cm gap that is in no room) until it is inside another room or more than
// 0.5 m out of every volume. From that room the open openings (SwanDoor open or moving) are walked; a path to outside gives the game's
// outdoor snapshot, none gives the indoor (muffled) one. GameState.indoors stays true in every room (no rain or sea splash indoors).
// Leaving all rooms gives the outdoor snapshot and indoors false, as the game's InteriorEffectsTrigger does on exit. The semi-indoor
// snapshot is not used. Nothing is changed while sleeping (the game owns the sleep snapshot); it is applied again on waking.
// AudioMixerSnapshot lives in UnityEngine.AudioModule, which the csproj does not reference: reached by reflection (as SwanSplash).

// 0.9.42.6 (owner 29 Nov 02:57 UTC: "Change the open berth area (not the cabins) to switch to exterior sound when the cargo hatch is
// open, but not the hold." / "Cargo hatch and the forward ladder."): a room may be made of several convex volumes (room_<name> and
// room_<name>~<n> are one room), and a room named berth* lies inside the game's below-decks zone (interior_below, which also
// covers the hold): leaving it for no room hands the sound back to that zone (its Refresh) instead of going outdoors, and when the
// zone fades to its indoor sound while the player is in a room of ours, the room's own sound is put back (AfterFade, a Harmony
// postfix on InteriorEffectsTrigger.FadeToInterior). Records (Lead): room_berth volume(s) over the open berth area only (not the
// cabins, not the hold), and rooms.txt lines Upper_Main_Hatch_Grating_Leaf_P/S|berth|outside, Fwd_Stair_Cover_Leaf_P/S|berth|outside.

// 0.9.42.9 (owner 4 Dec 2026: "Remove the sounds for the berth deck"): the berth deck is no longer muffled. Its volume (interior.bin)
// is an always-open room (OpenDeck): outdoor sound, GameState.indoors kept true so rain and sea spray stay out below. Records' room_berth*
// volumes (0.9.42.6) are dropped, and nothing hands the sound to the game's below-decks zone (it is no longer built).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using BepInEx.Logging;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Swan
{
    public class SwanRooms : MonoBehaviour
    {
        class Room { public string name; public Vector3[] n; public float[] d; }
        internal const string OpenDeck = "below_open";   // 0.9.42.9
        class Link { public string id; public SwanDoor door; public int a, b; }   // b = -1: outside

        readonly List<Room> rooms = new List<Room>();
        readonly List<Link> links = new List<Link>();
        Transform frame; ManualLogSource log;
        int current = -1; int mode;            // mode: 0 not ours, 1 muffled, 2 outdoors
        float next; bool wasSleeping; string lastWhy = "";
        const float Exit = 0.5f, Every = 0.1f;

        internal int RoomCount => rooms.Count;
        internal bool OpenToOutside => current >= 0 && mode == 2;   // Swan 1.0.4: a room with a door open to outside (the waist in view)
        internal int LinkCount => links.Count;

        // groups: rooms.bin (every active entry); text: rooms.txt (every active entry); doors: her SwanDoors, inactive ones too
        internal static SwanRooms Install(GameObject host, Transform frame, List<TrialMesh.Group> groups, string text, IEnumerable<SwanDoor> doors, ManualLogSource log)
        {
            foreach (var old in host.GetComponents<SwanRooms>()) { old.Release(); Object.Destroy(old); }
            var r = host.AddComponent<SwanRooms>(); r.frame = frame; r.log = log;
            var notes = new List<string>();
            foreach (var g in groups)
            {
                if (g.mesh == null || !g.name.StartsWith("room_")) continue;
                var nm0 = g.name.Substring(5); int tl = nm0.IndexOf('~'); if (tl > 0) nm0 = nm0.Substring(0, tl);   // room_<name>~<n>: more volumes of one room
                if (nm0.StartsWith("berth", StringComparison.OrdinalIgnoreCase)) { notes.Add(g.name + " dropped"); continue; }   // 0.9.42.9
                var room = Volume(nm0, g.mesh, notes);
                if (room != null) r.rooms.Add(room);
            }
            var byId = new Dictionary<string, SwanDoor>();
            foreach (var dr in doors)
            {
                if (dr == null) continue;
                var nm = dr.gameObject.name;                                   // PEG_<kind>_<id> (kinds have no '_')
                int k = nm.StartsWith("PEG_") ? nm.IndexOf('_', 4) : -1;
                if (k > 0 && !byId.ContainsKey(nm.Substring(k + 1))) byId[nm.Substring(k + 1)] = dr;
            }
            int dropped = 0; var badRoom = new HashSet<string>();
            foreach (var raw in (text ?? "").Split('\n'))
            {
                var line = raw.Trim(); if (line.Length == 0 || line.StartsWith("#")) continue;
                var c = line.Split('|'); if (c.Length < 3) { notes.Add("bad line '" + line + "'"); continue; }
                string id = c[0].Trim(), ra = c[1].Trim(), rb = c[2].Trim();
                int a = r.rooms.FindIndex(x => x.name == ra), b = rb == "outside" ? -1 : r.rooms.FindIndex(x => x.name == rb);
                if (a < 0) { badRoom.Add(ra); continue; }
                if (b < 0 && rb != "outside") { badRoom.Add(rb); continue; }
                if (!byId.TryGetValue(id, out var door)) { dropped++; continue; }   // not built on this hull / stern: expected
                r.links.Add(new Link { id = id, door = door, a = a, b = b });
            }
            if (badRoom.Count > 0) notes.Add("rooms named in rooms.txt but not in rooms.bin: " + string.Join(", ", badRoom.ToArray()));
            Instance = r;
            log.LogInfo("rooms: " + r.rooms.Count + " (" + string.Join(", ", r.rooms.Select(x => x.name + " " + x.n.Length + " faces").ToArray()) + "), "
                + r.links.Count + " openings linked, " + dropped + " lines for openings not built on this ship" + (notes.Count > 0 ? "; " + string.Join("; ", notes.ToArray()) : ""));
            if (r.rooms.Count == 0) { Object.Destroy(r); return null; }
            return r;
        }

        // a closed convex volume as planes facing out (each triangle's plane, turned so the vertex centroid is inside; near-equal
        // planes merged)
        static Room Volume(string name, Mesh m, List<string> notes)
        {
            var v = m.vertices; var t = m.triangles; if (v.Length < 4 || t.Length < 12) { notes.Add(name + ": too few triangles"); return null; }
            var cen = Vector3.zero; foreach (var p in v) cen += p; cen /= v.Length;
            var ns = new List<Vector3>(); var ds = new List<float>();
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                var nn = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]); if (nn.sqrMagnitude < 1e-12f) continue;
                nn.Normalize(); float dd = Vector3.Dot(nn, v[t[i]]);
                if (Vector3.Dot(nn, cen) - dd > 0f) { nn = -nn; dd = -dd; }
                bool dup = false; for (int j = 0; j < ns.Count && !dup; j++) dup = Vector3.Dot(ns[j], nn) > 0.9999f && Mathf.Abs(ds[j] - dd) < 0.002f;
                if (!dup) { ns.Add(nn); ds.Add(dd); }
            }
            float worst = 0f; foreach (var p in v) for (int j = 0; j < ns.Count; j++) worst = Mathf.Max(worst, Vector3.Dot(ns[j], p) - ds[j]);
            if (worst > 0.01f) notes.Add(name + ": not convex (" + worst.ToString("0.000", CultureInfo.InvariantCulture) + " m) - tested as its planes");
            return new Room { name = name, n = ns.ToArray(), d = ds.ToArray() };
        }

        // how far p is outside the room (<= 0: inside)
        static float Out(Room r, Vector3 p) { float o = float.MinValue; for (int i = 0; i < r.n.Length; i++) { var s = Vector3.Dot(r.n[i], p) - r.d[i]; if (s > o) o = s; } return o; }

        void Update()
        {
            if (Time.time < next || frame == null) return; next = Time.time + Every;
            if (GameState.sleeping) { wasSleeping = true; return; }
            var cam = Camera.main; if (cam == null) return;
            var p = frame.InverseTransformPoint(cam.transform.position);
            int inside = -1; float nearest = float.MaxValue;
            for (int i = 0; i < rooms.Count; i++) { var o = Out(rooms[i], p); if (o <= 0f && inside < 0) inside = i; if (o < nearest) nearest = o; }
            if (inside >= 0) { var nmI = rooms[inside].name; inside = rooms.FindIndex(x => x.name == nmI); }   // the room's first volume stands for it
            int room = inside >= 0 ? inside : (current >= 0 && nearest <= Exit ? current : -1);
            // Swan 1.0.4: out of every room but still inside her hull below the main deck (the hold, a scuttle well): her open berth deck,
            // so the sound and GameState.indoors no longer switch with each jump or crouch in a scuttle
            if (room < 0) { int od = rooms.FindIndex(x => x.name == OpenDeck); if (od >= 0 && SwanPlugin.I != null && SwanPlugin.I.InsideHull(cam.transform.position)) room = od; }
            string why = ""; bool outdoors = room >= 0 && Reaches(room, out why);
            int want = room < 0 ? 0 : outdoors ? 2 : 1;
            bool force = wasSleeping; wasSleeping = false;
            int left = current;
            if (room != current) { log.LogInfo("rooms: " + (current >= 0 ? rooms[current].name : "out") + " -> " + (room >= 0 ? rooms[room].name : "out")); current = room; }
            if (want == 0 && mode != 0 && left >= 0 && InGameZone(left))
            {   // berth -> the hold (still in the game's below-decks zone) or up a ladder (the zone has already gone outdoors)
                mode = 0; lastWhy = "";
                if (GameState.indoors) { RefreshZone(); log.LogInfo("rooms: left " + rooms[left].name + ": the below-decks sound"); }
                return;
            }
            if (want != mode || force || (want == 2 && why != lastWhy))
            {
                if (want == 0) { if (mode != 0) { GameState.indoors = false; Snap("outdoorSnapshot"); } }
                else { GameState.indoors = true; Snap(want == 2 ? "outdoorSnapshot" : "indoorSnapshot"); }
                if (want != mode) log.LogInfo("rooms: " + (want == 0 ? "left the rooms: outdoor sound" : want == 2 ? rooms[room].name + " open to outside (" + why + "): outdoor sound" : rooms[room].name + " closed: muffled"));
                mode = want; lastWhy = why;
            }
        }

        // a path of open openings from room r to outside; why = the openings on it
        bool Reaches(int r, out string why)
        {
            if (rooms[r].name == OpenDeck) { why = "below decks, open"; return true; }   // 0.9.42.9
            var from = new Dictionary<int, Link>(); var q = new Queue<int>(); q.Enqueue(r); from[r] = null;
            while (q.Count > 0)
            {
                int x = q.Dequeue();
                foreach (var l in links)
                {
                    if (l.door == null) continue;                              // a door in a hidden zone keeps its open flag: still counted
                    if (!(l.door.open || l.door.moving)) continue;
                    int y = l.a == x ? l.b : (l.b == x ? l.a : -2); if (y == -2) continue;
                    if (y == -1)
                    {
                        var path = new List<string> { l.id };
                        for (var k = x; from[k] != null; ) { var pl = from[k]; path.Add(pl.id); k = pl.a == k ? pl.b : pl.a; }
                        path.Reverse(); why = string.Join(" > ", path.ToArray()); return true;
                    }
                    if (!from.ContainsKey(y)) { from[y] = l; q.Enqueue(y); }
                }
            }
            why = ""; return false;
        }

        static void Snap(string field)
        {
            try
            {
                var am = AudioMixers.instance; if (am == null) return;
                var s = typeof(AudioMixers).GetField(field, BindingFlags.Instance | BindingFlags.Public)?.GetValue(am); if (s == null) return;
                s.GetType().GetMethod("TransitionTo", new[] { typeof(float) })?.Invoke(s, new object[] { 2f });
            }
            catch (Exception e) { SwanPlugin.Log.LogWarning("rooms: sound change failed: " + e.Message); }
        }

        internal static SwanRooms Instance;
        static bool InGameZone(SwanRooms r, int i) => false;   // 0.9.42.9: no berth rooms and no game below-decks zone any more
        bool InGameZone(int i) => InGameZone(this, i);
        void RefreshZone()
        {
            foreach (var t in frame.root.GetComponentsInChildren<InteriorEffectsTrigger>(false))
            {
                if (t == null || t.name != "interior_below") continue;
                bool on = false; foreach (var c in t.GetComponents<Collider>()) on |= c.enabled;
                if (on) { refreshing = true; try { t.Refresh(); } finally { refreshing = false; } return; }
            }
            Snap("indoorSnapshot");
        }
        bool refreshing;
        // Harmony postfix on InteriorEffectsTrigger.FadeToInterior: the game's zone faded in its indoor sound (the player's capsule
        // entered it, or it refreshed) while the camera is in one of our rooms: our room's sound goes back on
        internal static void AfterFade()
        {
            var r = Instance; if (r == null || r.refreshing || r.current < 0 || r.mode == 0) return;
            Snap(r.mode == 2 ? "outdoorSnapshot" : "indoorSnapshot");
        }

        // removed while the player is in a room (respawn, live part change): hand the sound back as if leaving
        internal void Release() { if (mode != 0) { GameState.indoors = false; Snap("outdoorSnapshot"); mode = 0; } current = -1; }
        void OnDestroy() { Release(); if (Instance == this) Instance = null; }
    }
}
