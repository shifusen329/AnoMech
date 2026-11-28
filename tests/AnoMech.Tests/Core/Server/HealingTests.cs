using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Game.PartyMit;
using AnoMech.Core.Native.Interfaces;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios.Umad;

namespace AnoMech.Tests;

// One hit of 100k raw: 100k off a physical DPS, 92k off a magical one, 61k off a tank. Nothing
// refills on its own here, so every change is a heal's.
public class HealingTests
{
    private static readonly MitProfile Profile = new(325200f, 226600f, 205200f, 0.61f, 1f, 0.92f, 0.69f, TopUpGap: 600f);
    private const float HealerHpPerPotency = 86f;
    private const float AfterItsNumberShows = 0.6f;
    private const uint CureII = 135, Regen = 137, Benediction = 140, EssentialDignity = 3614, Macrocosmos = 25874, Microcosmos = 25875;

    private FakeGame fake = null!;
    private Game game = null!;
    private SimWorld world = null!;

    private void Install(JobId job, bool withHp = true)
    {
        fake = FakeGame.Install();
        fake.BattleCharas.Player.ClassJob = (byte)job;
        fake.UserActions.Enabled = true;
        DalamudServices.Install(nameof(Plugin.Config), new Configuration());
        DebugBotControl.Enabled = false;
        game = new Game();
        DalamudServices.Install(nameof(Plugin.Game), game);
        world = game.World;
        world.SeatParty(new LocalPartyProvider().Roster((uint)job));
        world.SpawnEnemy(new EnemySpawnConfig(UmadConstants.BNpcBaseId.ChaosP3));
        world.Server.Begin();
        if (withHp) world.Hp.Begin(new MitPlanData(Profile, [new("hit", "Big Hit", 100000f, null)], [], []));
    }

    [TearDown]
    public void RemoveGame()
    {
        game.Dispose();
        DalamudServices.Install(nameof(Plugin.Game), null!);
    }

    private SimPlayer Player => world.Party.Player!;
    private SimCharacter Dps => world.Party.Get(PartyRole.MeleeDpsA)!;
    private SimCharacter Tank => world.Party.Get(PartyRole.MainTank)!;

    private void Hurt(SimCharacter member) => world.Hp.Hit(member, "hit", 0);

    private void Press(uint actionId, SimCharacter target) => world.Server.Request(Player, actionId, (ulong)target.GameObjectId, sequence: 7);

    private void Step(float seconds)
    {
        const float frame = 0.05f;
        for (var t = 0f; t < seconds - 1e-4f; t += frame)
        {
            world.Events.Tick(frame);
            world.Tick(frame);
        }
    }

    private ActionEffectEntry? HealShownOn(SimCharacter target)
        => fake.UserActions.OwnEffects.Last().Targets!.Single(t => t.Id == target.GameObjectId).Effects?.FirstOrDefault(e => e.Type == 0x04);

    [Test]
    public void AHealRestoresItsPotencyWhenItsNumberShows()
    {
        Install(JobId.WhiteMage);
        Hurt(Dps);
        Press(CureII, Dps);
        Assert.That(HealShownOn(Dps), Is.EqualTo(ActionEffectEntry.Heal(68800)));
        Assert.That(world.Hp.Hp(Dps), Is.EqualTo(126600f), "not before its number");
        Step(AfterItsNumberShows);
        Assert.That(world.Hp.Hp(Dps), Is.EqualTo(126600f + 800f * HealerHpPerPotency));
        Assert.That(fake.BattleCharas.EffectResults.Last().Health, Is.EqualTo(Dps.Proxy!.Health), "the EffectResult carries the healed bar");
    }

    [Test]
    public void AHealStopsAtFullHp()
    {
        Install(JobId.WhiteMage);
        Hurt(Tank);
        Press(Benediction, Tank);
        Step(AfterItsNumberShows);
        Assert.That(world.Hp.Hp(Tank), Is.EqualTo(325200f));
    }

    [Test]
    public void ARegenTicksOnTheServersThreeSeconds()
    {
        Install(JobId.WhiteMage);
        Hurt(Tank);
        Press(Regen, Tank);
        Step(2.9f);
        Assert.That(world.Hp.Hp(Tank), Is.EqualTo(325200f - 61000f));
        Step(0.2f);
        Assert.That(world.Hp.Hp(Tank), Is.EqualTo(325200f - 61000f + 250f * HealerHpPerPotency));
    }

    [Test]
    public void EssentialDignityReadsWhatItsTargetIsMissing()
    {
        Install(JobId.Astrologian);
        Hurt(Dps);
        Press(EssentialDignity, Dps);
        var missing = 100000f / 226600f / 0.7f;
        Assert.That(HealShownOn(Dps), Is.EqualTo(ActionEffectEntry.Heal((uint)MathF.Round((400f + 700f * missing) * HealerHpPerPotency))));
    }

    [Test]
    public void MicrocosmosReturnsHalfOfWhatWasTakenUnderMacrocosmos()
    {
        Install(JobId.Astrologian);
        Hurt(Tank);
        Step(0.5f);
        Press(Macrocosmos, Player);
        Step(1f);
        Hurt(Tank);
        Press(Microcosmos, Player);
        Step(AfterItsNumberShows);
        Assert.That(world.Hp.Hp(Tank), Is.EqualTo(325200f - 122000f + 200f * HealerHpPerPotency + 0.5f * 61000f).Within(1f));
    }

    [Test]
    public void APressMadeForASeatHealsWithNothingShown()
    {
        Install(JobId.Sage);
        var whiteMage = world.Party.Get(PartyRole.RegenHealer)!;
        Hurt(Dps);
        world.Server.Apply(whiteMage, CureII, (ulong)Dps.GameObjectId);
        Assert.That(world.Hp.Hp(Dps), Is.EqualTo(126600f + 800f * HealerHpPerPotency));
        Assert.That(fake.UserActions.OwnEffects, Is.Empty);
    }

    [Test]
    public void ARemoteSeatsPressRestoresHpAndNothingElse()
    {
        Install(JobId.Sage);
        var whiteMage = world.Party.Get(PartyRole.RegenHealer)!;
        Hurt(Dps);
        world.Server.HealFor(whiteMage, 133, (ulong)whiteMage.GameObjectId);
        Assert.That(world.Hp.Hp(Dps), Is.EqualTo(126600f + 250f * HealerHpPerPotency));
        Assert.That(Dps.HasStatus(150), Is.False, "Medica II's regen is its own client's to report");
    }

    [Test]
    public void WithoutADamageModelAHealShowsNoNumber()
    {
        Install(JobId.WhiteMage, withHp: false);
        Press(CureII, Dps);
        Assert.That(HealShownOn(Dps), Is.Null);
    }
}
