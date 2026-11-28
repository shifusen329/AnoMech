using AnoMech.Core.UserActions;
using RuleSim.Actions;
using static AnoMech.Core.UserActions.JobId;

namespace AnoMech.Core.Game.PartyMit;

public enum MitClass { Tank, Physical, Magical }

// A fight's HP model: each class's max HP and the share of a raw hit it takes (tanks and magical
// jobs have more defence). TankCooldowns stands in for a bot tank's own cooldowns on a buster;
// the healing nobody presses stands in as HealPerSecond of max HP back each second after a hit, and
// full HP once TopUpGap seconds pass without one. A heal restores its potency times the healer's
// HP per potency, without critical hits.
public sealed record MitProfile(
    float TankMaxHp, float PhysicalMaxHp, float MagicalMaxHp,
    float TankTaken, float PhysicalTaken, float MagicalTaken,
    float TankCooldowns, float TopUpGap, float HealPerSecond = 0f,
    float HealerHpPerPotency = 86f, float TankHpPerPotency = 67f, float DpsHpPerPotency = 66f)
{
    public float HpPerPotency(HealSource source) => source switch
    {
        HealSource.Healer => HealerHpPerPotency,
        HealSource.Tank => TankHpPerPotency,
        _ => DpsHpPerPotency,
    };

    public static MitClass ClassOf(JobId job) => job switch
    {
        Paladin or Warrior or DarkKnight or Gunbreaker => MitClass.Tank,
        WhiteMage or Astrologian or Scholar or Sage or BlackMage or Summoner or RedMage or Pictomancer => MitClass.Magical,
        _ => MitClass.Physical,
    };

    public float MaxHp(MitClass c) => c switch { MitClass.Tank => TankMaxHp, MitClass.Magical => MagicalMaxHp, _ => PhysicalMaxHp };

    public float Taken(MitClass c) => c switch { MitClass.Tank => TankTaken, MitClass.Magical => MagicalTaken, _ => PhysicalTaken };
}
