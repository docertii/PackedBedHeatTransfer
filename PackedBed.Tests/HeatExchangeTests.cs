using PackedBed.Core;
namespace PackedBed.Tests;
public class HeatExchangeTests
{
 [Test] public void EqualCapacity_HasKnownAnalyticSolution()
 {
  var p=new BedInput(Height:1,Area:1,Porosity:.5,Diameter:.03,Alpha:10,GasFlow:1,GasCp:1000,SolidFlow:1,SolidCp:1000,GasIn:1000,SolidIn:0,Points:3);
  var r=HeatExchange.Calculate(p);
  Assert.That(r.Heat,Is.EqualTo(500000).Within(1e-8));
  Assert.That(r.Effectiveness,Is.EqualTo(.5).Within(1e-12));
  Assert.That(r.Profile[1].Gas,Is.EqualTo(750).Within(1e-9));
  Assert.That(r.Profile[1].Solid,Is.EqualTo(250).Within(1e-9));
 }
 [TestCase(900,25)] [TestCase(25,900)] [TestCase(100,100)]
 public void BoundariesBalanceAndNoCrossing(double g,double s)
 {
  var p=new BedInput(GasIn:g,SolidIn:s);var r=HeatExchange.Calculate(p);
  Assert.That(r.Profile[0].Gas,Is.EqualTo(g));Assert.That(r.Profile[^1].Solid,Is.EqualTo(s));
  Assert.That(r.BalanceError,Is.EqualTo(0).Within(1e-7));
  foreach(var t in r.Profile){Assert.That(t.Gas,Is.InRange(Math.Min(g,s)-1e-8,Math.Max(g,s)+1e-8));Assert.That(t.Solid,Is.InRange(Math.Min(g,s)-1e-8,Math.Max(g,s)+1e-8));Assert.That(t.Difference*(g-s),Is.GreaterThanOrEqualTo(-1e-7));}
 }
 [TestCase(0)] [TestCase(1e-12)] public void ZeroAndTinyTransfer(double alpha)
 {var r=HeatExchange.Calculate(new(Alpha:alpha));Assert.That(r.Heat,Is.LessThan(1e-4));Assert.That(r.Profile.All(t=>double.IsFinite(t.Gas)),Is.True);}
 [TestCase(1000)] [TestCase(1000.0000001)] [TestCase(999.9999999)]
 public void NearEqualCapacityIsContinuous(double cp)
 {var r=HeatExchange.Calculate(new(GasFlow:1,GasCp:1000,SolidFlow:1,SolidCp:cp));var reference=HeatExchange.Calculate(new(GasFlow:1,GasCp:1000,SolidFlow:1,SolidCp:1000));Assert.That(r.Heat,Is.EqualTo(reference.Heat).Within(.0001));}
 [TestCase(.0001,100000)] [TestCase(100000,.0001)]
 public void ExtremeNtuDoesNotOverflow(double gas,double solid)
 {var r=HeatExchange.Calculate(new(Height:100,Area:10000,Diameter:.0001,Alpha:10000,GasFlow:gas,SolidFlow:solid));Assert.That(r.Profile.All(t=>double.IsFinite(t.Gas)&&double.IsFinite(t.Solid)),Is.True);Assert.That(r.Effectiveness,Is.InRange(0,1));}
 [Test] public void GridDoesNotChangeOutlet()
 {Assert.That(HeatExchange.Calculate(new(Points:2)).Heat,Is.EqualTo(HeatExchange.Calculate(new(Points:501)).Heat));}
 [Test] public void HigherTransferIncreasesHeat()
 {Assert.That(HeatExchange.Calculate(new(Alpha:24)).Heat,Is.GreaterThan(HeatExchange.Calculate(new()).Heat));}
 [Test] public void DifferentialBalancesAgreeWithCentralDifference()
 {var p=new BedInput(Points:501);var r=HeatExchange.Calculate(p);var t=r.Profile[250];double dz=r.Profile[251].Z-r.Profile[249].Z;double k=p.Alpha*r.SpecificArea*p.Area;Assert.That((r.Profile[251].Gas-r.Profile[249].Gas)/dz,Is.EqualTo(-k/r.Cg*t.Difference).Within(.002));Assert.That((r.Profile[251].Solid-r.Profile[249].Solid)/dz,Is.EqualTo(-k/r.Cs*t.Difference).Within(.002));}
 [TestCase(double.NaN)] [TestCase(double.PositiveInfinity)] [TestCase(-1)] [TestCase(0)]
 public void InvalidHeightRejected(double h)=>Assert.Throws<ArgumentOutOfRangeException>(()=>HeatExchange.Calculate(new(Height:h)));
 [Test] public void InvalidPorosityRejected()=>Assert.Throws<ArgumentOutOfRangeException>(()=>HeatExchange.Calculate(new(Porosity:1)));
 [Test] public void InvalidGridRejected()=>Assert.Throws<ArgumentOutOfRangeException>(()=>HeatExchange.Calculate(new(Points:502)));
}
