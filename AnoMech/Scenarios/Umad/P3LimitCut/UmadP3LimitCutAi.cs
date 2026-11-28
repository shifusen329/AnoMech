using System;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad.P3BlackHole;
using static AnoMech.Scenarios.Umad.P3LimitCut.UmadP3LimitCutState;

namespace AnoMech.Scenarios.Umad.P3LimitCut;

public sealed class UmadP3LimitCutAi : IScenarioAi<UmadP3LimitCutState>
{
    public string Name => "Standard";

    private UmadP3LimitCutState state = null!;
    private SimWorld world = null!;

    public void Run(UmadP3LimitCutState stateParam, SimWorld worldParam)
    {
        state = stateParam;
        world = worldParam;
        var ai = new AiManager(world);

        ai.Move(0.5f, StackAtBosses, cue: UmadP3LimitCutPlaybook.Stack(state));
        ai.Move(4.5f, BaitOut, arrivalTime: 7.5f, cue: UmadP3LimitCutPlaybook.UmbraBait(state));
        ai.Move(8.3f, TanksIntoStack, arrivalTime: 12.0f, cue: UmadP3LimitCutPlaybook.TanksIntoStack);
        ai.Move(8.4f, BaitBack, arrivalTime: 12.6f, cue: UmadP3LimitCutPlaybook.BaitBack(state));
        world.Events.Add(14.94f, ATankLimitBreaksIfBothTanksAreBots);
        world.Events.Add(15.3f, FaceForVacuumWave);
        ai.Move(17.5f, StackForCyclones, arrivalTime: 19.6f, cue: UmadP3LimitCutPlaybook.Cyclones);
        ai.Move(20.6f, ChargeSpots, arrivalTime: 30.2f, cue: UmadP3LimitCutPlaybook.Charges(state));
        ai.Move(32.7f, ClearForThunder, arrivalTime: 37.5f, cue: UmadP3LimitCutPlaybook.ClearForThunder(state));
        world.Events.Add(33.6f, () => FirstTankOntoExdeath(state.ThunderPlan));
        ai.Move(38.9f, () => SwapThunderTanks(state.ThunderPlan), arrivalTime: 41.2f, cue: UmadP3LimitCutPlaybook.ThunderSwap(state.ThunderPlan));
        ScheduleThunderClearance(state.ThunderPlan, 36.5f, 38.9f, 42.2f);
        ai.Move(43.6f, SplitForDecisiveBattle, arrivalTime: 46.3f, cue: UmadP3LimitCutPlaybook.DecisiveBattleSplit);
        ai.Move(47.0f, SplitForDecisiveBattle, cue: UmadP3LimitCutPlaybook.Uptime);
        ai.Move(50.8f, ClearForLastThunder, arrivalTime: 54.8f, cue: UmadP3LimitCutPlaybook.ClearForLastThunder(state));
        world.Events.Add(50.8f, () => FirstTankOntoExdeath(state.LastThunderPlan));
        ai.Move(56.2f, () => SwapThunderTanks(state.LastThunderPlan), arrivalTime: 58.4f, cue: UmadP3LimitCutPlaybook.ThunderSwap(state.LastThunderPlan));
        ScheduleThunderClearance(state.LastThunderPlan, 51.2f, 56.2f, 59.2f);
    }

    private static (PartyRole First, PartyRole? Second) ThunderRoles(ThunderIIIAssignment plan) => ThunderIIIPlanning.Roles(plan);
    private PartyRole ThunderBystanderTank => ThunderRoles(state.ThunderPlan).First == PartyRole.MainTank ? PartyRole.OffTank : PartyRole.MainTank;

    private IAiMove ClearForThunder()
    {
        var coords = new Vector2?[8];
        coords[(int)ThunderBystanderTank] = Flat(OnCircle(Hold, 10.6f));
        for (var slot = 2; slot < 8; slot++)
            coords[slot] = Flat(OnCircle(Hold + MathF.PI, 4f) + OnCircle(Hold + MathF.PI / 2f, (slot % 3 - 1) * 1.5f) + OnCircle(Hold + MathF.PI, slot / 3 * 1.5f));
        return AiMove.Create(coords).NaturalOrder();
    }

    private IAiMove ClearForLastThunder()
    {
        var exdeathHeading = state.Objects.Exdeath is { } exdeath && Flat(exdeath.Position).LengthSquared() > 1f
            ? MathF.Atan2(exdeath.Position.X, exdeath.Position.Z)
            : Hold;
        var (first, second) = ThunderRoles(state.LastThunderPlan);
        var waiting = second ?? (first == PartyRole.MainTank ? PartyRole.OffTank : PartyRole.MainTank);
        var coords = new Vector2?[8];
        coords[(int)waiting] = Flat(OnCircle(exdeathHeading + MathF.PI / 2f, 10.6f));
        for (var slot = 2; slot < 8; slot++)
            coords[slot] = Flat(OnCircle(exdeathHeading + MathF.PI, 4f) + OnCircle(exdeathHeading + MathF.PI / 2f, (slot % 3 - 1) * 1.5f)
                + OnCircle(exdeathHeading + MathF.PI, slot / 3 * 1.5f));
        return AiMove.Create(coords).NaturalOrder();
    }

    private void FirstTankOntoExdeath(ThunderIIIAssignment plan)
    {
        if (state.Objects.Exdeath is not { } exdeath) return;
        var firstRole = ThunderRoles(plan).First;
        if (world.Party.Get(firstRole) is { } first && first.IsAlive())
        {
            world.Strat.Note(firstRole, Flat(exdeath.Position), UmadP3LimitCutPlaybook.ThunderTank(plan), deadline: null);
            first.Follow(exdeath);
        }
    }

    private IAiMove SwapThunderTanks(ThunderIIIAssignment plan)
    {
        var (first, second) = ThunderRoles(plan);
        if (second is not { } secondRole) return AiMove.Create().NaturalOrder();
        var a = world.Party.Get(first);
        var b = world.Party.Get(secondRole);
        if (a is null || b is null) return AiMove.Create().NaturalOrder();
        var coords = new Vector2?[8];
        coords[(int)secondRole] = Flat(a.Position);
        coords[(int)first] = Flat(b.Position);
        return AiMove.Create(coords).NaturalOrder();
    }

    private const float ThunderClearDistance = 10f;
    private const float ThunderClearanceInterval = 0.4f;

    private void ScheduleThunderClearance(ThunderIIIAssignment plan, float fromTime, float swapTime, float toTime)
    {
        var (first, second) = ThunderRoles(plan);
        for (var t = fromTime; t < swapTime; t += ThunderClearanceInterval)
            world.Events.Add(t, () => EnforceThunderClearanceOnce(first, second));
        var postSwapExcluded = second ?? first;
        for (var t = swapTime; t <= toTime; t += ThunderClearanceInterval)
            world.Events.Add(t, () => EnforceThunderClearanceOnce(postSwapExcluded, null));
    }

    private void EnforceThunderClearanceOnce(PartyRole first, PartyRole? second)
    {
        if (second is { } secondRole
            && world.Party.Get(first) is { } firstMember && firstMember.IsAlive()
            && world.Party.Get(secondRole) is { } secondMember && secondMember.IsAlive())
        {
            var firstPos = Flat(firstMember.Position);
            var secondPos = Flat(secondMember.Position);
            if ((secondPos - firstPos).LengthSquared() < ThunderClearDistance * ThunderClearDistance)
            {
                var away = firstPos.LengthSquared() > 1e-4f ? Vector2.Normalize(-firstPos) : new Vector2(0f, -1f);
                var seat = firstPos + RotateVec(away, MathF.PI / 2f) * ThunderClearDistance;
                var seatClearRadius = 19f;
                if (seat.LengthSquared() > seatClearRadius * seatClearRadius)
                    seat = seat.LengthSquared() > 1e-4f ? Vector2.Normalize(seat) * seatClearRadius : seat;
                world.Strat.Note(secondRole, seat, UmadP3LimitCutPlaybook.ThunderClearance(first, secondRole), deadline: null);
                secondMember.MoveTo(new Vector3(seat.X, 0f, seat.Y));
            }
        }

        if (state.Objects.Exdeath is not { } exdeath || !exdeath.IsAlive()) return;
        var bossPos = Flat(exdeath.Position);
        for (var i = 0; i < 8; i++)
        {
            var role = (PartyRole)i;
            if (role == first || (second is { } sec && role == sec)) continue;
            if (world.Party.Get(i) is not { } member || !member.IsAlive()) continue;
            var offset = Flat(member.Position) - bossPos;
            if (offset.LengthSquared() >= ThunderClearDistance * ThunderClearDistance) continue;
            var dir = offset.LengthSquared() > 1e-4f ? Vector2.Normalize(offset) : new Vector2(1f, 0f);
            var target = bossPos + dir * ThunderClearDistance;
            var clearRadius = 19f;
            if (target.LengthSquared() > clearRadius * clearRadius)
                target = target.LengthSquared() > 1e-4f ? Vector2.Normalize(target) * clearRadius : target;
            world.Strat.Note(role, target, UmadP3LimitCutPlaybook.ThunderClearance(first, second), deadline: null);
            member.MoveTo(new Vector3(target.X, 0f, target.Y));
        }
    }

    private static Vector2 RotateVec(Vector2 v, float radians)
    {
        var cos = MathF.Cos(radians);
        var sin = MathF.Sin(radians);
        return new Vector2(v.X * cos - v.Y * sin, v.X * sin + v.Y * cos);
    }

    private void ATankLimitBreaksIfBothTanksAreBots()
    {
        if (world.Party.Get(PartyRole.MainTank) is not { } mainTank || world.Party.Get(PartyRole.OffTank) is not { } offTank) return;
        if (!world.Party.IsBotDriven(mainTank) || !world.Party.IsBotDriven(offTank)) return;
        if (!world.Party.UseLimitBreak(PartyRole.MainTank)) world.Party.UseLimitBreak(PartyRole.OffTank);
    }

    private const float MainTankStackRadius = 7.4f;
    private const float OffTankStackRadius = 6.5f;
    private const float BaitRadius = 18.6f;
    private const float ArenaRadius = 20f;

    private float Hold => SpotHeading(state.BossSpot);

    private Vector2 Flat(Vector3 v) => new(v.X, v.Z);

    private Vector2 StackSpot(int slot)
    {
        var spread = OnCircle(Hold + MathF.PI / 2f, (slot % 4 - 1.5f) * 1.2f) + OnCircle(Hold, slot / 4 * 1.4f);
        return Flat(OnCircle(Hold, 5.5f) + spread);
    }

    private IAiMove StackAtBosses()
    {
        var coords = new Vector2?[8];
        coords[(int)PartyRole.MainTank] = Flat(OnCircle(Hold, MainTankStackRadius));
        coords[(int)PartyRole.OffTank] = Flat(OnCircle(Hold, OffTankStackRadius));
        for (var slot = 2; slot < 8; slot++) coords[slot] = StackSpot(slot);
        return AiMove.Create(coords).NaturalOrder();
    }

    private static readonly PartyRole[] EpicHeroes = [PartyRole.MainTank, PartyRole.RegenHealer, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB];

    private IAiMove SplitForDecisiveBattle()
    {
        if (state.Objects.Chaos is not { } chaos || state.Objects.Exdeath is not { } exdeath) return StackAtBosses();
        var apart = Flat(chaos.Position - exdeath.Position);
        var away = apart.LengthSquared() > 0.01f ? Vector2.Normalize(apart) : Flat(OnCircle(Hold + MathF.PI / 2f, 1f));
        var across = new Vector2(-away.Y, away.X);
        var coords = new Vector2?[8];
        var atChaos = 0;
        var atExdeath = 0;
        for (var slot = 0; slot < 8; slot++)
        {
            var epic = Array.IndexOf(EpicHeroes, (PartyRole)slot) >= 0;
            var n = epic ? atChaos++ : atExdeath++;
            var beside = epic ? Flat(chaos.Position) + away * 3f : Flat(exdeath.Position) - away * 3f;
            coords[slot] = InsideArena(beside + across * (n - 1.5f));
        }
        return AiMove.Create(coords).NaturalOrder();
    }

    private static Vector2 InsideArena(Vector2 spot)
    {
        var limit = ArenaRadius - 1f;
        return spot.LengthSquared() > limit * limit ? Vector2.Normalize(spot) * limit : spot;
    }

    private IAiMove TanksIntoStack()
    {
        var coords = new Vector2?[8];
        coords[(int)PartyRole.MainTank] = StackSpot((int)PartyRole.MainTank);
        coords[(int)PartyRole.OffTank] = StackSpot((int)PartyRole.OffTank);
        return AiMove.Create(coords).NaturalOrder();
    }

    private IAiMove StackForCyclones()
    {
        var away = state.Objects.Exdeath is { } exdeath && exdeath.Position.LengthSquared() > 1f
            ? MathF.Atan2(-exdeath.Position.X, -exdeath.Position.Z)
            : Hold + MathF.PI;
        var centre = OnCircle(away, 4.3f);
        var coords = new Vector2?[8];
        for (var slot = 0; slot < 8; slot++)
            coords[slot] = Flat(centre + OnCircle(away + MathF.PI / 2f, slot % 3 - 1f) + OnCircle(away, slot / 3));
        return AiMove.Create(coords).NaturalOrder();
    }

    private IAiMove BaitOut() => AiMove.Single(state.BaitRole, Flat(OnCircle(Hold + MathF.PI, BaitRadius)));

    private IAiMove BaitBack() => AiMove.Single(state.BaitRole, StackSpot((int)state.BaitRole));

    private IAiMove ChargeSpots()
    {
        var coords = new Vector2?[8];
        for (var k = 0; k < 8; k++)
            coords[(int)state.Numbers[k]] = Flat(OnCircle(state.SafeHeading(k), 19f));
        return AiMove.Create(coords).NaturalOrder();
    }

    private void FaceForVacuumWave()
    {
        if (state.Objects.Exdeath is not { } exdeath) return;
        var cue = UmadP3LimitCutPlaybook.VacuumWave(state);
        for (var slot = 0; slot < 8; slot++)
        {
            var member = world.Party.Get(slot);
            if (member is null || !member.IsAlive() || member is not ISimPartyMember pm) continue;
            world.Strat.Note(pm.Role, StackSpot(slot), cue, deadline: null);
            if (member is SimPlayer && !DebugBotControl.Enabled) continue;
            var away = member.Position - exdeath.Position;
            member.Face(state.Winds[pm.Role] == Wind.Headwind ? member.Position + away : exdeath.Position);
        }
    }
}
