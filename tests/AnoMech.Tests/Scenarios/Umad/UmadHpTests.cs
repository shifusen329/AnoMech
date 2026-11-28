using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios;

namespace AnoMech.Tests;

// The damage tables against the plan's mitigation: played as the strat says, nobody runs out of HP.
// The catalog's sunny-day runs can't tell, since a bot (the AI-driven player too) never dies of HP.
public class UmadHpTests
{
    private static IEnumerable<TestCaseData> StratsWithADamageModel()
        => from scenario in ScenarioCatalog.Create().Scenarios
           where scenario.SupportsMitigationPractice
           from strat in scenario.AiStrats.Select((ai, index) => (ai, index))
           select new TestCaseData(scenario.GetType(), strat.index)
               .SetName($"{scenario.FullName()} [{strat.ai.Name}]");

    private static readonly HashSet<Type> NotYetSound =
    [
        typeof(AnoMech.Scenarios.Umad.P3BlackHole.UmadP3BlackHoleScenario),
        typeof(AnoMech.Scenarios.Umad.P3Full.UmadP3FullScenario),
    ];

    // The player in every seat on a fixed seed, since which seat is theirs changes who presses what,
    // and one seed nobody has seen. `-- TestRunParameters.Parameter(name="HpSeed", value="123")`
    // replays one seed alone.
    private static IEnumerable<(int Seed, PartyRole? Seat)> Runs()
    {
        if (TestContext.Parameters.Get("HpSeed", 0) is var pinned and not 0) return [(pinned, null)];
        return Enum.GetValues<PartyRole>().Select(seat => (100 + (int)seat, (PartyRole?)seat)).Append((Random.Shared.Next(), null));
    }

    [TestCaseSource(nameof(StratsWithADamageModel))]
    public void NobodyRunsOutOfHp(Type scenarioType, int strat)
    {
        if (NotYetSound.Contains(scenarioType))
            Assert.Ignore("in the phase's last seconds a healer takes an auto and a tower or stack within a second, and a DPS a stack and a tower in two; "
                          + "the steady refill that stands in for healing can't cover that, so this waits for healer bots");
        var ranOut = new List<string>();
        foreach (var (seed, seat) in Runs())
        {
            var watching = false;
            var run = ScenarioRun.Execute(scenarioType, strat, seed, new ScenarioRunOptions
            {
                PlayerRole = seat,
                // Mitigation required, as the damage tables assume: bots press their limit breaks.
                UserActionsEnabled = true,
                Configure = c => c.EnableTankMitigation = true,
                Probe = probe =>
                {
                    if (watching) return;
                    watching = true;
                    probe.World.Hp.RanOut += (who, hit) =>
                        ranOut.Add($"seed {seed}{(seat is { } s ? $" as {s.ShortLabel()}" : "")}: {(who as ISimPartyMember)?.Role.ShortLabel()} ran out to {hit.Name} at t={probe.World.Events.Elapsed:F2}");
                },
            });
            Assert.That(run.Passed, run.ToString);
        }
        Assert.That(ranOut, Is.Empty, () => string.Join(Environment.NewLine, ranOut));
    }
}
