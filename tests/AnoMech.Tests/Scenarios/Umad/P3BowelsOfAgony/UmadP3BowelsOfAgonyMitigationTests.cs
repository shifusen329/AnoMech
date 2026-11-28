using AnoMech.Scenarios.Umad.P3BlackHole;
using AnoMech.Scenarios.Umad.P3BowelsOfAgony;

namespace AnoMech.Tests;

public class UmadP3BowelsOfAgonyMitigationTests
{
    [TestCase(Element.Water, ThunderIIIAssignment.ShareMtFirst)]
    [TestCase(Element.Fire, ThunderIIIAssignment.ShareMtFirst)]
    [TestCase(Element.Water, ThunderIIIAssignment.MtInvulnsBoth)]
    [TestCase(Element.Fire, ThunderIIIAssignment.OtInvulnsBoth)]
    public void ThePlanHoldsForEveryComp(Element shortElement, ThunderIIIAssignment thunder)
    {
        MitigationPlanAssert.IsSound(UmadP3BowelsOfAgonyMitigation.Plan(shortElement, thunder), $"Bowels of Agony, short {shortElement}, {thunder}", 78.35f);
    }

    [Test]
    public void EveryHitHasDamage()
    {
        Assert.That(UmadP3BowelsOfAgonyMitigation.Hits.All(h => h.Raw > 0f));
    }
}
