using PackedBed.Core;
using PackedBed.Web.Services;
using System.Globalization;
namespace PackedBed.Web.Models;
public record Field(string Key,string Label,string Unit,double Min,double Max);
public class InputForm
{
 public string? Name {get;set;}
 public Dictionary<string,string> Values {get;set;}=new();
 public static readonly Field[] Fields=[new("Height","Высота слоя","м",.01,100),new("Area","Площадь сечения","м²",.001,10000),new("Porosity","Порозность слоя","доля",.05,.95),new("Diameter","Диаметр частиц d₃₂","м",.0001,1),new("Alpha","Коэффициент теплоотдачи","Вт/(м²·К)",0,10000),new("GasFlow","Массовый расход газа","кг/с",.0001,100000),new("GasCp","Теплоёмкость газа","Дж/(кг·К)",1,100000),new("SolidFlow","Расход материала","кг/с",.0001,100000),new("SolidCp","Теплоёмкость материала","Дж/(кг·К)",1,100000),new("GasIn","Газ на входе снизу","°C",-273.15,5000),new("SolidIn","Материал на входе сверху","°C",-273.15,5000),new("Points","Число точек профиля","2–501",2,501)];
 public static InputForm From(BedInput p,string? name=null)
 {
  double[] v=[p.Height,p.Area,p.Porosity,p.Diameter,p.Alpha,p.GasFlow,p.GasCp,p.SolidFlow,p.SolidCp,p.GasIn,p.SolidIn,p.Points];
  return new(){Name=name,Values=Fields.Select((f,i)=>(f.Key,Value:v[i].ToString("G17",CultureInfo.InvariantCulture))).ToDictionary(t=>t.Key,t=>t.Value)};
 }
}
public class CalculatorPage
{
 public InputForm Form {get;set;}=InputForm.From(new());
 public BedInput? Input {get;set;}
 public BedResult? Result {get;set;}
 public IReadOnlyList<SavedVariant> Saved {get;set;}=[];
 public string? Message {get;set;}
}
