using AnoMech.Core.Game;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Game.PartyMit;
using AnoMech.Core.SimObjects;
using AnoMech.Core.UserActions;
using AnoMech.Scenarios.Umad;

namespace AnoMech.Tests;

public class UmadMitigationTests
{
    private const uint AutoAttackId = UmadConstants.ActionId.AutoAttack1;
    private const float AfterItLands = 0.8f;

    private FakeGame fake = null!;
    private Game game = null!;
    private SimWorld world = null!;
    private SimEnemy chaos = null!;

    [SetUp]
    public void InstallGame()
    {
        fake = FakeGame.Install();
        fake.BattleCharas.Player.ClassJob = (byte)JobId.Sage;
        DalamudServices.Install(nameof(Plugin.Config), new Configuration());
        DebugBotControl.Enabled = false;
        game = new Game();
        DalamudServices.Install(nameof(Plugin.Game), game);
        world = game.World;
        world.SeatParty(new LocalPartyProvider().Roster((uint)JobId.Sage));
        chaos = world.SpawnEnemy(new EnemySpawnConfig(UmadConstants.BNpcBaseId.ChaosP3))!;
        world.Hp.Begin(new MitPlanData(UmadMitigation.Profile, [UmadMitigation.AutoAttack(UmadMitigation.Chaos, AutoAttackId)], [], []),
            new Dictionary<MitSource, Func<SimCharacter?>> { [UmadMitigation.Chaos] = () => chaos });
    }

    [TearDown]
    public void RemoveGame()
    {
        game.Dispose();
        DalamudServices.Install(nameof(Plugin.Game), null!);
    }

    private SimCharacter Tank => world.Party.Get(PartyRole.MainTank)!;

    private void Step(float seconds)
    {
        const float frame = 0.05f;
        for (var t = 0f; t < seconds - 1e-4f; t += frame)
        {
            world.Events.Tick(frame);
            world.Tick(frame);
        }
    }

    private uint DamageShownOnTheTank()
    {
        var effect = fake.BattleCharas.EffectsReceived.Last(e => e.ActionId == AutoAttackId);
        var target = effect.Targets!.Single(t => t.Id == Tank.GameObjectId);
        return FakeBattleCharas.Amount(target.Effects!.Single(e => e.Type == 0x03));
    }

    [Test]
    public void ABossAutoAttackTakesHpOffItsTank()
    {
        chaos.Cast(UmadActions.AutoAttack, Tank);
        Step(AfterItLands);
        Assert.That(DamageShownOnTheTank(), Is.EqualTo(91500u));
        Assert.That(world.Hp.Hp(Tank), Is.LessThan(UmadMitigation.Profile.TankMaxHp - 85000f));
    }

    [Test]
    public void ReprisalOnTheBossReducesItsAutoAttack()
    {
        chaos.AddStatus(1193, 10f);
        chaos.Cast(UmadActions.AutoAttack, Tank);
        Step(AfterItLands);
        Assert.That(DamageShownOnTheTank(), Is.EqualTo(82350u));
    }
}
