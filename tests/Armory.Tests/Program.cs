using System.Reflection;
using ValhallaGauntlet.Run;
using Vector3 = UnityEngine.Vector3;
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

// Inspect the actual rear wall placements without starting Unity. The join pin and the
// host's door lookup must both land on the opening for every supported arena size.
Type layout = Catalog("Arena.ArenaLayout");
Type piece = Catalog("Arena.Placement");
var backWall = layout.GetMethod("BackWall", BindingFlags.Static | BindingFlags.NonPublic)!;
var outsideDoor = layout.GetMethod("OutsideDoor")!;
int revision = (int)Field(layout, "Version");
Check((int)Field(layout, "MinimumPlayableVersion") == 5, "1.6.2 armories stay playable");
Check(revision >= 6, "New armories have a distinct layout revision");
foreach (int segments in Enumerable.Range(6, 7))
foreach (int rows in Enumerable.Range(5, 6))
{
    float apothem = 2f * (segments + segments % 2) / MathF.Tan(MathF.PI / 8f);
    var at = (Vector3)outsideDoor.Invoke(null, new object[] { segments })!;
    var wall = ((System.Collections.IEnumerable)backWall.Invoke(null, new object[] { rows, apothem, revision })!)
        .Cast<object>().Select(p => (
            Name: (string)piece.GetField("Prefab")!.GetValue(p)!,
            Pos: (Vector3)piece.GetField("Position")!.GetValue(p)!,
            Angle: (float)piece.GetField("Yaw")!.GetValue(p)!,
            Role: (string)piece.GetField("Role")!.GetValue(p)!)).ToArray();
    var leaves = wall.Where(p => p.Name == "iron_grate").OrderBy(p => p.Pos.x).ToArray();
    Check(leaves.Length == 2 && leaves[0].Role == "outside-left" && leaves[1].Role == "outside-right",
        "Only the two exterior leaves carry the outside roles");
    Check(leaves[0].Pos.x == -7 && leaves[1].Pos.x == -5 && leaves[0].Angle == 180 && leaves[1].Angle == 0,
        "Outside hinges clear a four metre opening beside the stairs");
    Check(leaves.All(p => Math.Abs(p.Pos.z - at.z) < 0.001f && Math.Abs(p.Pos.x - at.x) == 1 && p.Pos.y == 1),
        "Door lookup and map marker agree with both leaves");
    var stones = wall.Where(p => p.Name == "stone_wall_4x2").ToArray();
    Check(stones.Length == 6 * rows - 2 && stones.All(p => p.Pos.x != at.x || p.Pos.y >= 5),
        "Only the two low wall blocks in the doorway were removed");
    Check(wall.Count(p => p.Name == "stone_wall_2x1" && p.Pos.y == 3.5f && Math.Abs(p.Pos.x - at.x) == 1) == 2,
        "Solid lintel over the doors");
    Check(wall.Count(p => p.Name == "piece_groundtorch" && p.Pos.z > at.z && Math.Abs(p.Pos.x - at.x) == 3) == 2 &&
        wall.Any(p => p.Role == "armory-entrance" && p.Pos.z > at.z + 0.5f && p.Pos.y > 3), "Lit and signed outside");
    var legacy = ((System.Collections.IEnumerable)backWall.Invoke(null, new object[] { rows, apothem, 5 })!).Cast<object>().ToList();
    Check(legacy.Count == 6 * rows && legacy.All(p => (string)piece.GetField("Prefab")!.GetValue(p)! == "stone_wall_4x2"),
        "Legacy walls have no phantom entrance");
}

// Failed trials empty every stack of run gold, including a wardrobe stash, while keeping the rest.
var removeCoins = Catalog("Armory.RunCoins").GetMethod("RemoveCoins", BindingFlags.Static | BindingFlags.NonPublic)!;
foreach (var stacks in new[] { Array.Empty<int>(), new[] { 1 }, new[] { 999, 80, 9 } })
{
    var vault = new Inventory("Trial stash", null, 8, 4);
    var keepsake = new ItemDrop.ItemData { m_shared = new ItemDrop.ItemData.SharedData { m_name = "helmet" } };
    vault.GetAllItems().Add(keepsake);
    foreach (int count in stacks)
        vault.GetAllItems().Add(new ItemDrop.ItemData { m_shared = new ItemDrop.ItemData.SharedData { m_name = "coins" }, m_stack = count });
    removeCoins.Invoke(null, new object[] { vault, "coins" });
    Check(vault.NrOfItems() == 1 && vault.GetAllItems()[0] == keepsake, "Forfeit every coin and keep gear");
}

// Read the same sign copy as the game, using catalog prices without starting Unity.
Type signs = Catalog("Arena.StationSigns");
string Board(int number) => (string)signs.GetMethod("Title")!.Invoke(null, new object[] { number })!;
Check(Board(1).Contains("Repair & upgrade") && Board(1).Contains("metal gear"), "Forge board explains gear upgrades");
Check(Board(2).Contains("Buy & upgrade") && Board(2).Contains("companions"), "Black forge board explains companions");
var addOffers = signs.GetMethod("AddOffers", BindingFlags.Static | BindingFlags.NonPublic)!;
var prices = Catalog("Armory.ForgeCatalog").GetMethod("DefaultPrice")!.CreateDelegate(addOffers.GetParameters()[1].ParameterType);
var shop = new List<string>();
Check((bool)addOffers.Invoke(null, new object[] { shop, prices, "[Alternate use]" })!, "Default shop sells companions");
Check(shop[0].Contains("[Alternate use]") && shop[0].Contains("between waves"), "Shop sign shows mapped controls");
Check(shop.Any(s => s.Contains("Companion star") && s.Contains("10 coins") && s.Contains("Upgrade your companion")), "Star price and target");
Check(shop.Any(s => s.Contains("Tempered bolts") && s.Contains("20 coins") && s.Contains("ballistas")), "Bolts upgrade team ballistas");

// Round-trip the production HUD, including variable-sized offers before the new fields.
Type hudType = Catalog("Run.HudState");
object hud = Activator.CreateInstance(hudType)!;
var values = new Dictionary<string, object> {
    ["Active"] = true, ["Phase"] = Enum.Parse(Catalog("Run.RunPhase"), "Trial"), ["Wave"] = 16,
    ["Ultimate"] = 4, ["UltimateUsed"] = true, ["SecondUltimate"] = 12, ["SecondUsed"] = false,
    ["SecretWave"] = 15, ["Supplies"] = 0x354011, ["SecretStatus"] = "Five barrels", ["OptedIn"] = true,
    ["Path"] = 1, ["SkillLevel"] = 72, ["PerkPicks"] = 3
};
foreach (var pair in values) hudType.GetField(pair.Key)!.SetValue(hud, pair.Value);
hudType.GetField("UltimateOffer")!.SetValue(hud, new int[] { 2, 7, 9 });
var wire = (ZPackage)hudType.GetMethod("Write")!.Invoke(hud, null)!;
wire.SetPos(0);
object decoded = hudType.GetMethod("Read")!.Invoke(null, new object[] { wire })!;
foreach (var pair in values)
    Check(pair.Value.Equals(hudType.GetField(pair.Key)!.GetValue(decoded)), "HUD field " + pair.Key);
Check(((int[])hudType.GetField("UltimateOffer")!.GetValue(decoded)!).SequenceEqual(new[] { 2, 7, 9 }), "Ultimate choices over the wire");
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
        if (pathName == "WarriorKit") Check(names.Any(n => n.StartsWith("Bow")), "Warrior backup bow at tier " + tier);
        if (pathName == "ArcherKit") Check(names.Any(n => n.StartsWith("Knife")), "Archer knife at tier " + tier);
        Check(names.Count(n => n.StartsWith("Armor") || n.StartsWith("Helmet") || robeNames.Contains(n)) >= 3,
            pathName + " has chest, legs and head gear at tier " + tier);
    }
}
for (int tier = 0; tier < 5; tier++)
{
    Check(robeNames.All(n => mage[tier].Contains(n + "*" + (tier + 1))), "Early mage robe quality matches biome");
    Check(eitr[tier].Length > 0, "Mage eitr food exists before Mistlands");
}
Check(mage[7].Contains("StaffThunderBlood") && mage[6].Contains("StaffLightning"), "Both lightning staves");
Check(((string[][])Field(catalog, "Food"))[7].Contains("OatmealLingonberryJam") &&
    eitr[7].Contains("OatmealLingonberryJam"), "Deep North oatmeal on both menus");
Check(new[] {"ArmorLoxChest", "ArmorLoxLegs", "HelmetLox"}.All(((string[][])Field(catalog, "ArcherKit"))[4].Contains),
    "Plains archers can take the full lox set");
Check(Enum.GetNames(Catalog("Armory.StaffElement")).SequenceEqual(new[] {"Fire", "Frost"}), "Two starting elements");
Type slinger = Catalog("Armory.RockSlinger");
string slingName = (string)Field(slinger, "Prefab");
Check(mage[0].Count(name => name == slingName) == 1 && mage.Skip(1).All(kit => !kit.Contains(slingName)),
    "Only Meadows mages receive a Rock Slinger");
Check(!((List<string>)catalog.GetMethod("TierGear")!.Invoke(null, new object[] { 0 })!).Contains(slingName),
    "The Rock Slinger never rolls as starred spoils");
var rolled = new HashSet<string>();
for (int seed = 0; seed < 32; seed++)
{
    var kit = (List<string>)catalog.GetMethod("Kit")!.Invoke(null, new object[] {
        Enum.Parse(Catalog("Run.FighterPath"), "Mage"), 0, new Random(seed), null! })!;
    Check(kit.Count(n => n == slingName) == 1 && kit[0] is "VG_StaffCinders*1" or "VG_StaffRime*1",
        "Rock Slinger accompanies the normal mage roll");
    rolled.Add(kit[0]);
}
Check(rolled.Count == 2, "Both fire and frost remain available");
var rockItem = new ItemDrop.ItemData { m_shared = new ItemDrop.ItemData.SharedData() };
// Attack's constructor allocates a native animation curve. Only use its data fields outside Unity.
rockItem.m_shared.m_attack = (Attack)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Attack));
rockItem.m_shared.m_skillType = Skills.SkillType.ElementalMagic;
rockItem.m_shared.m_damages.m_fire = 75f;
rockItem.m_shared.m_damagesPerLevel.m_fire = 15f;
slinger.GetMethod("Tune", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, new object[] { rockItem.m_shared });
for (int star = 1; star <= 8; star++)
{
    var damage = rockItem.GetDamage(star, 0f);
    Check(damage.m_blunt == 40 + (star - 1) * 14 && damage.GetTotalDamage() == damage.m_blunt,
        "Pure blunt stone at star " + star);
}
Check(rockItem.m_shared.m_skillType == Skills.SkillType.ElementalMagic &&
    rockItem.m_shared.m_attack.m_attackEitr == 8f && rockItem.m_shared.m_attack.m_projectiles == 1 &&
    rockItem.m_shared.m_attack.m_projectileBursts == 1, "One stone per cast, mage skill and eitr");
Check(mage[5].Contains("ArmorMageChest") && !mage[5].Any(n => n.StartsWith("VG_")), "Mistlands uses real robes");
int Supply(string path, int amount) => (int)catalog.GetMethod("ArrowCount")!.Invoke(null,
    new object[] { Enum.Parse(Catalog("Run.FighterPath"), path), amount })!;
Check(Supply("Warrior", 40) == 20 && Supply("Archer", 40) == 40 && Supply("Mage", 40) == 0, "Arrows per path");
Check(Supply("Warrior", 0) == 0 && Supply("Warrior", 1) == 1 && Supply("Warrior", 41) == 21, "Disabled and odd arrow supplies");
string[] arrows = (string[])Field(catalog, "Arrows");
Check(arrows.Length == 8 && arrows.All(n => !string.IsNullOrWhiteSpace(n)), "Archer ammo covers every biome");
Type planner = Catalog("Waves.WavePlanner");
object settings = Activator.CreateInstance(Catalog("Waves.WaveSettings"))!;
int wave10 = (int)planner.GetMethod("TierFor")!.Invoke(null, new[] { (object)10, settings })!;
Check(wave10 == 3 && eitr[wave10].Length >= 2, "Wave 10 provides two different mage eitr foods");
Check(robeNames.All(n => mage[wave10].Contains(n + "*4")), "Wave 10 provides four-star apprentice robes");
Check((float)Field(robe, "BaseArmor") + 4 * (float)Field(robe, "ArmorPerQuality") == 10f, "Plains robes have 10 armor per piece");
Check(Math.Abs(3 * (float)Field(robe, "EitrRegen") - 0.15f) < 0.001f, "Full apprentice set has 15% eitr regen");
// Test the same boundary calculations used by the local physics owner without starting the game.
foreach (bool boss in new[] { false, true })
{
    float radius = boss ? 22f : 27.5f;
    var pos = new Vector3(0, 30, 0);
    var vel = new Vector3(2, 1, 0);
    Check(!FlightBoundary.Constrain(29, 12, boss, ref pos, ref vel), "Room to fly below the crown");
    pos.y = 37;
    Check(FlightBoundary.Constrain(29, 12, boss, ref pos, ref vel) && pos.y == 32 && vel.y < 0 && vel.x == 2,
        "Ceiling redirects upward motion and preserves sideways travel");
    pos = new Vector3(35, 7, 0);
    vel = new Vector3(4, -1, 3);
    Check(FlightBoundary.Constrain(29, 12, boss, ref pos, ref vel) && Math.Abs(pos.x - radius) < 0.001f &&
        pos.y == 7 && vel.x < 0 && vel.y == -1 && vel.z == 3, "Wall handles flyers and leaves room for bosses");
    pos = new Vector3(21, 30, 16);
    vel = pos;
    Check(FlightBoundary.Constrain(29, 12, boss, ref pos, ref vel) &&
        (pos.x * pos.x + pos.z * pos.z) / (radius * radius) + MathF.Pow((pos.y - 12) / 20, 2) <= 1.00001f,
        "Diagonal escape projects back onto the dome");
}
// Opposite sides, one past the old 12 m lookup margin and one finishing a landing.
foreach (float side in new[] { -1f, 1f })
{
    var p = new Vector3(side * (side < 0 ? 52 : 31), side < 0 ? 20 : 0.5f, 0);
    var v = new Vector3(side * 10, -1, 0);
    Check(FlightBoundary.Escaped(29, 12, p), "Host recognizes escape on either side");
    Check(FlightBoundary.Constrain(29, 12, true, ref p, ref v) && side * p.x > 0 &&
        Math.Abs(p.x) <= 22.001f && side * v.x < 0, "Each Moder returns on her own side");
    Check(!FlightBoundary.Escaped(29, 12, p), "Corrected twin needs no host rescue");
}
Check(FlightBoundary.Escaped(29, 12, new Vector3(0, 35, 0)), "Vertical escape needs rescue");
Check(!FlightBoundary.Escaped(29, 12, new Vector3(0, 32, 0)), "Crown remains reachable");
System.Console.WriteLine($"PASS: {checks} armory checks (real inventory packing, all path catalogs and wave 10).");
