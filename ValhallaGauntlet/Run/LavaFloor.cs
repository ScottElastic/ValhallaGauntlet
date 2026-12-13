using UnityEngine;

namespace ValhallaGauntlet.Run
{
    /// <summary>Follows the curse's shared clock after Update, without running a second timer.</summary>
    internal sealed class LavaFloor : MonoBehaviour
    {
        private ArenaSite site;
        private GameObject root;
        private LavaSurface surface;
        private float retryAt;

        private void LateUpdate()
        {
            if (!Player.m_localPlayer || !ZNet.instance || ZNet.instance.IsDedicated() ||
                !CurseEffects.Has(Curse.FloorIsLava))
            {
                if (root) Clear();
                return;
            }

            var state = CurseEffects.LocalLava;
            if (state == CurseEffects.LavaState.None)
            {
                if (root && root.activeSelf) root.SetActive(false);
                return;
            }

            ArenaSite current = CurseEffects.LavaSite;
            if (!root || current != site || root.transform.position != CurseEffects.LavaCenter)
            {
                if (Time.time < retryAt) return;
                Clear();
                site = current;
                root = new GameObject("Gauntlet • Floor is Lava");
                root.transform.SetPositionAndRotation(CurseEffects.LavaCenter, site?.Facing ?? Quaternion.identity);
                // InCursedArea falls back to a 25 m circle until the arena's table loads.
                surface = LavaSurface.Build(root.transform, true, site?.Layout.Apothem ?? 25f, 0);
                if (!surface)
                {
                    Clear();
                    retryAt = Time.time + 5;
                    return;
                }
            }
            if (!root.activeSelf) root.SetActive(true);
            surface.Show(state == CurseEffects.LavaState.Lava);
        }

        private void Clear()
        {
            if (root) { root.SetActive(false); Destroy(root); }
            root = null;
            surface = null;
            site = null;
        }

        private void OnDisable() => Clear();
    }
}
