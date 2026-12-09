using System.Text.Json;
using PackedBed.Core;
namespace PackedBed.Web.Services;
public sealed record SavedVariant(Guid Id,string Name,DateTimeOffset Created,BedInput Input,int Version=1);
/// <summary>Single application instance. One immutable JSON file per variant; atomic rename.</summary>
public sealed class VariantStore(string directory)
{
 private readonly object gate=new();
 public IReadOnlyList<SavedVariant> List()
 {
  lock(gate){Directory.CreateDirectory(directory);return Directory.EnumerateFiles(directory,"*.json").Select(Read).Where(v=>v!=null).Cast<SavedVariant>().OrderByDescending(v=>v.Created).ToArray();}
 }
 public SavedVariant? Get(Guid id){lock(gate)return Read(Path.Combine(directory,id+".json"));}
 private SavedVariant? Read(string file)
 {
  if(!File.Exists(file))return null;
  var v=JsonSerializer.Deserialize<SavedVariant>(File.ReadAllText(file));
  if(v is null||v.Version!=1)throw new InvalidDataException("Неподдерживаемый формат сохранённого варианта.");
  HeatExchange.Validate(v.Input);return v;
 }
 public SavedVariant Save(string name,BedInput input)
 {
  name=name.Trim();if(name.Length is <1 or >80)throw new ArgumentException("Название: от 1 до 80 символов.");
  HeatExchange.Validate(input);
  lock(gate)
  {
   Directory.CreateDirectory(directory);var v=new SavedVariant(Guid.NewGuid(),name,DateTimeOffset.UtcNow,input);
   string target=Path.Combine(directory,v.Id+".json"),tmp=target+".tmp";
   try{File.WriteAllText(tmp,JsonSerializer.Serialize(v,new JsonSerializerOptions{WriteIndented=true}));File.Move(tmp,target);}
   finally{if(File.Exists(tmp))File.Delete(tmp);}
   return v;
  }
 }
}
