using System.Collections.Generic;
using UnityEngine;
using ValhallaGauntlet.Waves;

namespace ValhallaGauntlet.Run
{
    // Gameplay owns the timers. Only appearance changes are written to the player's ZDO.
    // Discrete host cues follow the exact creature ID, even in a pile of identical enemies.
    internal sealed partial class GauntletArt : MonoBehaviour
    {
        private static int Key(string name) => ("ValhallaGauntlet.Art." + name).GetStableHashCode();
        internal static readonly int TwinKey = Key("Twin"), HatKey = Key("Hat"), WarriorKey = Key("Warrior"),
            GateKey = Key("Gate"), ChainKey = Key("Chains"), IceKey = Key("Ice");
        private static readonly int LookKey = Key("Look");
        private static long Clock => ZNet.instance ? (long)(ZNet.instance.GetTimeSeconds() * 1000) : 0;
        internal static void Stamp(ZDO z, int key, float seconds) => z.Set(key, Clock + (long)(seconds * 1000));
        private const string ArtRpc = "ValhallaGauntlet_Art";
        internal enum Cue { Raven, Charm, Tar, Fired }
        private static GauntletArt instance;
        private float now, nextScan;
        private Vector3 eye;
        private long clock;

        internal static void Signal(ZDOID id, Cue kind, Vector3 origin)
        {
            if (ZRoutedRpc.instance == null) return;
            var pkg = new ZPackage();
            pkg.Write(id);
            pkg.Write((int)kind);
            pkg.Write(origin);
            ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, ArtRpc, pkg);
        }

        internal static void RegisterRpc()
        {
            if (instance)
            {
                instance.Clear();
                instance.retryAt = 0;
            }
            ZRoutedRpc.instance.Register<ZPackage>(ArtRpc, (sender, pkg) =>
            {
                if (!instance || !ZNet.instance || ZNet.instance.IsDedicated() || !RunSnapshot.FromHost(sender)) return;
                ZDOID id = pkg.ReadZDOID();
                Cue kind = (Cue)pkg.ReadInt();
                Vector3 at = pkg.ReadVector3();
                if (!Player.m_localPlayer || !((Player.m_localPlayer.transform.position - at).sqrMagnitude < 8100)) return;
                var notes = instance.notes;
                if (!notes.TryGetValue(id, out Note note))
                {
                    if (notes.Count >= 256) return;
                    notes[id] = note = new Note();
                }
                switch (kind)
                {
                    case Cue.Raven: note.Raven = Time.time + GauntletUltimates.MarkSeconds; note.From = at; break;
                    case Cue.Charm:
                        note.Charm = Time.time + GauntletPerks.LokiSeconds;
                        GauntletSounds.ArtSound(PerkFxKind.Charm, at);
                        break;
                    case Cue.Tar: note.Tar = Time.time; break;
                    case Cue.Fired: note.Tar = -100; break;
                }
                instance.nextScan = 0;
            });
        }

        private sealed class Note
        {
            public Vector3 From;
            public float Raven, Charm, Tar = -100;
        }

        private sealed class Actor
        {
            public Character Who;
            public ZDOID Id;
            public MonsterTrait Traits;
            public int Look, Twin;
            public float Ice, Chain, Warrior, Hat, Step, Health, Pulse, Shield, Echo, AttackTime;
            public bool Troll, Attacking, Seen, Frozen, Friendly, Companion;
            public Vector3 Gate;
            public Disguise Skin;
            public readonly Costume Clothes = new();
            private Transform shaken;
            private Quaternion original, tilted;
            public void Shake(float angle)
            {
                Unshake();
                if (!Who.m_visual || Who.m_visual.transform == Who.transform) return;
                shaken = Who.m_visual.transform;
                original = shaken.localRotation;
                tilted = original * Quaternion.Euler(0, 0, angle);
                shaken.localRotation = tilted;
            }
            private void Unshake()
            {
                if (shaken && shaken.localRotation == tilted) shaken.localRotation = original;
                shaken = null;
            }
            public void Restore() { Unshake(); Skin?.Restore(); Clothes.Restore(); }
        }

        private readonly Dictionary<ZDOID, Note> notes = new();
        private readonly Dictionary<Character, Actor> actors = new();
        private readonly List<Character> gone = new();
        private readonly List<ZDOID> expired = new();

        private void Awake() => instance = this;
        private void Clear()
        {
            foreach (Actor a in actors.Values) a.Restore();
            actors.Clear();
            notes.Clear();
            flashes.Clear();
            nextScan = 0;
            if (canvas) canvas.SetActive(false);
        }

        private void OnDisable() => Clear();

        private void OnDestroy()
        {
            Clear();
            if (canvas) Destroy(canvas);
            if (mesh) Destroy(mesh);
            if (instance == this) instance = null;
            ReleaseMaterials();
        }

        internal static void ShieldHit(Character who)
        {
            if (instance && instance.actors.TryGetValue(who, out Actor a)) a.Shield = Time.time + .25f;
        }

        private float Left(ZDO z, int key) => Mathf.Max(0, (z.GetLong(key, 0L) - clock) * .001f);

        private void Scan()
        {
            nextScan = now + .12f;
            expired.Clear();
            foreach (var pair in notes)
                if (pair.Value.Tar + 12 < now && pair.Value.Raven < now && pair.Value.Charm < now)
                    expired.Add(pair.Key);
            foreach (var id in expired) notes.Remove(id);

            foreach (Actor a in actors.Values) a.Seen = false;
            foreach (Character c in Character.GetAllCharacters())
            {
                if (!c || !c.m_nview || !c.m_nview.IsValid() || (c.transform.position - eye).sqrMagnitude > 8100) continue;
                ZDO z = c.m_nview.GetZDO();
                bool player = c is Player;
                if (player && c == Player.m_localPlayer && c.m_nview.IsOwner())
                {
                    int flags = c.IsDead() ? 0 : UltimateEffects.Appearance;
                    if (z.GetInt(LookKey) != flags) z.Set(LookKey, flags);
                }
                if (c.IsDead()) continue;
                int look = player ? z.GetInt(LookKey) : 0;
                bool troll = c is Player p && UltimateEffects.SizeOf(p) > 1;
                float warrior = player ? 0 : Left(z, WarriorKey);
                bool waveMonster = !player && GauntletSpawner.GetRunId(c) != 0;
                bool ally = !player && GauntletRun.AllyOf(c) != 0;
                if (!troll && look == 0 && warrior <= 0 && !waveMonster && !ally) continue;
                bool friendly = ArtState.FriendlyBody(ally, waveMonster, waveMonster && GauntletSpawner.IsJoined(c),
                    waveMonster && c.IsTamed(), z.GetLong(WarriorKey, 0L) != 0);
                MonsterTrait traits = MonsterTraitEffects.Traits(c);
                int twin = z.GetInt(TwinKey);
                float ice = Left(z, IceKey), chain = Left(z, ChainKey), hat = Left(z, HatKey);
                actors.TryGetValue(c, out Actor a);
                if (a != null && a.Frozen && ice <= 0) Burst(PerkFxKind.Shatter, c.GetCenterPoint(), default);
                if (!troll && look == 0 && traits == 0 && twin == 0 && ice + chain + warrior + hat <= 0 &&
                    !notes.ContainsKey(z.m_uid) && !UltimateEffects.IsMarked(c) && !friendly) continue;

                if (a == null)
                    actors[c] = a = new Actor { Who = c, Id = z.m_uid, Health = c.GetHealth() };
                a.Seen = true;
                a.Traits = traits;
                a.Troll = troll;
                a.Friendly = friendly;
                a.Companion = friendly && ally; // Forge animals and Wolf Pack, excluding temporary charms.
                a.Look = look;
                a.Twin = twin;
                a.Warrior = warrior;
                if (warrior > 0) a.Gate = z.GetVec3(GateKey, c.transform.position);
                a.Frozen = ice > 0;
                a.Ice = now + ice;
                a.Chain = now + chain;
                a.Hat = hat;
                float hp = c.GetHealth();
                if (hp < a.Health)
                {
                    a.Shield = now + .23f;
                    if ((traits & MonsterTrait.Armored) != 0) Burst(PerkFxKind.Spark, c.GetCenterPoint(), default);
                }
                if (hp > a.Health) a.Pulse = now + .52f;
                a.Health = hp;
            }
            gone.Clear();
            foreach (var pair in actors)
                if (!pair.Value.Seen) { pair.Value.Restore(); gone.Add(pair.Key); }
            foreach (var c in gone) actors.Remove(c);
        }

        private float retryAt;
        private void LateUpdate()
        {
            if (Time.time < retryAt) return;
            try { RenderArena(); }
            catch (System.Exception ex)
            {
                // A missing shader or a modded creature should never leave a player hidden.
                retryAt = Time.time + 5;
                Clear();
                Jotunn.Logger.LogWarning("Restored arena models after an effects error: " + ex);
            }
        }

        private void RenderArena()
        {
            if (!Player.m_localPlayer || !ZNet.instance || ZNet.instance.IsDedicated())
            {
                if (actors.Count + flashes.Count + notes.Count > 0 || (canvas && canvas.activeSelf)) Clear();
                return;
            }
            eye = Player.m_localPlayer.transform.position;
            now = Time.time;
            clock = Clock;
            if (now >= nextScan) Scan();
            if (actors.Count == 0 && flashes.Count == 0 && (!canvas || !canvas.activeSelf)) return;
            vertices.Clear(); colors.Clear(); indices.Clear();
            opacity = 1;
            foreach (Actor a in actors.Values)
            {
                Character c = a.Who;
                if (!c || c.IsDead() || !c.m_nview || !c.m_nview.IsValid() || Polymorph.IsChanged(c))
                {
                    a.Restore(); a.Skin = null;
                    continue;
                }
                if (a.Troll)
                {
                    a.Skin ??= new Disguise(c);
                    a.Skin.Animate(c);
                }
                else if (a.Skin != null) { a.Skin.Restore(); a.Skin = null; }
                Draw(a, c);
            }
            DrawBursts();
            Submit();
        }

        private void Draw(Actor a, Character c)
        {
            Transform tr = c.transform;
            Vector3 feet = tr.position, mid = c.GetCenterPoint(), up = tr.up, right = tr.right, forward = tr.forward;
            float height = Mathf.Clamp(c.GetHeight(), .4f, 12), radius = Mathf.Clamp(c.GetRadius(), .22f, 5);
            Vector3 eyes = c.m_eye ? c.m_eye.position : feet + up * height * .87f + forward * radius * .75f;
            Vector3 velocity = c.GetVelocity();
            float speed = velocity.magnitude;
            float phase = now + (a.Id.ID % 97) * .71f;
            bool attacking = c.InAttack();
            if (attacking && !a.Attacking) a.AttackTime = now + .65f;
            a.Attacking = attacking;
            if (a.Look != 0) Hero(a, feet, mid, eyes, right, forward, velocity);
            bool giant = a.Troll || (a.Traits & MonsterTrait.Giant) != 0;
            bool fire = (a.Traits & MonsterTrait.Fiery) != 0;
            bool fast = (a.Traits & MonsterTrait.Fast) != 0;
            if ((giant || fire || fast) && speed > 1 && now >= a.Step && c.IsOnGround())
            {
                a.Step = now + (giant ? .43f : .26f);
                Vector3 foot = feet + right * (Sin(phase * 8) > 0 ? .22f : -.22f) + U * .07f;
                if (giant || fast) Burst(PerkFxKind.Dust, foot, new Vector3(giant ? 1 : .4f, 0, 0));
                if (fire) Burst(PerkFxKind.Scorch, foot, forward);
            }
            if (a.Traits != 0 || a.Twin != 0 || a.Hat > 0 || a.Warrior > 0 || !(c is Player))
                Creature(a, c, feet, mid, eyes, right, forward, radius, height, phase);
            a.Clothes.Update(a, now);
        }
    }
}
