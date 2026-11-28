using AnoMech.Scenarios.Umad.P3BlackHole;
using AnoMech.Scenarios.Umad.P3Full;
using AnoMech.Scenarios.Umad.P3LimitCut;
using static AnoMech.Scenarios.Umad.P3BlackHole.ThunderIIIAssignment;

namespace AnoMech.Tests;

public class UmadP3LimitCutMitigationTests
{
    private const float BlackHoleTakesOverAt = UmadP3FullScenario.BlackHoleAt - UmadP3FullScenario.LimitCutAt;

    [TestCase(MtInvulnsBoth, ShareOtFirst)]
    [TestCase(OtInvulnsBoth, ShareMtFirst)]
    [TestCase(ShareOtFirst, MtInvulnsBoth)]
    public void ThePlanHoldsForEveryComp(ThunderIIIAssignment thunder, ThunderIIIAssignment lastThunder)
    {
        MitigationPlanAssert.IsSound(UmadP3LimitCutMitigation.Plan(thunder, lastThunder), $"Limit Cut, {thunder}/{lastThunder}", BlackHoleTakesOverAt);
    }

    [Test]
    public void EveryHitHasDamage()
    {
        Assert.That(UmadP3LimitCutMitigation.Hits.All(h => h.Raw > 0f));
    }
}
