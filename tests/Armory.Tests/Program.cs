using System.Reflection;
using System.Runtime.Loader;
using ValhallaGauntlet.Armory;

int checks = 0;
void Check(bool ok, string scenario)
{
    if (!ok) throw new Exception(scenario);
    checks++;
}

// Real Valheim Inventory/ItemData, without starting Unity or invoking inventory save callbacks.
foreach (int height in new[] { 4, 8, 12 })
foreach (int count in new[] { 0, 1, 7, 8, 9, 12, 32 })
{
    var inventory = new Inventory("Arena wardrobe", null, 8, height);
    for (int i = 0; i < count; i++)
        inventory.GetAllItems().Add(new ItemDrop.ItemData
        {
            m_stack = i + 1,
            m_quality = i % 5 + 1,
            m_gridPos = new Vector2i(i % 8, height - 1 - i / 8),
            m_customData = new Dictionary<string, string> { ["test-id"] = i.ToString() }
        });
    var before = inventory.GetAllItems().ToDictionary(i => i, i => (i.m_stack, i.m_quality, i.m_customData["test-id"]));
    WardrobePacking.Compact(inventory);
    Check(inventory.NrOfItems() == count, "Packing must never discard gear");
    Check(inventory.GetAllItems().All(i => before[i] == (i.m_stack, i.m_quality, i.m_customData["test-id"])),
        "Packing preserves object identity, stack, quality and custom data");
    Check(inventory.GetAllItems().Select(i => (i.m_gridPos.x, i.m_gridPos.y)).Distinct().Count() == count,
        "Every item has a unique slot");
    Check(inventory.GetAllItems().All(i => i.m_gridPos.x >= 0 && i.m_gridPos.x < 8 &&
        i.m_gridPos.y >= 0 && i.m_gridPos.y < Math.Max(1, (count + 7) / 8)), "Bottom-row gear moves into the first occupied rows");
    Check(!WardrobePacking.Compact(inventory), "Packing an already compact wardrobe makes no changes");
}
Check(!WardrobePacking.Compact(null), "Missing inventory is harmless");

// Read the compiled production catalogs rather than duplicating them in the test.
if (args.Length != 1) throw new Exception("Pass the Release ValhallaGauntlet.dll path (build it first).");
string pluginPath = Path.GetFullPath(args[0]);
AssemblyLoadContext.Default.Resolving += (_, name) =>
{
    string file = Path.Combine(Path.GetDirectoryName(pluginPath)!, name.Name + ".dll");
    return File.Exists(file) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(file) : null;
};
Assembly plugin = AssemblyLoadContext.Default.LoadFromAssemblyPath(pluginPath);
Type Catalog(string name) => plugin.GetType("ValhallaGauntlet." + name, true)!;
object Field(Type type, string name) => type.GetField(name, BindingFlags.Public | BindingFlags.Static)!.GetValue(null)!;
Type catalog = Catalog("Armory.ArmoryCatalog");
Type robe = Catalog("Armory.MageRobeClones");
string[] robeNames = new[] { "Chest", "Legs", "Hood" }.Select(n => (string)Field(robe, n)).ToArray();
string[][] mage = (string[][])Field(catalog, "MageKit");
string[][] eitr = (string[][])Field(catalog, "EitrFood");
foreach (string pathName in new[] { "WarriorKit", "ArcherKit", "MageKit" })
{
    string[][] kits = (string[][])Field(catalog, pathName);
    Check(kits.Length == 8, pathName + " covers every biome");
    for (int tier = 0; tier < kits.Length; tier++)
    {
        string[] names = kits[tier].Select(s => s.Split('*')[0]).ToArray();
        Check(names.Count(n => n.StartsWith("Armor") || n.StartsWith("Helmet") || robeNames.Contains(n)) >= 3,
            pathName + " has chest, legs and head gear at tier " + tier);
    }
}
for (int tier = 0; tier < 5; tier++)
{
    Check(robeNames.All(n => mage[tier].Contains(n + "*" + (tier + 1))), "Early mage robe quality matches biome");
    Check(eitr[tier].Length > 0, "Mage eitr food exists before Mistlands");
}
Check(mage[5].Contains("ArmorMageChest") && !mage[5].Any(n => n.StartsWith("VG_")), "Mistlands uses real robes");
string[] arrows = (string[])Field(catalog, "Arrows");
Check(arrows.Length == 8 && arrows.All(n => !string.IsNullOrWhiteSpace(n)), "Archer ammo covers every biome");
Type planner = Catalog("Waves.WavePlanner");
object settings = Activator.CreateInstance(Catalog("Waves.WaveSettings"))!;
int wave10 = (int)planner.GetMethod("TierFor")!.Invoke(null, new[] { (object)10, settings })!;
Check(wave10 == 3 && eitr[wave10].Length >= 2, "Wave 10 provides two different mage eitr foods");
Check(robeNames.All(n => mage[wave10].Contains(n + "*4")), "Wave 10 provides four-star apprentice robes");
Check((float)Field(robe, "BaseArmor") + 4 * (float)Field(robe, "ArmorPerQuality") == 10f, "Plains robes have 10 armor per piece");
Check(Math.Abs(3 * (float)Field(robe, "EitrRegen") - 0.15f) < 0.001f, "Full apprentice set has 15% eitr regen");
System.Console.WriteLine($"PASS: {checks} armory checks (real inventory packing, all path catalogs and wave 10).");
