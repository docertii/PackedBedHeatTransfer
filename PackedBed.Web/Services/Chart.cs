using System.Globalization;
using PackedBed.Core;
namespace PackedBed.Web.Services;
public static class Chart
{
 public static string N(double x)=>x.ToString("0.###",CultureInfo.InvariantCulture);
 public static string Points(BedResult r,double height,Func<ProfilePoint,double> value,double lo,double hi)=>string.Join(" ",r.Profile.Select(t=>$"{N(65+650*t.Z/height)},{N(240-205*(value(t)-lo)/(hi-lo))}"));
}
