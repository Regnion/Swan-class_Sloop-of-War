// 0.9.42 (owner 28 Nov 2026 18:04-18:10 UTC): the ship's bell. "Make it swing slightly when struck. It won't swing like a church bell,
// but a small movement is a nice touch." "Ring every 6 hours, at the 6 and 12 ... It needs to read the world time, not run on a timer."
// Decision card 18:08 UTC: the same short ring every time. "It should also be an interaction item, I should be able to ring it
// manually ... The sound should stack / overlay, not interrupt itself if rung multiple times."
// Parts (Lead, k3): moving.txt kind 'bell' (the hanging bell; pivot at its crown, axis athwartships, angle = largest swing in degrees)
// and kind 'clapper' (of=<bell>; pivot at its hinge, angle = largest swing inside the bell). A click on the bell strikes it.
// 0.9.42.2 (owner 28 Nov 21:27 UTC): the bell group is yoke (headstock) + lever/hook + bell, swinging together on the gudgeons; pivot =
// the gudgeon axis. Kind 'bell_rope' (of=<bell>, pivot = its top at the lever ring) hangs to the upper deck; a pull strikes the bell. Volume x0.75.
// Hours: Sun.sun.localTime (the sun's local time, noon when it is highest) crossing 6, 12, 18 or 24 rings [Bell] HourStrikes strikes.
// No ring while loading or sleeping, nor across a jump in time of more than half an hour (sleep, loading a save).
// Sound: Sounds/swan_bell.wav beside Swan.dll (the owner's recording, trimmed and levelled); each strike is a PlayOneShot, so
// strikes overlap and never cut each other off. Routed to the mixer group of one of her existing sound sources, so the game's volume
// and the indoor muffling apply.
// Credit: ship bell sound "Ship Bell Sound Effect", Sound Library (YouTube, 17 Jul 2020), used under the channel's terms ("Feel free to use the
// uploaded sounds", credit to the original creator, none named); trimmed and levelled for the game.

using System;
using System.Collections;
using System.Globalization;
using System.IO;
using BepInEx.Configuration;
using UnityEngine;

namespace Swan
{
    public class SwanBell : GoPointerButton
    {
        public Transform rope; public Vector3 ropeRest;   // 0.9.42.2: the bell rope's top, from the bell pivot at rest
        const float Gain = 0.75f;   // 0.9.42.2 (owner 28 Nov 21:27 UTC): "very loud, we should lower the decibels by 25% to test"
        public Transform pivot, clapper; public Vector3 axis = Vector3.right, clapperAxis = Vector3.right; public float maxAngle = 6f, clapperMax = 12f;
        AudioSource src; float th, thV, ph, phV, lastStrike = -10f, lastHour = -1f, nextCheck;
        const float W = 4.4f, Z = 0.30f, W2 = 7.5f, Z2 = 0.25f;      // bell: ~1.4 s period; 0.9.51 (L via Lead 14 10 Dec: "slight and brief"): damping 0.12 -> 0.30, settles in ~2 s; clapper quicker, damped more

        static AudioClip clip; static bool clipTried;
        internal static ConfigEntry<float> Volume; internal static ConfigEntry<int> HourStrikes; internal static ConfigEntry<bool> HourRing;

        internal static void Bind(ConfigFile cfg)
        {
            if (Volume != null) return;
            Volume = cfg.Bind("Bell", "BellVolume", 0.25f, new ConfigDescription("Ship's bell loudness (0 = silent)", new AcceptableValueRange<float>(0f, 2f)));
            HourStrikes = cfg.Bind("Bell", "HourStrikes", 2, new ConfigDescription("Strikes rung at 6, 12, 18 and 24 o'clock (sun time)", new AcceptableValueRange<int>(0, 8)));
            HourRing = cfg.Bind("Bell", "RingTheHours", true, "Ring the bell at 6, 12, 18 and 24 o'clock (sun time)");
        }

        internal void Init(Transform boat)
        {
            lookText = "ship's bell";
            src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false; src.spatialBlend = 1f; src.rolloffMode = AudioRolloffMode.Logarithmic; src.minDistance = 4f; src.maxDistance = 300f; src.dopplerLevel = 0f;
            foreach (var a in boat.GetComponentsInChildren<AudioSource>(true)) if (a != src && a.outputAudioMixerGroup != null) { src.outputAudioMixerGroup = a.outputAudioMixerGroup; break; }
            if (!clipTried) { clipTried = true; clip = LoadWav(Path.Combine(Path.Combine(SwanPlugin.Dir, "Sounds"), "swan_bell.wav")); }
            SwanPlugin.Log.LogInfo("bell: " + (clip != null ? clip.length.ToString("0.0", CultureInfo.InvariantCulture) + " s sound" : "NO sound (Sounds/swan_bell.wav)") + ", mixer group " + (src.outputAudioMixerGroup != null ? src.outputAudioMixerGroup.name : "none")
                + ", swing " + maxAngle.ToString("0.#", CultureInfo.InvariantCulture) + " deg" + (clapper != null ? ", clapper " + clapperMax.ToString("0.#", CultureInfo.InvariantCulture) + " deg" : ", no clapper"));
        }

        public override void OnActivate() { if (Time.time - lastStrike > 0.25f) Strike(); }

        internal void Strike()
        {
            lastStrike = Time.time;
            if (clip != null && Volume.Value > 0f) src.PlayOneShot(clip, Gain * Mathf.Clamp(Volume.Value, 0f, 2f));
            thV += (thV >= 0f ? 1f : -1f) * maxAngle * 0.55f * W;   // a push the way she is already swinging (peak about half the largest swing)
        }

        IEnumerator Ring(int n) { for (int i = 0; i < n; i++) { Strike(); yield return new WaitForSeconds(0.9f); } }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            float a = -W * W * th - 2f * Z * W * thV; thV += a * dt; th += thV * dt;
            if (Mathf.Abs(th) > maxAngle) { th = Mathf.Sign(th) * maxAngle; thV *= -0.3f; }
            if (pivot != null) pivot.localRotation = Quaternion.AngleAxis(th, axis);
            if (rope != null && pivot != null) rope.localPosition = pivot.localPosition + pivot.localRotation * ropeRest;   // the rope follows the ring, hanging plumb
            if (clapper != null)
            {
                float b = -W2 * W2 * ph - 2f * Z2 * W2 * phV - a; phV += b * dt; ph += phV * dt;
                if (Mathf.Abs(ph) > clapperMax) { ph = Mathf.Sign(ph) * clapperMax; phV *= -0.2f; }
                clapper.localRotation = Quaternion.AngleAxis(ph, clapperAxis);
            }
            if (Time.time < nextCheck) return; nextCheck = Time.time + 0.25f;
            var sun = Sun.sun; if (sun == null) return;
            float t = sun.localTime;
            if (lastHour < 0f || GameState.currentlyLoading || GameState.sleeping) { lastHour = t; return; }
            float d = t - lastHour; if (d < 0f) d += 24f;
            float from = lastHour; lastHour = t;
            if (d <= 0f || d > 0.5f || !HourRing.Value || HourStrikes.Value <= 0) return;
            float mark = Mathf.Ceil(from / 6f) * 6f; if (mark <= from) mark += 6f;
            if (from + d >= mark)
            {
                SwanPlugin.Log.LogInfo("bell: " + ((int)mark % 24).ToString("00", CultureInfo.InvariantCulture) + ":00 sun time - " + HourStrikes.Value + " strikes");
                StartCoroutine(Ring(HourStrikes.Value));
            }
        }

        internal bool Ready => Time.time - lastStrike > 0.25f;
        // 16-bit PCM WAV (mono or stereo) into an AudioClip
        static AudioClip LoadWav(string path)
        {
            try
            {
                if (!File.Exists(path)) { SwanPlugin.Log.LogWarning("bell: " + path + " missing - the bell is silent"); return null; }
                var b = File.ReadAllBytes(path);
                if (b.Length < 44 || b[0] != 'R' || b[8] != 'W') { SwanPlugin.Log.LogWarning("bell: " + path + " is not a WAV file"); return null; }
                int ch = 0, rate = 0, bits = 0, p = 12, dataAt = -1, dataLen = 0;
                while (p + 8 <= b.Length)
                {
                    string id = System.Text.Encoding.ASCII.GetString(b, p, 4); int len = BitConverter.ToInt32(b, p + 4);
                    if (id == "fmt ") { ch = BitConverter.ToInt16(b, p + 10); rate = BitConverter.ToInt32(b, p + 12); bits = BitConverter.ToInt16(b, p + 22); }
                    else if (id == "data") { dataAt = p + 8; dataLen = Math.Min(len, b.Length - dataAt); break; }
                    p += 8 + len + (len & 1);
                }
                if (dataAt < 0 || bits != 16 || ch < 1 || rate <= 0) { SwanPlugin.Log.LogWarning("bell: " + path + " must be 16-bit PCM (bits " + bits + ", channels " + ch + ")"); return null; }
                int n = dataLen / 2; var f = new float[n];
                for (int i = 0; i < n; i++) f[i] = BitConverter.ToInt16(b, dataAt + i * 2) / 32768f;
                var c = AudioClip.Create("swan_bell", n / ch, ch, rate, false); c.SetData(f, 0);
                return c;
            }
            catch (Exception e) { SwanPlugin.Log.LogWarning("bell: sound not loaded: " + e.Message); return null; }
        }
    }

    // 0.9.42.2: the bell rope hanging to the upper deck; a pull strikes the bell
    public class SwanBellRope : GoPointerButton
    {
        internal SwanBell bell;
        void Awake() { lookText = "bell rope"; }
        public override void OnActivate() { if (bell != null && bell.Ready) bell.Strike(); }
    }
}
