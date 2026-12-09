namespace PackedBed.Core;

public sealed record BedInput(double Height=3, double Area=1, double Porosity=.4,
    double Diameter=.04, double Alpha=12, double GasFlow=1, double GasCp=1100,
    double SolidFlow=2, double SolidCp=900, double GasIn=900, double SolidIn=25, int Points=21);
public sealed record ProfilePoint(double Z,double Gas,double Solid)
{ public double Difference => Gas-Solid; }
public sealed record BedResult(double SpecificArea,double UA,double Cg,double Cs,double Ntu,
    double Effectiveness,double Heat,double GasOut,double SolidOut,double BalanceError,
    IReadOnlyList<ProfilePoint> Profile);

/// <summary>Steady 1D adiabatic counterflow. z=0: gas inlet; z=H: solid inlet.</summary>
public static class HeatExchange
{
 public static void Validate(BedInput p)
 {
  Range(p.Height,.01,100,nameof(p.Height));Range(p.Area,.001,10000,nameof(p.Area));
  Range(p.Porosity,.05,.95,nameof(p.Porosity));Range(p.Diameter,.0001,1,nameof(p.Diameter));
  Range(p.Alpha,0,10000,nameof(p.Alpha));Range(p.GasFlow,.0001,100000,nameof(p.GasFlow));
  Range(p.SolidFlow,.0001,100000,nameof(p.SolidFlow));Range(p.GasCp,1,100000,nameof(p.GasCp));
  Range(p.SolidCp,1,100000,nameof(p.SolidCp));Range(p.GasIn,-273.15,5000,nameof(p.GasIn));
  Range(p.SolidIn,-273.15,5000,nameof(p.SolidIn));Range(p.Points,2,501,nameof(p.Points));
 }
 private static void Range(double value,double min,double max,string name)
 { if(!double.IsFinite(value)||value<min||value>max)throw new ArgumentOutOfRangeException(name,$"Допустимый диапазон: {min} … {max}."); }
 private static double Expm1(double x) => Math.Abs(x)<1e-5 ? x*(1+x*(.5+x*(1.0/6+x*(1.0/24+x/120)))) : Math.Exp(x)-1;
 public static BedResult Calculate(BedInput p)
 {
  Validate(p);
  double a=6*(1-p.Porosity)/p.Diameter, ua=p.Alpha*a*p.Area*p.Height;
  double cg=p.GasFlow*p.GasCp,cs=p.SolidFlow*p.SolidCp;
  double cmin=Math.Min(cg,cs),cr=cmin/Math.Max(cg,cs),ntu=ua/cmin;
  // Limit Cg=Cs is evaluated explicitly. Expm1 avoids cancellation for small NTU.
  double eff;
  if(cr==1)eff=ntu/(1+ntu);
  else { double e=-Expm1(-ntu*(1-cr));eff=e/((1-cr)+cr*e); }
  double heat=eff*cmin*(p.GasIn-p.SolidIn);
  double gout=p.GasIn-heat/cg,sout=p.SolidIn+heat/cs;
  double x=ua*(1/cs-1/cg);
  var profile=new List<ProfilePoint>(p.Points);
  for(int i=0;i<p.Points;i++)
  {
   double r=(double)i/(p.Points-1),f;
   // Integral of exp(beta*z), normalized by the integral over the full height.
   // Use negative exponentials for beta>0 so even extreme NTU cannot overflow.
   if(i==0)f=0;else if(i==p.Points-1)f=1;else if(x==0)f=r;
   else if(x>0)f=Math.Exp(x*(r-1))*Expm1(-x*r)/Expm1(-x);
   else f=Expm1(x*r)/Expm1(x);
   profile.Add(new(p.Height*r,p.GasIn-heat*f/cg,p.SolidIn+heat*(1-f)/cs));
  }
  double balance=cg*(p.GasIn-gout)-cs*(sout-p.SolidIn);
  return new(a,ua,cg,cs,ntu,eff,heat,gout,sout,balance,profile);
 }
}
