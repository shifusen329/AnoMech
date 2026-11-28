using AnoMech.Scenarios.Umad.P3BlackHole;
using AnoMech.Scenarios.Umad.P3BowelsOfAgony;
using AnoMech.Scenarios.Umad.P3Full;

namespace AnoMech.Tests;

public class UmadP3FullMitigationTests
{
    // Each section's default Thunder III plans.
    private static readonly ThunderIIIAssignment[] Thunder =
    [
        ThunderIIIAssignment.ShareMtFirst, ThunderIIIAssignment.MtInvulnsBoth, ThunderIIIAssignment.ShareOtFirst,
        ThunderIIIAssignment.OtInvulnsBoth, ThunderIIIAssignment.ShareOtFirst,
    ];

    [TestCase(Element.Water)]
    [TestCase(Element.Fire)]
    public void TheChainedPlanHoldsForEveryComp(Element shortElement)
        => MitigationPlanAssert.IsSound(UmadP3FullScenario.MitigationPlan(shortElement, Thunder), $"Full P3, short {shortElement}");
}
