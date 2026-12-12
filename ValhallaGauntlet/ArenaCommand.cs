using System.Collections.Generic;
using System.Linq;
using Jotunn.Entities;
using UnityEngine;
using ValhallaGauntlet.Arena;
using ValhallaGauntlet.Armory;
using ValhallaGauntlet.Run;

namespace ValhallaGauntlet
{
    /// <summary><c>arena build | rebuild | clear | portal | info | start | stop | skip | status | score | difficulty | bots | curse | chain | trap | restore | plan | items | pieces</c> in the F5 console.</summary>
    internal class ArenaCommand : ConsoleCommand
    {
        public override string Name => "arena";

        public override string Help =>
            "Valhalla Gauntlet: build (arena around you, armory the way you face) | rebuild (in place, with the current layout) | clear | info | " +
            "portal [remove] (the far end of the armory's portal, a few metres ahead of you) | " +
            "start [wave] [easy|normal|hard] | stop | skip | status | score (the last run's score) | difficulty [easy|normal|hard] (for runs started without one) | " +
            "path [warrior|archer|mage] (yours for the run: choose once, at the start) | " +
            "perks (yours, and what's on offer) | perk <1-3|name> (pick one, between waves) | perk give <name> (host, for testing) | " +
            "ult (your ultimate, or the ones on offer) | ult <1-3|name> (choose one, between waves) | ult use (same as the key) | " +
            "ult give <name> (host, for testing: yours at once, ready to use) | " +
            "bots [count] (stand-in fighters for the next run) | chain [none] (harpoon the next wave together) | curse [name|random|none] (curse the next wave, or list the curses) | " +
            "trap [spikes|vent|log|random|none] (add a trap to the next wave, or list the traps) | " +
            "restore (get back gear a run put aside, if it didn't come back) | plan [wave] [easy|normal|hard] | items [filter] | pieces [filter]";

        public override List<string> CommandOptionList() =>
            new List<string> { "build", "rebuild", "clear", "portal", "info", "start", "stop", "skip", "status", "score", "difficulty", "path", "perks", "perk", "ult", "bots", "curse", "chain", "trap", "restore", "plan", "items", "pieces" };

        public override void Run(string[] args)
        {
            string sub = args.Length > 0 ? args[0].ToLowerInvariant() : "status";
            string arg = args.Length > 1 ? args[1] : null;
            GauntletRun run = GauntletRun.Instance;
            switch (sub)
            {
                case "build":
                    ArenaBuilder.Build();
                    break;
                case "rebuild":
                    ArenaBuilder.Rebuild();
                    break;
                case "clear":
                    ArenaBuilder.Clear();
                    break;
                case "portal":
                    Print(arg != null && arg.ToLowerInvariant() == "remove" ? ArenaPortal.Remove() : ArenaPortal.Place());
                    break;
                case "bots":
                    Print(run.SetBots(arg));
                    break;
                case "curse":
                    // Names may have a space in them: "arena curse ice rink".
                    Print(run.CurseNextWave(args.Length > 1 ? string.Join(" ", args.Skip(1).ToArray()) : null));
                    break;
                case "chain":
                    Print(run.HarpoonNextWave(arg));
                    break;
                case "trap":
                case "traps":
                    // Names may have a space in them: "arena trap fire vent".
                    Print(run.TrapNextWave(args.Length > 1 ? string.Join(" ", args.Skip(1).ToArray()) : null));
                    break;
                case "restore":
                    Print(RunSnapshot.RestoreCommand());
                    break;
                case "info":
                    ArenaBuilder.Info();
                    break;
                case "start":
                    Print(RunHost.OnDedicated && !RunHost.IsMe ? RunHost.AskToStart(ParseWave(args), ParseDifficulty(args)) :
                        RunHost.CommandRefusal("start a run from the console") ?? run.StartRun(ParseWave(args), ParseDifficulty(args)));
                    break;
                case "stop":
                    Print(run.StopRun());
                    break;
                case "skip":
                    Print(RunHost.CommandRefusal("skip ahead") ?? run.Skip());
                    break;
                case "status":
                    Print(run.Status());
                    break;
                case "score":
                    Print(Ui.GauntletHud.ToggleScore());
                    break;
                case "path":
                    Print(Ui.PerkPanel.PathCommand(arg));
                    break;
                case "perks":
                    Print(Ui.PerkPanel.Command(null));
                    break;
                case "perk":
                    if (arg != null && arg.ToLowerInvariant() == "give")
                        Print(run.GivePerk(args.Length > 2 ? string.Join(" ", args.Skip(2).ToArray()) : null));
                    else
                        Print(Ui.PerkPanel.Command(args.Length > 1 ? string.Join(" ", args.Skip(1).ToArray()) : null));
                    break;
                case "ult":
                case "ultimate":
                    if (arg != null && arg.ToLowerInvariant() == "give")
                        Print(run.GiveUltimate(args.Length > 2 ? string.Join(" ", args.Skip(2).ToArray()) : null));
                    else
                        Print(UltimateEffects.Command(args.Length > 1 ? string.Join(" ", args.Skip(1).ToArray()) : null));
                    break;
                case "difficulty":
                    Print(SetDifficulty(ParseDifficulty(args)));
                    break;
                case "plan":
                    if (ZNetScene.instance == null) Print("Load a world first.");
                    else Print(GauntletRun.Preview(ParseWave(args), 1 + run.BotCount, run.BotCount, ParseDifficulty(args) ?? GauntletConfig.DefaultDifficulty.Value));
                    break;
                case "items":
                    ListItems(arg);
                    break;
                case "pieces":
                    ListPieces(arg);
                    break;
                default:
                    Print(Help);
                    break;
            }
        }

        /// <summary>The first number after the subcommand, or 1.</summary>
        private static int ParseWave(string[] args)
        {
            foreach (string arg in args.Skip(1))
            {
                if (int.TryParse(arg, out int wave) && wave > 0) return wave;
            }

            return 1;
        }

        /// <summary>"easy", "normal" or "hard" anywhere after the subcommand; none if none is given.</summary>
        private static Difficulty? ParseDifficulty(string[] args)
        {
            foreach (string arg in args.Skip(1))
            {
                switch (arg.ToLowerInvariant())
                {
                    case "easy": return Difficulty.Easy;
                    case "normal": return Difficulty.Normal;
                    case "hard": return Difficulty.Hard;
                }
            }

            return null;
        }

        /// <summary>What a difficulty does to the waves, in a sentence.</summary>
        internal static string DescribeDifficulty(Difficulty difficulty) => difficulty switch
        {
            Difficulty.Easy => $"Easy waves have {GauntletConfig.SizeFor(Difficulty.Easy):0%} of Normal's creatures, in smaller groups.",
            Difficulty.Hard => $"Hard waves have {GauntletConfig.SizeFor(Difficulty.Hard):0.##} times as many creatures, in bigger groups.",
            _ => "",
        };

        /// <summary><c>arena difficulty [easy|normal|hard]</c>: shows or sets the difficulty of runs started without one.</summary>
        private static string SetDifficulty(Difficulty? difficulty)
        {
            if (difficulty == null)
            {
                return $"Runs start on {GauntletConfig.DefaultDifficulty.Value} unless 'arena start' says otherwise (arena start easy). " +
                       $"Change it with: arena difficulty <easy|normal|hard>. {DescribeDifficulty(Difficulty.Easy)} {DescribeDifficulty(Difficulty.Hard)}";
            }

            if (RunHost.OnDedicated) return "On a dedicated server, change the difficulty at the rune stone between runs, or in the server's config.";
            if (!ZNet.instance || !ZNet.instance.IsServer()) return "Only the host can set the difficulty.";

            GauntletConfig.DefaultDifficulty.Value = difficulty.Value;
            GauntletRun run = GauntletRun.Instance;
            string now = run && run.IsActive && run.Difficulty != difficulty.Value ? $" This run stays on {run.Difficulty}." : "";
            return $"Runs now start on {difficulty.Value}.{now} {DescribeDifficulty(difficulty.Value)}".TrimEnd();
        }

        /// <summary>Lists items with their type, to find the names the armory uses.</summary>
        private static void ListItems(string filter)
        {
            if (ObjectDB.instance == null || ObjectDB.instance.m_items.Count == 0)
            {
                Print("Load a world first.");
                return;
            }

            var rows = new List<string>();
            foreach (GameObject prefab in ObjectDB.instance.m_items)
            {
                ItemDrop drop = prefab ? prefab.GetComponent<ItemDrop>() : null;
                if (!drop) continue;
                ItemDrop.ItemData.SharedData shared = drop.m_itemData.m_shared;
                string row = $"{prefab.name} | {Localize(shared.m_name)} | {shared.m_itemType}";
                if (!string.IsNullOrEmpty(filter) && row.IndexOf(filter, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                rows.Add(row);
            }

            rows.Sort(System.StringComparer.OrdinalIgnoreCase);
            Print($"{rows.Count} item(s): prefab | name | type");
            foreach (string row in rows) Print(row);

            List<string> missing = ArmoryStock.MissingItems();
            if (string.IsNullOrEmpty(filter) && missing.Count > 0) Print($"Armory items the game doesn't have: {string.Join(", ", missing)}");
        }

        /// <summary>
        /// Lists building pieces with their size (from their colliders) and material, to pick and
        /// line up the pieces the arena is built from.
        /// </summary>
        private static void ListPieces(string filter)
        {
            if (ZNetScene.instance == null)
            {
                Print("Load a world first.");
                return;
            }

            var rows = new List<string>();
            foreach (GameObject prefab in ZNetScene.instance.m_prefabs)
            {
                if (!prefab) continue;
                Piece piece = prefab.GetComponent<Piece>();
                if (!piece) continue;

                WearNTear wear = prefab.GetComponent<WearNTear>();
                string row = $"{prefab.name} | {Localize(piece.m_name)} | {piece.m_category} | " +
                             $"{(wear ? wear.m_materialType.ToString() : "-")} | {DescribeBounds(prefab)}";
                if (!string.IsNullOrEmpty(filter) && row.IndexOf(filter, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                rows.Add(row);
            }

            rows.Sort(System.StringComparer.OrdinalIgnoreCase);
            Print($"{rows.Count} piece(s): prefab | name | category | material | collider bounds (min..max, relative to the pivot)");
            foreach (string row in rows) Print(row);
        }

        /// <summary>Collider bounds of a prefab in its own space, without instantiating it.</summary>
        internal static string DescribeBounds(GameObject prefab)
        {
            Bounds? total = ColliderBounds(prefab);
            if (total == null) return "no colliders";
            Bounds t = total.Value;
            return $"{V(t.min)}..{V(t.max)} size {V(t.size)}";
        }

        /// <summary>The box round a prefab's solid colliders, in its own space, without instantiating it; null if it has none.</summary>
        internal static Bounds? ColliderBounds(GameObject prefab)
        {
            Bounds? total = null;
            Matrix4x4 toRoot = prefab.transform.worldToLocalMatrix;
            foreach (Collider collider in prefab.GetComponentsInChildren<Collider>(true))
            {
                if (collider.isTrigger) continue;
                Bounds local;
                switch (collider)
                {
                    case BoxCollider box:
                        local = new Bounds(box.center, box.size);
                        break;
                    case MeshCollider mesh when mesh.sharedMesh:
                        local = mesh.sharedMesh.bounds;
                        break;
                    case SphereCollider sphere:
                        local = new Bounds(sphere.center, Vector3.one * (2f * sphere.radius));
                        break;
                    case CapsuleCollider capsule:
                    {
                        Vector3 size = Vector3.one * (2f * capsule.radius);
                        size[Mathf.Clamp(capsule.direction, 0, 2)] = Mathf.Max(capsule.height, 2f * capsule.radius);
                        local = new Bounds(capsule.center, size);
                        break;
                    }
                    default:
                        continue;
                }

                Matrix4x4 m = toRoot * collider.transform.localToWorldMatrix;
                foreach (Vector3 corner in Corners(local))
                {
                    Vector3 p = m.MultiplyPoint3x4(corner);
                    if (total == null) total = new Bounds(p, Vector3.zero);
                    else
                    {
                        Bounds b = total.Value;
                        b.Encapsulate(p);
                        total = b;
                    }
                }
            }

            return total;
        }

        private static IEnumerable<Vector3> Corners(Bounds b)
        {
            for (int i = 0; i < 8; i++)
            {
                yield return new Vector3(
                    (i & 1) == 0 ? b.min.x : b.max.x,
                    (i & 2) == 0 ? b.min.y : b.max.y,
                    (i & 4) == 0 ? b.min.z : b.max.z);
            }
        }

        private static string V(Vector3 v) => $"({v.x:0.##},{v.y:0.##},{v.z:0.##})";

        private static string Localize(string token) =>
            Localization.instance != null ? Localization.instance.Localize(token) : token;

        internal static void Print(string message)
        {
            if (Console.instance) Console.instance.Print(message);
            Jotunn.Logger.LogInfo(message);
        }
    }
}
