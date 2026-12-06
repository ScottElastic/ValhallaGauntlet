using System.Collections.Generic;
using System.Linq;
using Jotunn.Entities;
using UnityEngine;
using ValhallaGauntlet.Arena;
using ValhallaGauntlet.Armory;
using ValhallaGauntlet.Run;

namespace ValhallaGauntlet
{
    /// <summary><c>arena build | rebuild | clear | info | start | stop | skip | status | score | bots | chain | restore | plan | items | pieces</c> in the F5 console.</summary>
    internal class ArenaCommand : ConsoleCommand
    {
        public override string Name => "arena";

        public override string Help =>
            "Valhalla Gauntlet: build (arena around you, armory the way you face) | rebuild (in place, with the current layout) | clear | info | " +
            "start [wave] | stop | skip | status | score (the last run's score) | bots [count] (stand-in fighters for the next run) | chain (chain the next wave) | " +
            "restore (get back gear a run put aside, if it didn't come back) | plan [wave] | items [filter] | pieces [filter]";

        public override List<string> CommandOptionList() =>
            new List<string> { "build", "rebuild", "clear", "info", "start", "stop", "skip", "status", "score", "bots", "chain", "restore", "plan", "items", "pieces" };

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
                case "bots":
                    Print(run.SetBots(arg));
                    break;
                case "chain":
                    Print(run.ChainNextWave());
                    break;
                case "restore":
                    Print(RunSnapshot.RestoreCommand());
                    break;
                case "info":
                    ArenaBuilder.Info();
                    break;
                case "start":
                    Print(run.StartRun(ParseWave(arg)));
                    break;
                case "stop":
                    Print(run.StopRun());
                    break;
                case "skip":
                    Print(run.Skip());
                    break;
                case "status":
                    Print(run.Status());
                    break;
                case "score":
                    Print(Ui.GauntletHud.ToggleScore());
                    break;
                case "plan":
                    if (ZNetScene.instance == null) Print("Load a world first.");
                    else Print(GauntletRun.Preview(ParseWave(arg), 1 + run.BotCount));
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

        private static int ParseWave(string arg) => int.TryParse(arg, out int wave) && wave > 0 ? wave : 1;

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

            if (total == null) return "no colliders";
            Bounds t = total.Value;
            return $"{V(t.min)}..{V(t.max)} size {V(t.size)}";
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
