using System.Collections.Generic;
using System.Linq;
using Jotunn.Entities;
using UnityEngine;
using ValhallaGauntlet.Arena;

namespace ValhallaGauntlet
{
    /// <summary><c>arena build | clear | info | pieces [filter]</c> in the F5 console.</summary>
    internal class ArenaCommand : ConsoleCommand
    {
        public override string Name => "arena";

        public override string Help => "Valhalla Gauntlet: build (arena around you, armory the way you face) | clear | info | pieces [filter]";

        public override List<string> CommandOptionList() => new List<string> { "build", "clear", "info", "pieces" };

        public override void Run(string[] args)
        {
            string sub = args.Length > 0 ? args[0].ToLowerInvariant() : "info";
            switch (sub)
            {
                case "build":
                    ArenaBuilder.Build();
                    break;
                case "clear":
                    ArenaBuilder.Clear();
                    break;
                case "info":
                    ArenaBuilder.Info();
                    break;
                case "pieces":
                    ListPieces(args.Length > 1 ? args[1] : null);
                    break;
                default:
                    Print(Help);
                    break;
            }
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
        private static string DescribeBounds(GameObject prefab)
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
