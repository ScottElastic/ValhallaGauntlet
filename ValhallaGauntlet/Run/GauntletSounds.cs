using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Audio;
using ValhallaGauntlet.Ui;

namespace ValhallaGauntlet.Run
{
    /// <summary>What the host can make every game near the arena hear.</summary>
    public enum GauntletSound
    {
        /// <summary>The ready bell, rung.</summary>
        Bell,

        /// <summary>A wave starts.</summary>
        WarHorn,

        /// <summary>A wave is beaten.</summary>
        Victory,

        /// <summary>The Golden Fuling turns up, or its hoard is won.</summary>
        Coins,

        /// <summary>The Golden Fuling gets away.</summary>
        Vanish,
    }

    /// <summary>
    /// The arena's sounds and music, on every game.
    ///
    /// The game has no horn, so the war horn and the victory call are made here, note by note:
    /// a low brass tone built up from its overtones, brighter as it gets louder, with a little
    /// breath at the start. The rest are the game's own effects (Fader's bell, coins, a puff of
    /// smoke).
    ///
    /// The music: near the arena during a run, the game's environment music is the wave's biome
    /// (the Black Forest's, the Swamp's...), and a boss wave has the boss's own. The game plays
    /// that same boss music on its own once the boss shows its health bar; this covers the rest
    /// of the wave.
    /// </summary>
    internal static class GauntletSounds
    {
        public const string SoundRpc = "ValhallaGauntlet_Sound";

        /// <summary>A game further than this from a sound doesn't play it.</summary>
        private const float Reach = 150f;

        /// <summary>Near enough the arena for its music.</summary>
        private const float MusicReach = 90f;

        private const string BellSfx = "sfx_fader_bell";
        private const string CoinsSfx = "sfx_coins_pile_placed";
        private const string VanishVfx = "vfx_odin_despawn";

        /// <summary>The game's music for each biome tier, and for each tier's boss.</summary>
        private static readonly string[] BiomeMusic =
            { "meadows", "blackforest", "swamp", "mountain", "plains", "mistlands", "ashlands", "deepnorth" };

        private static readonly string[] BossMusic =
        {
            "boss_eikthyr", "boss_gdking", "boss_bonemass", "boss_moder", "boss_goblinking", "boss_queen", "boss_fader",
            "boss_frozenking",
        };

        private static AudioClip warHorn;
        private static AudioClip victory;
        private static AudioMixerGroup sfxGroup;
        private static readonly HashSet<string> warned = new HashSet<string>();

        // ---- Host

        /// <summary>Every game near <paramref name="at"/> plays the sound, the host's own included.</summary>
        public static void Broadcast(GauntletSound sound, Vector3 at)
        {
            if (ZRoutedRpc.instance == null)
            {
                Play(sound, at);
                return;
            }

            ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, SoundRpc, (int)sound, at);
        }

        // ---- Every game

        public static void RegisterRpc()
        {
            ZRoutedRpc.instance.Register<int, Vector3>(SoundRpc, (sender, sound, at) =>
            {
                if (RunSnapshot.FromHost(sender)) Play((GauntletSound)sound, at);
            });
        }

        public static void Play(GauntletSound sound, Vector3 at)
        {
            Player player = Player.m_localPlayer;
            if (!player || Vector3.Distance(player.transform.position, at) > Reach) return;

            switch (sound)
            {
                case GauntletSound.Bell:
                    Effect(BellSfx, at);
                    break;
                case GauntletSound.Coins:
                    Effect(CoinsSfx, at);
                    break;
                case GauntletSound.Vanish:
                    Effect(VanishVfx, at);
                    break;
                case GauntletSound.WarHorn:
                    if (GauntletConfig.Horns.Value) PlayClip(warHorn ??= WarHornClip(), at);
                    break;
                case GauntletSound.Victory:
                    if (GauntletConfig.Horns.Value) PlayClip(victory ??= VictoryClip(), at);
                    break;
            }
        }

        /// <summary>One of the game's effect prefabs, the way the game plays them: on this game only, with no network object.</summary>
        public static void Effect(string prefabName, Vector3 at)
        {
            GameObject prefab = ZNetScene.instance ? ZNetScene.instance.GetPrefab(prefabName) : null;
            if (!prefab)
            {
                if (warned.Add(prefabName)) Jotunn.Logger.LogWarning($"No '{prefabName}' in the game; that sound is skipped.");
                return;
            }

            var effects = new EffectList
            {
                m_effectPrefabs = new[] { new EffectList.EffectData { m_prefab = prefab, m_enabled = true, m_variant = -1 } },
            };
            effects.Create(at, Quaternion.identity);
        }

        /// <summary>
        /// A horn, heard across the arena: mostly flat, so everyone in it hears it alike, fading
        /// with distance beyond it. It goes through the game's sound effects volume.
        /// </summary>
        private static void PlayClip(AudioClip clip, Vector3 at)
        {
            var go = new GameObject("ValhallaGauntletHorn");
            go.transform.position = at;
            AudioSource source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.volume = Mathf.Clamp01(GauntletConfig.HornVolume.Value);
            source.spatialBlend = 0.35f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 40f;
            source.maxDistance = Reach;
            source.dopplerLevel = 0f;
            source.priority = 32;
            AudioMixerGroup group = SfxGroup();
            if (group) source.outputAudioMixerGroup = group;
            source.Play();
            Object.Destroy(go, clip.length + 0.5f);
        }

        /// <summary>The game's sound effects mixer, borrowed from one of its effects.</summary>
        private static AudioMixerGroup SfxGroup()
        {
            if (sfxGroup) return sfxGroup;
            GameObject prefab = ZNetScene.instance ? ZNetScene.instance.GetPrefab(BellSfx) : null;
            AudioSource source = prefab ? prefab.GetComponentInChildren<AudioSource>(true) : null;
            sfxGroup = source ? source.outputAudioMixerGroup : null;
            return sfxGroup;
        }

        // ---- The horns, made note by note

        private const int Rate = 44100;

        /// <summary>A long, low call, rising a fourth: "hoo-HOOOO".</summary>
        private static AudioClip WarHornClip() => Horn("ValhallaGauntlet_WarHorn", 3.4f,
            (87.31f, 0f, 0.95f), (116.54f, 0.85f, 2.5f));

        /// <summary>Three notes up to the octave, the last held: a call of triumph.</summary>
        private static AudioClip VictoryClip() => Horn("ValhallaGauntlet_Victory", 2.9f,
            (130.81f, 0f, 0.34f), (196f, 0.3f, 0.34f), (261.63f, 0.6f, 2.1f));

        /// <summary>
        /// A brass horn playing <paramref name="notes"/> (pitch in Hz, start and length in seconds).
        /// Each note swells in, scoops up to its pitch, grows a slow vibrato and dies away; its
        /// overtones grow with its loudness, as a horn's do.
        /// </summary>
        private static AudioClip Horn(string name, float seconds, params (float Hz, float Start, float Length)[] notes)
        {
            int samples = Mathf.CeilToInt(seconds * Rate);
            var data = new float[samples];
            var noise = new System.Random(7);
            const int overtones = 14;

            foreach ((float hz, float start, float length) in notes)
            {
                int from = Mathf.FloorToInt(start * Rate);
                int count = Mathf.Min(samples - from, Mathf.CeilToInt(length * Rate));
                float attack = Mathf.Min(0.18f, length * 0.35f);
                float release = Mathf.Min(0.7f, length * 0.45f);
                double phase = 0;
                float breath = 0f;
                for (int i = 0; i < count; i++)
                {
                    float t = i / (float)Rate;
                    float env = t < attack ? Smooth(t / attack) : t > length - release ? Smooth((length - t) / release) : 1f;
                    env *= 1f + 0.06f * Mathf.Sin(t * 2.3f);

                    // A scoop up to pitch, then a vibrato that grows in after half a second.
                    float vibrato = 0.005f * Smooth(Mathf.Clamp01((t - 0.5f) / 0.6f)) * Mathf.Sin(2f * Mathf.PI * 5.1f * t);
                    float pitch = hz * (1f - 0.05f * Mathf.Exp(-t / 0.07f)) * (1f + vibrato);
                    phase += 2.0 * System.Math.PI * pitch / Rate;

                    float bright = 0.3f + 0.6f * env;
                    float sample = 0f;
                    float weight = 1f;
                    for (int k = 1; k <= overtones; k++)
                    {
                        sample += weight / k * (float)System.Math.Sin(k * phase + 0.4 * k);
                        weight *= bright;
                    }

                    // A breath of air at the start of the note.
                    breath = 0.92f * breath + 0.08f * (float)(noise.NextDouble() * 2.0 - 1.0);
                    sample += breath * 1.5f * Mathf.Exp(-t / 0.12f);

                    data[from + i] += sample * env;
                }
            }

            // Warmth: a soft clip, then up to a steady level.
            float peak = 0f;
            for (int i = 0; i < samples; i++)
            {
                data[i] = (float)System.Math.Tanh(data[i] * 0.9f);
                peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            }

            float gain = peak > 0f ? 0.85f / peak : 1f;
            for (int i = 0; i < samples; i++) data[i] *= gain;

            AudioClip clip = AudioClip.Create(name, samples, 1, Rate, false);

            // Called by reflection: the compiler, seeing the game's newer overloads (spans), can't
            // pick this one against the .NET Framework the mod is built for.
            AccessTools.Method(typeof(AudioClip), nameof(AudioClip.SetData), new[] { typeof(float[]), typeof(int) })
                .Invoke(clip, new object[] { data, 0 });
            return clip;
        }

        private static float Smooth(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        // ---- Music

        /// <summary>The music the arena wants for this game's player right now, or null to leave it to the game.</summary>
        private static string ArenaMusic()
        {
            if (!GauntletConfig.ArenaMusic.Value) return null;
            HudState hud = GauntletHud.Current;
            Player player = Player.m_localPlayer;
            if (hud == null || !player) return null;
            if (Utils.DistanceXZ(player.transform.position, hud.Center) > MusicReach) return null;

            int tier = Mathf.Clamp(hud.Tier, 0, BiomeMusic.Length - 1);
            bool waveOn = hud.Phase == RunPhase.Spawning || hud.Phase == RunPhase.Fighting;
            return hud.Boss && waveOn ? BossMusic[Mathf.Min(tier, BossMusic.Length - 1)] : BiomeMusic[tier];
        }

        /// <summary>
        /// The game's environment music (the biome's, or "home" under a roof by a fire) becomes the
        /// arena's while a run is on. Event music, a boss's own included, still comes first.
        /// </summary>
        [HarmonyPatch(typeof(MusicMan), nameof(MusicMan.GetEnvironmentMusic))]
        private static class ArenaEnvironmentMusic
        {
            private static void Postfix(MusicMan __instance, ref MusicMan.NamedMusic __result)
            {
                string name = ArenaMusic();
                if (name == null) return;
                MusicMan.NamedMusic music = __instance.FindMusic(name);
                if (music != null) __result = music;
            }
        }
    }
}
