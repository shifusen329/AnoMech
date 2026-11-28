using AnoMech.Scenarios.Umad.P3BlackHole;
using static AnoMech.Scenarios.Umad.P3BlackHole.ThunderIIIAssignment;

namespace AnoMech.Tests;

public class UmadP3BlackHoleMitigationTests
{
    [TestCase(OtInvulnsBoth, ShareOtFirst)]
    [TestCase(MtInvulnsBoth, ShareMtFirst)]
    [TestCase(ShareMtFirst, OtInvulnsBoth)]
    public void ThePlanHoldsForEveryComp(ThunderIIIAssignment set1, ThunderIIIAssignment set2)
    {
        MitigationPlanAssert.IsSound(UmadP3BlackHoleMitigation.Plan(set1, set2), $"Black Hole, {set1}/{set2}");
    }

    [Test]
    public void EveryHitHasDamage()
    {
        Assert.That(UmadP3BlackHoleMitigation.Hits.All(h => h.Raw > 0f));
    }
}
