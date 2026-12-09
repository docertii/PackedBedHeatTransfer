using Microsoft.AspNetCore.Mvc;
using PackedBed.Core;
using PackedBed.Web.Models;
using PackedBed.Web.Services;
using System.Globalization;
using System.Text;
namespace PackedBed.Web.Controllers;
public class CalculatorController(VariantStore store,ILogger<CalculatorController> log):Controller
{
 [HttpGet] public IActionResult Index(Guid? id)
 {
  if(id is null)return View(Page(InputForm.From(new()),new()));
  var v=store.Get(id.Value);if(v is null)return NotFound("Вариант не найден.");
  var page=Page(InputForm.From(v.Input,v.Name),v.Input);page.Message="Открыт сохранённый вариант. Изменения можно сохранить новой записью.";return View(page);
 }
 [HttpPost,ValidateAntiForgeryToken] public IActionResult Calculate(InputForm form)=>View("Index",Page(form,Parse(form)));
 [HttpPost,ValidateAntiForgeryToken] public IActionResult Save(InputForm form)
 {
  var input=Parse(form);
  if(string.IsNullOrWhiteSpace(form.Name)||form.Name.Trim().Length>80)ModelState.AddModelError("Name","Для сохранения укажите название от 1 до 80 символов.");
  if(!ModelState.IsValid||input is null)return View("Index",Page(form,input));
  try {var saved=store.Save(form.Name!,input);return RedirectToAction(nameof(Index),new{id=saved.Id});}
  catch(Exception e) when(e is IOException or UnauthorizedAccessException){log.LogError(e,"Save failed");ModelState.AddModelError("","Не удалось записать вариант. Проверьте доступ к папке App_Data.");return View("Index",Page(form,input));}
 }
 [HttpPost,ValidateAntiForgeryToken] public IActionResult Csv(InputForm form)
 {
  var input=Parse(form);if(input is null)return View("Index",Page(form,null));
  var r=HeatExchange.Calculate(input);var csv=new StringBuilder("z_m;gas_C;solid_C;difference_K\r\n");
  foreach(var t in r.Profile)csv.AppendLine(string.Join(';',new[]{t.Z,t.Gas,t.Solid,t.Difference}.Select(x=>x.ToString("G17",CultureInfo.InvariantCulture))));
  return File(Encoding.UTF8.GetBytes(csv.ToString()),"text/csv; charset=utf-8","packed-bed-profile.csv");
 }
 [HttpGet] public IActionResult Error()=>Problem("Ошибка приложения. Сохранённые файлы не удалены; подробности записаны в журнал сервера.",statusCode:500);
 private CalculatorPage Page(InputForm form,BedInput? input)
 {
  var page=new CalculatorPage{Form=form,Input=input,Result=input is null?null:HeatExchange.Calculate(input)};
  try{page.Saved=store.List();}catch(Exception e)when(e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or InvalidDataException or ArgumentException){log.LogError(e,"Reading variants failed");page.Message="Не удалось прочитать список вариантов. Проверьте файлы в App_Data; расчёт доступен.";}
  return page;
 }
 private BedInput? Parse(InputForm form)
 {
  var v=new double[InputForm.Fields.Length];
  for(int i=0;i<v.Length;i++)
  {
   var f=InputForm.Fields[i];string? text=form.Values.GetValueOrDefault(f.Key);
   if(string.IsNullOrWhiteSpace(text)||text.Length>100||!double.TryParse(text.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out v[i])||!double.IsFinite(v[i])||v[i]<f.Min||v[i]>f.Max||(f.Key=="Points"&&v[i]!=Math.Truncate(v[i])))
    ModelState.AddModelError(f.Key,$"{f.Label}: введите {(f.Key=="Points"?"целое число":"число")} от {f.Min} до {f.Max}.");
  }
  if(!ModelState.IsValid)return null;
  return new(v[0],v[1],v[2],v[3],v[4],v[5],v[6],v[7],v[8],v[9],v[10],(int)v[11]);
 }
}
