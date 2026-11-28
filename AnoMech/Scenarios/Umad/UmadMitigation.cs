using AnoMech.Core.EnemyActions;
using AnoMech.Core.Game.PartyMit;

namespace AnoMech.Scenarios.Umad;

// Dancing Mad's mitigation practice model: each class's max HP at the fight's item level and the
// share of a raw hit it takes. TankCooldowns (a bot tank's own cooldowns on a buster) stands in for
// what isn't simulated: UNVERIFIED. HealPerSecond and TopUpGap match how fast a raid's healers got
// HP back between hits.
public static class UmadMitigation
{
    public static readonly MitProfile Profile = new(
        TankMaxHp: 325200f, PhysicalMaxHp: 226600f, MagicalMaxHp: 205200f,
        TankTaken: 0.61f, PhysicalTaken: 1f, MagicalTaken: 0.92f,
        TankCooldowns: 0.69f, TopUpGap: 3f, HealPerSecond: 0.15f);

    // Kefka's hits; the party's Reprisal, Feint and Addle go on him.
    public static readonly MitSource Kefka = new("Kefka");

    // P3's bosses. The sheet puts most debuffs on Chaos and names Exdeath where it means him.
    public static readonly MitSource Chaos = new("Chaos");
    public static readonly MitSource Exdeath = new("Exdeath");

    // Kefka's, Chaos's and Exdeath's autos all take about 91.5k off an unmitigated tank.
    public static MitHitDef AutoAttack(MitSource boss, uint actionId)
        => new($"auto_attack_{boss.Name.ToLowerInvariant()}", "Auto-attack", 150000f, boss, DamageKind.Physical, ActionIds: [actionId]);
}
