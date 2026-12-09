"""Real HTTP tests, isolated storage, including persistence across process restart."""
import uuid,contextlib
import urllib.request,urllib.parse,urllib.error,http.cookiejar,re,html,json,time,subprocess,os,tempfile
from pathlib import Path
repo=Path(__file__).resolve().parents[1];web=repo/'PackedBed.Web';base='http://127.0.0.1:5188/'
op=urllib.request.build_opener(urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()))
defaults=dict(Height='3',Area='1',Porosity='.4',Diameter='.04',Alpha='12',GasFlow='1',GasCp='1100',SolidFlow='2',SolidCp='900',GasIn='900',SolidIn='25',Points='21')
checks=[]
def get(url=base):return op.open(url,timeout=10).read().decode()
def post(action,changes=None,name='',token=True):
 page=get();t=html.unescape(re.search(r'name="__RequestVerificationToken"[^>]*value="([^"]+)"',page).group(1))
 values=defaults|dict(changes or {});data={'Values['+k+']':v for k,v in values.items()};data['Name']=name
 if token:data['__RequestVerificationToken']=t
 return op.open(base+'Calculator/'+action,urllib.parse.urlencode(data).encode(),timeout=10)
def check(name,condition):assert condition,name;checks.append(name)
def csv(changes=None):return [list(map(float,row.split(';'))) for row in post('Csv',changes).read().decode().strip().splitlines()[1:]]
tmp=repo/'TestResults'/('http-'+str(uuid.uuid4()));tmp.mkdir(parents=True)
with contextlib.nullcontext():
 env=os.environ.copy();env['VariantDirectory']=str(Path(tmp)/'variants')
 def start():
  process=subprocess.Popen(['dotnet','bin/Release/net8.0/PackedBed.Web.dll','--urls',base],cwd=web,env=env,stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL)
  for _ in range(60):
   try:get();return process
   except (OSError,urllib.error.URLError):time.sleep(.25)
  process.terminate();raise AssertionError('Server did not start')
 process=start()
 try:
  check('GET renders form and two charts',get().count('<svg')==2)
  rows=csv();check('CSV has 21 rows',len(rows)==21)
  check('Opposite-end inlet boundaries',rows[0][1]==900 and rows[-1][2]==25)
  check('Energy balance',abs(1100*(900-rows[-1][1])-1800*(rows[0][2]-25))<1e-6)
  # Independent shooting: solve ODEs by RK4 with two guessed solid outlet temperatures.
  K=12*6*(1-.4)/.04;h=3/4000
  def shoot(s):
   g=900.
   def rhs(g,s):return -K/1100*(g-s),-K/1800*(g-s)
   for _ in range(4000):
    a,b=rhs(g,s);c,d=rhs(g+h*a/2,s+h*b/2);e,f=rhs(g+h*c/2,s+h*d/2);j,k=rhs(g+h*e,s+h*f)
    g+=h*(a+2*c+2*e+j)/6;s+=h*(b+2*d+2*f+k)/6
   return g,s
  g0,s0=shoot(0);g1,s1=shoot(1);out=(25-s0)/(s1-s0);g,s=shoot(out)
  check('Independent RK4 shooting matches analytic outlets',abs(out-rows[0][2])<1e-5 and abs(g-rows[-1][1])<1e-5)
  check('Decimal comma accepted',len(csv({'Porosity':'0,4'}))==21)
  eq=csv(dict(Height='1',Porosity='.5',Diameter='.03',Alpha='10',GasCp='1000',SolidFlow='1',SolidCp='1000',GasIn='1000',SolidIn='0',Points='3'))
  check('Equal capacity midpoint',abs(eq[1][1]-750)<1e-8 and abs(eq[1][2]-250)<1e-8)
  check('Zero heat transfer',all(r[1]==900 and r[2]==25 for r in csv({'Alpha':'0'})))
  check('Equal inlet temperatures',all(abs(r[3])<1e-8 for r in csv({'GasIn':'25'})))
  check('Reverse heat transfer',all(r[3]<0 for r in csv({'GasIn':'25','SolidIn':'900'})))
  for key,val in [('Height',''),('Height','0'),('GasFlow','-1'),('Porosity','1'),('Diameter','NaN'),('Alpha','Infinity'),('GasIn','-274'),('Points','1'),('Points','502'),('Points','2.5'),('Height','abc'),('Height','9'*101)]:
   page=post('Calculate',{key:val}).read().decode();check('Reject '+key+'='+val[:12],'id="profile"' not in page)
  try:post('Save',name='CSRF',token=False);raise AssertionError('CSRF accepted')
  except urllib.error.HTTPError as ex:check('Missing token returns 400',ex.code==400)
  check('No title cannot save','validation-summary-errors' in post('Save').read().decode())
  response=post('Save',name='Baseline persistence');url=response.url;check('Saved variant redirects to UUID',bool(re.search(r'[0-9a-f]{8}-[0-9a-f-]{27}',url)))
  first=get(url);check('Saved variant reopens','Baseline persistence' in first)
  post('Save',{'Height':'5'},name='Second regime');check('Two records preserved',len(list((Path(tmp)/'variants').glob('*.json')))==2)
  process.terminate();process.wait(timeout=10);process=start()
  check('Variant survives restart','Baseline persistence' in get(url))
  response=post('Save',name='<script>alert(1)</script>');page=response.read().decode();check('Saved name HTML encoded','<script>alert(1)</script>' not in page)
  try:get(base+'?id=00000000-0000-0000-0000-000000000001');raise AssertionError('Missing id accepted')
  except urllib.error.HTTPError as ex:check('Unknown variant returns 404',ex.code==404)
 finally:process.terminate();process.wait(timeout=10)
(repo/'TestResults').mkdir(exist_ok=True)
(repo/'TestResults/http-tests.json').write_text(json.dumps(checks,ensure_ascii=False,indent=2),encoding='utf-8')
print(len(checks),'HTTP checks passed')
