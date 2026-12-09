using System.Linq;

namespace ValhallaGauntlet.Armory
{
    /// <summary>Keep supplied gear together instead of sending armor, ammo and food to the bottom of a tall wardrobe.</summary>
    internal static class WardrobePacking
    {
        // Does not add/remove items, change stacks or save. The owning container saves after packing.
        public static bool Compact(Inventory inventory)
        {
            if (inventory == null || inventory.GetWidth() <= 0) return false;
            var items = inventory.GetAllItems().OrderBy(i => i.m_gridPos.y).ThenBy(i => i.m_gridPos.x).ToList();
            bool changed = false;
            for (int i = 0; i < items.Count; i++)
            {
                int x = i % inventory.GetWidth();
                int y = i / inventory.GetWidth();
                if (items[i].m_gridPos.x == x && items[i].m_gridPos.y == y) continue;
                items[i].m_gridPos = new Vector2i(x, y);
                changed = true;
            }

            return changed;
        }
    }
}
