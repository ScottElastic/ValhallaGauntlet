using System.Collections.Generic;
using System.Linq;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;
using ValhallaGauntlet.Run;
using ValhallaGauntlet.Ui;

namespace ValhallaGauntlet.Arena
{
    /// <summary>
    /// The arena's two props, either side of the armory gate: the rune stone that starts a run and
    /// picks its difficulty, and the bell fighters ring when they're ready for the next wave.
    ///
    /// Both are copies of the game's own pieces with their own behaviour taken out and the
    /// mod's put in: the rune stone is Eikthyr's boss stone from the starting temple, the bell is
    /// the frame that holds Fader's bell, with the bell hung in it. They're registered on every
    /// game (everyone runs the mod), so everyone sees and uses the same ones. Anyone can use them;
    /// what they do is sent to the host, which runs the gauntlet.
    /// </summary>
    internal static class ArenaProps
    {
        public const string RuneStoneName = "ValhallaGauntlet_RuneStone";
        public const string ReadyBellName = "ValhallaGauntlet_ReadyBell";

        private const string RuneStoneTemplate = "BossStone_Eikthyr";
        private const string BellHolderTemplate = "fader_bellholder";
        private const string BellItem = "Bell";

        public const string StoneRpc = "ValhallaGauntlet_Stone";
        public const string BellRpc = "ValhallaGauntlet_Bell";
        public const string VoteRpc = "ValhallaGauntlet_CurseVote";

        /// <summary>What a player asked the rune stone for.</summary>
        public enum StoneAction
        {
            Start,
            NextDifficulty,
            End,
        }

        public static void Register() => PrefabManager.OnVanillaPrefabsAvailable += Create;

        private static void Create()
        {
            PrefabManager.OnVanillaPrefabsAvailable -= Create;
            CreateRuneStone();
            CreateBell();
        }

        private static void CreateRuneStone()
        {
            if (!PrefabManager.Instance.GetPrefab(RuneStoneTemplate))
            {
                Jotunn.Logger.LogWarning($"No '{RuneStoneTemplate}' to make the rune stone from; arenas are built without it.");
                return;
            }

            GameObject stone = PrefabManager.Instance.CreateClonedPrefab(RuneStoneName, RuneStoneTemplate);
            Strip(stone);
            stone.AddComponent<GauntletRuneStone>();
            PrefabManager.Instance.AddPrefab(new CustomPrefab(stone, fixReference: false));
        }

        private static void CreateBell()
        {
            GameObject template = PrefabManager.Instance.GetPrefab(BellHolderTemplate);
            if (!template)
            {
                Jotunn.Logger.LogWarning($"No '{BellHolderTemplate}' to make the ready bell from; arenas are built without it.");
                return;
            }

            GameObject bell = PrefabManager.Instance.CreateClonedPrefab(ReadyBellName, BellHolderTemplate);

            // Hang the bell where the frame's item stand would show it, the way the stand does:
            // a copy of the item's "attach" model.
            ItemStand stand = bell.GetComponentInChildren<ItemStand>(true);
            Transform hook = stand ? stand.m_attachOther : null;
            GameObject item = PrefabManager.Instance.GetPrefab(BellItem);
            Transform model = item ? item.transform.Find("attach") : null;
            if (hook && model)
            {
                GameObject hung = Object.Instantiate(model.gameObject, hook, false);
                hung.name = "bell";
                hung.transform.localPosition = Vector3.zero;
                hung.transform.localRotation = Quaternion.identity;
                foreach (Rigidbody body in hung.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(body);
            }
            else
            {
                Jotunn.Logger.LogWarning("Couldn't hang the bell in the ready bell's frame; it's rung all the same.");
            }

            Strip(bell);
            bell.AddComponent<GauntletBell>();
            PrefabManager.Instance.AddPrefab(new CustomPrefab(bell, fixReference: false));
        }

        /// <summary>
        /// Takes out everything that made the piece do something in the game (a boss stone's
        /// trophies, an item stand, being destroyed), so only the mod's behaviour is left.
        /// </summary>
        private static void Strip(GameObject prefab)
        {
            var doomed = new List<Component>();
            foreach (Component c in prefab.GetComponentsInChildren<Component>(true))
            {
                if (!c || c is Transform) continue;
                bool behaviour = c is Hoverable || c is Interactable || c is BossStone || c is RuneStone || c is ItemStand ||
                                 c is Destructible || c is DropOnDestroyed || c is WearNTear;
                bool childNetwork = c.gameObject != prefab && (c is ZNetView || c is ZSyncTransform);
                if (behaviour || childNetwork) doomed.Add(c);
            }

            foreach (Component c in doomed) Object.DestroyImmediate(c);
        }

        // ---- Asking the host

        public static void RegisterRpc()
        {
            ZRoutedRpc.instance.Register<int, bool, Vector3>(VoteRpc, (sender, ballot, accept, at) =>
            {
                if (RunHost.IsMe && GauntletRun.Instance) GauntletRun.Instance.OnCurseVote(sender, ballot, accept, at);
            });
            ZRoutedRpc.instance.Register<int, Vector3>(StoneRpc, (sender, action, at) =>
            {
                if (RunHost.IsMe && GauntletRun.Instance) GauntletRun.Instance.OnRuneStone(sender, (StoneAction)action, at);
                else RunHost.ServerStone(sender, (StoneAction)action, at);
            });
            ZRoutedRpc.instance.Register<Vector3>(BellRpc, (sender, at) =>
            {
                if (RunHost.IsMe && GauntletRun.Instance) GauntletRun.Instance.OnBell(sender, at);
            });
        }

        public static void AskStone(StoneAction action, Vector3 at)
        {
            // On a dedicated server the difficulty is the server's own setting, so it changes it.
            if (action == StoneAction.NextDifficulty && RunHost.OnDedicated)
            {
                long server = RunHost.ServerUid;
                if (server != 0L) ZRoutedRpc.instance.InvokeRoutedRPC(server, StoneRpc, (int)action, at);
                return;
            }

            ToHost(StoneRpc, (int)action, at);
        }

        public static void AskBell(Vector3 at) => ToHost(BellRpc, at);

        public static void AskVote(int ballot, bool accept, Vector3 at) => ToHost(VoteRpc, ballot, accept, at);

        internal static void ToHost(string rpc, params object[] args)
        {
            ZNet net = ZNet.instance;
            if (!net || ZRoutedRpc.instance == null) return;
            long host = RunHost.Address;
            if (host == 0L) return;
            ZRoutedRpc.instance.InvokeRoutedRPC(host, rpc, args);
        }

        /// <summary>"[E]" or "[Shift + E]", with the player's own keys, as the game shows them.</summary>
        public static string Key(bool alt) =>
            alt ? "[<color=yellow><b>$KEY_AltPlace + $KEY_Use</b></color>]" : "[<color=yellow><b>$KEY_Use</b></color>]";

        public static string Localize(string text) =>
            Localization.instance != null ? Localization.instance.Localize(text) : text;
    }

    /// <summary>
    /// The rune stone, on every game: begins a run (on the difficulty it shows), changes that
    /// difficulty, shows the arena's record for it, and during a run can end it.
    /// </summary>
    internal class GauntletRuneStone : MonoBehaviour, Hoverable, Interactable
    {
        private const float ConfirmSeconds = 5f;

        private float endAsked = float.NegativeInfinity;
        private ZNetView table;
        private float tableLookup;

        public string GetHoverName() => "Rune stone of the Gauntlet";

        public float GetHoverOffset() => 0f;

        public string GetHoverText()
        {
            var lines = new List<string> { "Rune stone of the Gauntlet" };
            HudState run = GauntletHud.Current;
            if (run != null)
            {
                lines.Add($"The gauntlet is on: wave {run.Wave}, {run.Difficulty}.");
                if (run.VoteId != 0)
                {
                    int need = run.VoteEligible / 2 + 1;
                    lines.Add($"Curse challenge: <color=orange>{run.VoteCurse}</color>");
                    if (GauntletCurses.TryParse(run.VoteCurse, out Curse curse)) lines.Add($"<size=14>{GauntletCurses.Blurb(curse)}</size>");
                    lines.Add($"Beat wave {run.Wave} with it: {GauntletHud.ChallengeReward(run)}");
                    lines.Add($"For it: {run.VoteYes} of {run.VoteEligible} (it takes {need})");
                    if (run.CanVote) lines.Add($"{ArenaProps.Key(false)} " + (run.MyVote ? "Take your vote back" : "Vote for it"));
                    else lines.Add("<size=14>Only the run's players, alive at the arena, can vote.</size>");
                }
                lines.Add($"{ArenaProps.Key(true)} End the run");
                return ArenaProps.Localize(string.Join("\n", lines.ToArray()));
            }

            Difficulty difficulty = GauntletConfig.DefaultDifficulty.Value;
            lines.Add($"{ArenaProps.Key(false)} Begin the gauntlet on {difficulty}");
            string choices = string.Join(" · ", System.Enum.GetValues(typeof(Difficulty)).Cast<Difficulty>()
                .Select(d => d == difficulty ? $"<color=orange>{d}</color>" : d.ToString()).ToArray());
            lines.Add($"{ArenaProps.Key(true)} Difficulty: {choices}");
            lines.Add(Record(difficulty));
            lines.Add("<size=14>Everyone in the arena or the armory when it begins takes part.</size>");
            return ArenaProps.Localize(string.Join("\n", lines.ToArray()));
        }

        public bool Interact(Humanoid user, bool hold, bool alt)
        {
            if (hold || user != Player.m_localPlayer) return false;
            HudState run = GauntletHud.Current;
            if (run != null)
            {
                if (!alt)
                {
                    endAsked = float.NegativeInfinity;
                    if (run.VoteId != 0 && run.CanVote)
                    {
                        ArenaProps.AskVote(run.VoteId, !run.MyVote, transform.position);
                        return true;
                    }
                    user.Message(MessageHud.MessageType.Center, $"The gauntlet is on: wave {run.Wave}.");
                    return true;
                }

                if (Time.time - endAsked > ConfirmSeconds)
                {
                    endAsked = Time.time;
                    user.Message(MessageHud.MessageType.Center, "End the run? Do it again to end it.");
                    return true;
                }

                endAsked = float.NegativeInfinity;
                ArenaProps.AskStone(ArenaProps.StoneAction.End, transform.position);
                return true;
            }

            ArenaProps.AskStone(alt ? ArenaProps.StoneAction.NextDifficulty : ArenaProps.StoneAction.Start, transform.position);
            return true;
        }

        public bool UseItem(Humanoid user, ItemDrop.ItemData item) => false;

        /// <summary>The arena's record on a difficulty, from its table.</summary>
        private string Record(Difficulty difficulty)
        {
            if (!table && Time.time >= tableLookup)
            {
                tableLookup = Time.time + 3f;
                table = ArenaBuilder.FindTable(transform.position, out _);
            }

            if (!table || !table.IsValid()) return "";
            GauntletScore.RecordKeys(difficulty, out int waveKey, out int byKey);
            int best = table.GetZDO().GetInt(waveKey);
            return best > 0 ? $"Best on {difficulty}: wave {best} ({table.GetZDO().GetString(byKey)})" : $"No record on {difficulty} yet";
        }
    }

    /// <summary>
    /// The ready bell, on every game. Between waves each fighter rings it when they're ready;
    /// once they all have, the wave comes sooner. Anyone can ring it, any time, to hear it.
    /// </summary>
    internal class GauntletBell : MonoBehaviour, Hoverable, Interactable
    {
        private const float Cooldown = 1.5f;
        private float rungAt = float.NegativeInfinity;

        public string GetHoverName() => "Ready bell";

        public float GetHoverOffset() => 0f;

        public string GetHoverText()
        {
            HudState run = GauntletHud.Current;
            string text = "Ready bell";
            if (run != null && run.Phase == RunPhase.Intermission)
            {
                text += $"\n{ArenaProps.Key(false)} Ring: I'm ready for wave {run.Wave}";
                if (run.ReadyNeeded > 0) text += $"\nReady: {run.Ready} of {run.ReadyNeeded}";
            }
            else
            {
                text += $"\n{ArenaProps.Key(false)} Ring" +
                        (run == null ? "\n<size=14>Between waves, fighters ring it when they're ready, and the wave comes sooner.</size>" : "");
            }

            return ArenaProps.Localize(text);
        }

        public bool Interact(Humanoid user, bool hold, bool alt)
        {
            if (hold || user != Player.m_localPlayer || Time.time - rungAt < Cooldown) return false;
            rungAt = Time.time;
            ArenaProps.AskBell(transform.position);
            return true;
        }

        public bool UseItem(Humanoid user, ItemDrop.ItemData item) => false;
    }
}
