using ValhallaGauntlet.Run;

int assertions = 0;
void Check(bool ok, string label)
{
    if (!ok) throw new Exception(label);
    assertions++;
}

Check(!Enum.IsDefined(typeof(HitData.HitType), PerkHit.Secondary), "Reserved byte must not collide with the installed game's hit types");
Check(!Enum.IsDefined(typeof(HitData.HitType), PerkHit.ChainLightning), "Chain byte must not collide with game hit types");
Check(!PerkHit.CanProc(null) && !PerkHit.CanProcOnKill(null), "Null hit cannot proc");
foreach (HitData.HitType type in new[] { HitData.HitType.PlayerHit, HitData.HitType.Burning, HitData.HitType.Poisoned, HitData.HitType.Freezing })
{
    var hit = new HitData { m_hitType = type, m_attacker = new ZDOID(123L, 4U) };
    hit.m_damage.m_lightning = 42f;
    Check(PerkHit.CanProc(hit) == (type == HitData.HitType.PlayerHit), "Only direct hits may proc");
    PerkHit.Mark(hit, allowKillProcs: false);
    Check(!PerkHit.CanProc(hit) && !PerkHit.CanProc(hit.Clone()), "Secondary tag survives clone");
    var package = new ZPackage();
    hit.Serialize(ref package);
    package.SetPos(0);
    var remote = new HitData();
    remote.Deserialize(ref package);
    Check(!PerkHit.CanProc(remote) && !PerkHit.CanProcOnKill(remote), "Lightning cannot trigger hit or kill perks on a remote owner");
    Check(remote.m_attacker == hit.m_attacker && remote.GetTotalDamage() == 42f, "Remote hit keeps damage and player credit");
}
var blast = new HitData();
PerkHit.Mark(blast);
Check(!PerkHit.CanProc(blast) && PerkHit.CanProcOnKill(blast), "Other secondary hits retain intentional kill perks without re-proccing Loki");
var blastPackage = new ZPackage();
blast.Serialize(ref blastPackage); blastPackage.SetPos(0);
var remoteBlast = new HitData(); remoteBlast.Deserialize(ref blastPackage);
Check(!PerkHit.CanProc(remoteBlast) && PerkHit.CanProcOnKill(remoteBlast), "Blast policy also survives network serialization");
System.Console.WriteLine($"PASS: {assertions} hit serialization assertions against installed game assemblies (no game launched)");
