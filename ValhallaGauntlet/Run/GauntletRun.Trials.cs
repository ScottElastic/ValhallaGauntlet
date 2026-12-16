using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ValhallaGauntlet.Arena;
using ValhallaGauntlet.Armory;
using ValhallaGauntlet.Waves;

namespace ValhallaGauntlet.Run
{
    internal partial class GauntletRun
    {
        internal const string PortalRpc = "ValhallaGauntlet_Pit";
        internal const string FallenRpc = "ValhallaGauntlet_PitFall";
        internal const string SupplyRpc = "ValhallaGauntlet_Supplies";
        private readonly HashSet<Fighter> volunteers = new();
        private readonly HashSet<Fighter> knockedOut = new();
        private readonly Dictionary<ZDOID, float> lastBolt = new();
        private int secretWave;
        private SecretTrial trial;
        private float enteredAt, nextBatch, objectiveTick, missingSince;
        private readonly List<GauntletPlayer> trialPlayers = new();
        private Vector3 Pit => TrialRoom.Floor(site.Center);

        internal static void RegisterTrialRpc()
        {
            ZRoutedRpc.instance.Register<int, int>(PortalRpc, (sender, run, wave) =>
            {
                if (RunHost.IsMe && Instance && Instance.runId == run && Instance.secretWave == wave)
                    Instance.TogglePortal(sender);
            });
            ZRoutedRpc.instance.Register<int, int>(FallenRpc, (sender, run, wave) =>
            {
                if (!RunHost.IsMe || !Instance || Instance.runId != run || Instance.trial?.Wave != wave) return;
                Fighter f = Instance.PlayerFighter(sender);
                if (f != null && Instance.volunteers.Contains(f)) Instance.KnockOut(f);
            });
            ZRoutedRpc.instance.Register<ZDOID, int>(SupplyRpc, (sender, attacker, slot) =>
            {
                if (RunHost.IsMe && Instance) Instance.BarrelHit(sender, attacker, slot);
            });
        }

        private void OpenPortal(int wave)
        {
            // When outside inventories are allowed, a player's personal gold can't be distinguished.
            if (!GauntletConfig.PutGearAside.Value) return;
            secretWave = wave;
            PerkFx.Broadcast(PerkFxKind.Gate, site.Center);
            Announce($"{SecretTrial.Name(wave)}! Optional portal at the center. Everyone must agree. {SecretTrial.Risk}");
        }

        private void ClosePortal()
        {
            secretWave = 0;
            trial = null;
            volunteers.Clear();
            knockedOut.Clear();
            lastBolt.Clear();
        }

        private void TogglePortal(long sender)
        {
            if (!GauntletConfig.PutGearAside.Value || Phase != RunPhase.Intermission || secretWave == 0 || PhaseTimer <= 0 || Paused) return;
            Fighter f = PlayerFighter(sender);
            if (f == null) return;
            GauntletPlayers.Collect(players);
            if (!AtPortal(f)) return;
            if (!volunteers.Remove(f)) volunteers.Add(f);
            ready.Remove(f);
            UpdatePortal();
            SendHud();
        }

        private bool AtPortal(Fighter f) => players.Any(p => p.PeerId == f.PeerId && p.Alive &&
            Vector3.Distance(p.Position, site.Center) <= 6f);

        // Walking away withdraws a vote. A dead or disconnected teammate can't silently consent.
        private void UpdatePortal()
        {
            volunteers.RemoveWhere(f => !AtPortal(f));
            if (volunteers.Count == 0) return;
            int people = fighters.Count(f => !f.IsBot);
            if (people == 0 || volunteers.Count != people || Paused || PhaseTimer <= 0) return;
            trial = new SecretTrial(secretWave, people, GauntletConfig.ToWaveSettings(Difficulty).SizeMultiplier);
            Phase = RunPhase.Trial;
            ready.Clear();
            enteredAt = Time.time;
            nextBatch = objectiveTick = missingSince = 0;
            SendHud(); // build local collision on every peer before moving anyone
            foreach (Fighter f in volunteers)
            {
                Vector3 offset = Quaternion.Euler(0, f.Station * 137.5f, 0) * Vector3.forward * 5f;
                Teleport(f, Pit + offset + Vector3.up * 2.5f, Quaternion.LookRotation(-offset));
            }
            Announce($"{SecretTrial.Name(secretWave)}! {SecretTrial.Goal(secretWave)}." +
                (trial.Timed ? $" You have {trial.Limit:0} seconds." : ""));
        }

        private string TrialStatus()
        {
            if (secretWave == 0) return "";
            if (trial == null) return $"Center portal · {SecretTrial.Name(secretWave)} · {volunteers.Count}/{fighters.Count(f => !f.IsBot)}";
            if (nextBatch == 0) return "Entering the vault…";
            int seconds = Mathf.CeilToInt(trial.Limit - trial.Elapsed);
            if (secretWave == 20) return $"{(trial.Occupied ? "Lit" : "Empty")} · {trial.Held:0.0}/{SecretTrial.HoldSeconds}s · {seconds}s left";
            if (secretWave == 25) return (trial.Lit < SecretTrial.RelayStops ? $"Circle {trial.Lit + 1}/{SecretTrial.RelayStops}" : "Back to the center!") + $" · {seconds}s left";
            string supplies = trial.Raid ? $" · {trial.Remaining} barrels · {trial.Integrity} hits left" : "";
            return $"{trial.Left + mobs.Count} foes · {volunteers.Count - knockedOut.Count} standing{supplies}";
        }

        // The first spawn starts the clock. Sample faster than the 1 Hz roster refresh
        // so running across a relay ring counts without polling the network every frame.
        private void UpdateTrialClock(float dt)
        {
            if (trial == null) return;
            if (knockedOut.Count == volunteers.Count) { FinishTrial(TrialResult.Wiped); return; }
            if (!trial.Timed || nextBatch == 0 || missingSince != 0) return;
            objectiveTick += dt;
            if (objectiveTick < .1f) return;
            GauntletPlayers.Collect(trialPlayers);
            bool onMark = false;
            foreach (var p in trialPlayers)
            {
                if (!p.Alive || !TrialRoom.Contains(Pit, p.Position) ||
                    !volunteers.Any(f => p.PeerId == f.PeerId && !knockedOut.Contains(f))) continue;
                Vector3 local = p.Position - Pit;
                if (!trial.OnMark(local.x, local.y, local.z)) continue;
                onMark = true;
                break;
            }
            int old = trial.Display;
            trial.Advance(objectiveTick, onMark);
            objectiveTick = 0;
            TrialResult result = trial.Result(volunteers.Count - knockedOut.Count, mobs.Count);
            if (result != TrialResult.Playing)
            {
                FinishTrial(result);
                return;
            }
            if (old != trial.Display) SendHud();
        }

        private void KnockOut(Fighter f)
        {
            if (!knockedOut.Add(f)) return;
            f.Deaths++;
            f.Destination = null;
            Announce($"{f.Name} is out of the trial!");
            if (f.WasAlive) SendToArmory(f);
        }

        private void MaintainTrial()
        {
            bool missing = volunteers.Any(f => !knockedOut.Contains(f) &&
                (!f.WasAlive || !TrialRoom.Contains(Pit, f.Position)));
            if (nextBatch == 0)
            {
                // Allow network travel and a short landing before the first attack.
                if (Time.time - enteredAt > 12)
                {
                    FinishTrial(TrialResult.Cancelled);
                    return;
                }
                if (Time.time - enteredAt < 3 || missing) return;
                foreach (Fighter f in volunteers) f.Destination = null;
            }
            // A position update can beat the knockout RPC. Only confirmed falls count as a wipe.
            // Give delayed peers time to catch up before cancelling an interrupted trial.
            if (missing)
            {
                if (missingSince == 0) missingSince = Time.time;
                else if (Time.time - missingSince >= 3f) FinishTrial(TrialResult.Cancelled);
                return;
            }
            missingSince = 0f;

            for (int i = mobs.Count - 1; i >= 0; --i)
            {
                Mob mob = mobs[i];
                ZDO zdo = ZDOMan.instance.GetZDO(mob.Id);
                if (zdo == null)
                {
                    mobs.RemoveAt(i);
                    Kills++;
                    continue;
                }
                // Never turn a failed simulation into free loot or a lost stake.
                if (!TrialRoom.Contains(Pit, zdo.GetPosition()) || !zdo.HasOwner())
                {
                    if (++mob.OutsideSeconds >= 5) { FinishTrial(TrialResult.Cancelled); return; }
                }
                else mob.OutsideSeconds = 0;
                ZNetView view = ZNetScene.instance.FindInstance(zdo);
                if (view && view.IsValid() && view.IsOwner()) GauntletSpawner.MakeHostile(view.GetComponent<Character>());
            }
            TrialResult result = trial.Result(volunteers.Count - knockedOut.Count, mobs.Count);
            if (result != TrialResult.Playing) { FinishTrial(result); return; }

            int batch = trial.Batch(mobs.Count, Time.time - nextBatch);
            if (batch == 0) return;
            nextBatch = Time.time;
            for (int i = 0; i < batch; ++i)
            {
                Vector3 radial = Quaternion.Euler(0, 360f * i / batch + trial.Spawned / trial.Group * 21, 0) * Vector3.forward;
                var kind = new WaveCreature(trial.Prefab, secretWave / 5, 1);
                var order = new SpawnOrder { Creature = kind, Level = trial.NextLevel() };
                Character mob = GauntletSpawner.Spawn(order, Pit + radial * 10 + Vector3.up * .35f, runId);
                if (!mob || !(mob.GetBaseAI() is MonsterAI))
                {
                    if (mob) GauntletSpawner.Despawn(mob.gameObject);
                    FinishTrial(TrialResult.Cancelled);
                    return;
                }
                mob.m_nview.GetZDO().Set(TrialRoom.TrialKey, secretWave);
                BaseAI ai = mob.GetBaseAI();
                ai.m_afraidOfFire = ai.m_avoidFire = false;
                if (trial.Raid) ai.SetAggravated(true, BaseAI.AggravatedReason.Damage);
                GauntletSpawner.SuppressLoot(mob);
                mobs.Add(new Mob { Id = mob.GetZDOID(), Order = order });
                trial.Added();
            }
        }

        private void BarrelHit(long sender, ZDOID attacker, int slot)
        {
            if (trial == null || !trial.Raid || !mobs.Any(m => m.Id == attacker)) return;
            ZDO zdo = ZDOMan.instance?.GetZDO(attacker);
            if (zdo == null || zdo.GetOwner() != sender || zdo.GetInt(TrialRoom.TrialKey) != 15 ||
                (lastBolt.TryGetValue(attacker, out float last) && Time.time - last < .6f)) return;
            if (!trial.Hit(slot)) return;
            lastBolt[attacker] = Time.time;
            if (SecretTrial.Hits(trial.Supplies, slot) == 0)
                PerkFx.Broadcast(PerkFxKind.Shatter, Pit + TrialRoom.BarrelOffset(slot));
            SendHud();
        }

        private void ReturnFromTrial()
        {
            foreach (Fighter f in volunteers)
            {
                f.Destination = null;
                if (f.WasAlive) SendToArmory(f);
            }
            // Recover anything dropped during combat, including overflow from a full pack.
            foreach (ZNetView view in ArenaBuilder.Within(Pit, 22))
            {
                if (view.GetZDO().GetInt(RunSnapshot.RunItemKey) != runId || view.transform.position.y < Pit.y - 10) continue;
                if (!view.IsOwner()) view.ClaimOwnership();
                Vector3 at = site.ToWorld(site.Layout.ArmoryEntry) + Vector3.up;
                view.transform.position = at;
                if (view.TryGetComponent(out Rigidbody body)) body.position = at;
                view.GetZDO().SetPosition(at);
            }
        }

        private void FinishTrial(TrialResult result)
        {
            int coins = SecretTrial.Reward(secretWave);
            string name = SecretTrial.Name(secretWave);
            Jotunn.Logger.LogInfo($"{name} {result} after {Time.time - enteredAt:0}s, {trial.Spawned}/{trial.Total} spawned, " +
                $"{volunteers.Count - knockedOut.Count}/{volunteers.Count} standing, {trial.Remaining} barrels.");
            if (result == TrialResult.Wiped)
            {
                // A portal interrupts the next break, so identify the completed wave in the result.
                // End handles the vault exit, cleanup, personal gear restoration and score screen.
                End($"Your party fell in {name} after wave {secretWave}. {Kills} kills.");
                return;
            }
            DespawnAll();
            ReturnFromTrial();
            ClosePortal();
            // Resume the same break. No new gear roll, wave credit, curse ballot or portal.
            Phase = RunPhase.Intermission;
            PhaseTimer = Mathf.Max(30, PhaseTimer);
            warned = false;
            emptySeconds = 0;
            SendHud();
            if (result == TrialResult.Won)
            {
                GauntletSounds.Broadcast(GauntletSound.Victory, site.Center);
                PayCoins(coins, $" for {name}");
                secretsWon++;
                if (PerksOn) GrantPerks(1, 0);
                Announce($"{name} won! {coins} coins" + (PerksOn ? " and one extra perk pick" : "") + " each.");
                SendHud();
            }
            else if (result == TrialResult.Lost)
            {
                foreach (Fighter f in fighters.Where(f => !f.IsBot)) RunCoins.Forfeit(Who(f), runId);
                RunCoins.ClearStashes(site, runId);
                Announce($"{name} failed! All run coins lost. Your gear and defenses are safe.");
            }
            else Announce("Trial cancelled. No reward or penalty.");
        }
    }
}
