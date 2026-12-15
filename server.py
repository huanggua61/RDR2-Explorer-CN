"""Explorer CN, loopback only. Python 3.10+, no dependencies."""
from pathlib import Path
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import json, math, os, re, sys, threading, time, webbrowser

ROOT = Path(__file__).resolve().parent
LOCAL = Path(os.environ.get('LOCALAPPDATA',Path.home()))
SOURCES = [('Explorer CN',LOCAL/'RDR2ExplorerCN'/'live.json'),
           ('Progress Map',LOCAL/'RDR2ProgressMap'/'live.json')]
if os.name=='nt':
    default_local=Path.home()/'AppData'/'Local'
    if LOCAL!=default_local:
        SOURCES += [(name,default_local/path.parent.name/path.name) for name,path in SOURCES]
LOCK = threading.Lock()
STORE = ROOT/'progress'

def migrate_progress():
    # Upgrade once. Copy only recognized, validated data, keeping prior versions untouched.
    if STORE.exists():return
    import tempfile
    for sibling in ['ExplorerCN-1.3','ExplorerCN-1.2','ExplorerCN-Lite','ExplorerCN']:
        candidate=ROOT.parent/sibling
        old=candidate/'progress'
        if not (candidate/'server.py').is_file() or not old.is_dir():continue
        files={}
        for name in ['settings.json']+['slot-%d.json'%i for i in range(1,6)]:
            path=old/name
            if not path.is_file():continue
            raw=path.read_bytes()
            data=json.loads(raw)
            (settings if name=='settings.json' else validate)(data)
            files[name]=raw
        if not files:continue
        temp=Path(tempfile.mkdtemp(prefix='upgrade-',dir=ROOT))
        for name,raw in files.items():(temp/name).write_bytes(raw)
        temp.rename(STORE)
        return

def setup():
    folders=[]
    if os.environ.get('RDR2_DIR'):
        folders.append(Path(os.environ['RDR2_DIR']))
    if os.name=='nt':
        import winreg
        for key in (r'SOFTWARE\WOW6432Node\Rockstar Games\Red Dead Redemption 2',r'SOFTWARE\Rockstar Games\Red Dead Redemption 2'):
            try:
                with winreg.OpenKey(winreg.HKEY_LOCAL_MACHINE,key) as h:
                    for field in ('InstallFolderSteam','InstallFolder','InstallFolderEpic'):
                        try:
                            p=Path(winreg.QueryValueEx(h,field)[0])
                            if p.is_absolute() and not p.drive.startswith(chr(92)):
                                folders.extend((p,p.parent))
                        except OSError:pass
            except OSError:pass
    for base in folders:
        exists=lambda name:(base/name).is_file()
        if not exists('RDR2.exe'):continue
        hook=exists('ScriptHookRDR2.dll')
        loader=exists('dinput8.dll') or exists('version.dll')
        tracker=exists('RDR2MapTracker.asi')
        net=exists('ScriptHookRDRNetAPI.dll') and any(base.glob('ScriptHook*Net*.asi'))
        script=exists('scripts/ExplorerCN.cs')
        return dict(found=True,hook=hook,loader=loader,tracker=tracker,net=net,script=script,sync=exists('scripts/ExplorerSync.cs'),eventScript=exists('scripts/ExplorerEvents.cs'))
    return dict(found=False)

def live(sources=None):
    states=[]
    for name,path in sources if sources is not None else SOURCES:
        try:
            stat=path.stat()
            age=time.time()-stat.st_mtime
            if age>5 or age < -2:
                states.append('stale')
                continue
            if stat.st_size>4096:
                raise ValueError()
            data=json.loads(path.read_text(encoding='utf-8-sig'))
            if not isinstance(data,dict): raise ValueError()
            vals=[data.get(k) for k in ('x','y','z','heading')]
            if not all(type(n) in (int,float) and abs(n)<1e6 and math.isfinite(n) for n in vals):
                raise ValueError()
            x,y,z,h=vals
            u,v=111.29+.01552*x,63.6-.01552*y
            if not (0<=u<=176 and 0<=v<=144) or x==y==0: raise ValueError()
            return dict(live=True,source=name,x=x,y=y,z=z,u=u,v=v,heading=(-h)%360,age=round(age,2))
        except FileNotFoundError: pass
        except (ValueError,OSError,OverflowError): states.append('invalid')
    return dict(live=False,reason=states[0] if states else 'missing')

def read_slot(path):
    if not path.exists(): return {'v':0,'done':[],'notes':{}}
    d=json.loads(path.read_text('utf8'))
    validate(d)
    return d

EVENT_KEYS=set(['0', '1', '2', '3', '4', '5', '6', '7', '8', '9', '10', '11', '12', '13', '14', '15', '16', '17', '18', '19', '20', '21', '24', '27', '28', '29', '30', '31', '32', '33', '34', '35', '36', '37', '38', '39', '40', '41', '42', '43', '44', '45', '48', '49', '50', '51', '53', '54', '55', '56', '57', '58', '59', '60', '61', '62', '63', '64', '65', '66', '67', '68', '69', '70', '71', '72', '73', '74', '75', '76', '77', '78', '79', '80', '81', '82', '83', '84', '85', '86', '87', '88', '89', '90', '91', '92', '95', '96', '97', '98', '99', '100', '101', '102', '103', '104', '105', '106', '107', '108', '109', '110', '111', '112', '113', '114', '115', '116', '117', '118', '119'])

def validate(d):
    if not isinstance(d,dict) or type(d.get('v'))!=int or not isinstance(d.get('done'),list) or not isinstance(d.get('notes'),dict):
        raise ValueError()
    blocks=d.get('eventCutoffs',{})
    if type(blocks)!=dict or any(k not in EVENT_KEYS or type(v)!=int or not 0<=v<10**15 for k,v in blocks.items()):raise ValueError()
    records=d.get('events',{})
    if not isinstance(records,dict):raise ValueError()
    for key,rec in records.items():
        if key not in EVENT_KEYS or not isinstance(rec,dict) or set(rec)!={'state','note'}:raise ValueError()
        if type(rec['state'])!=int or rec['state'] not in (0,1,2,3,4) or type(rec['note'])!=str or len(rec['note'])>120:raise ValueError()
    def valid(s):return isinstance(s,str) and re.fullmatch(r'[a-zA-Z0-9_-]{1,80}',s)
    if not isinstance(d.get('ignored',[]),list) or not all(map(valid,d.get('ignored',[]))):raise ValueError()
    if not all(map(valid,d['done'])) or not all(valid(k) and type(v)==str and len(v)<=120 for k,v in d['notes'].items()):
        raise ValueError()

def settings(d):
    if not isinstance(d,dict):raise ValueError()
    for key,lo,hi in [('cx',0,176),('cy',0,144),('z',1.2,8.5)]:
        if type(d.get(key)) not in (float,int) or not lo<=d[key]<=hi:raise ValueError()
    for key,valid in [('slot',range(1,6)),('filter',range(3)),('autoSlot',range(6)),('rate',(0,500,1000)),('at',range(1,10**15))]:
        if type(d.get(key))!=int or d[key] not in valid:raise ValueError()
    if d.get('range') not in ('200','500','1000','3000'):raise ValueError()
    if any(type(d.get(key))!=bool for key in ('showTowns','details','follow','fold')):raise ValueError()
    ids=d.get('shown')
    if not isinstance(ids,list) or len(ids)>18 or any(type(i)!=int or not 0<=i<18 for i in ids) or len(set(ids))!=len(ids):raise ValueError()
    if d.get('goal') is not None and (type(d['goal'])!=str or not re.fullmatch(r'[a-zA-Z0-9_-]{1,80}',d['goal'])):raise ValueError()
    if 'ev' in d:
        ev=d['ev']
        if type(ev)!=dict or set(ev)-{'bind','since','hideSeen'}!={'on','safe','only','view','alert','group','ch'}:raise ValueError()
        if type(ev.get('bind',0))!=int or ev.get('bind',0) not in range(6):raise ValueError()
        if type(ev.get('since',0))!=int or not 0<=ev.get('since',0)<10**15:raise ValueError()
        if type(ev.get('hideSeen',False))!=bool:raise ValueError()
        if any(type(ev[key])!=bool for key in ('on','safe','only','view')):raise ValueError()
        if any(type(ev[key])!=int or ev[key] not in allowed for key,allowed in [('ch',range(8)),('group',range(-1,5)),('alert',(0,80,150,250))]):raise ValueError()
    return {key:d.get(key) for key in 'slot cx cy z shown filter range rate fold follow details showTowns goal autoSlot at'.split()} | ({'ev':d['ev']} if 'ev' in d else {})

# Index in world coordinates. A passing player never triggers a completion.
table=json.loads((ROOT/'lookup.json').read_text('utf8'))
points={}
for kind,pid,x,y in table['coords']:
    key=(kind,pid.rsplit('-',1)[0] if kind==17 else None)
    points.setdefault(key,[]).append((pid,x,y))

def match(row):
    if not isinstance(row,list) or len(row)!=4:return
    k,i,x,y=row
    if type(k)!=int or type(i)!=int or not 0<=i<512:return
    if not all(type(n) in (int,float) and -10000<n<10000 for n in (x,y)):return
    if k==1 and i<20:return table['dreams'][i]
    if k==15 and 1<=i<=13:return table['fish'][i-1]
    if k not in (0,2,4,5,6,8,17) or (x==0 and y==0):return
    if k==17 and i>=len(table['plants']):return
    candidates=points.get((k,table['plants'][i] if k==17 else None),())
    radius={17:7,8:18,4:8,5:8}.get(k,12)
    near=sorted((math.hypot(a-x,b-y),pid) for pid,a,b in candidates if abs(a-x)<=radius+2 and abs(b-y)<=radius+2)
    if near and near[0][0]<=radius and (len(near)<2 or near[1][0]-near[0][0]>2):
        return near[0][1]

def collected():
    state='missing'
    for name,livepath in SOURCES:
        if name!='Explorer CN':continue
        f=livepath.with_name('collected.json')
        try:
            stat=f.stat()
            if not -2<=time.time()-stat.st_mtime<=12:
                state='stale'
                continue
            if not 0<stat.st_size<200000:raise ValueError()
            d=json.loads(f.read_text('utf-8-sig'))
            if not isinstance(d,dict) or d.get('schema')!=1 or any(type(d.get(k))!=int or d[k]<0 for k in ('passes','ts','errors')):raise ValueError()
            if not -2<=time.time()-d['ts']/1000<=12:
                state='stale'
                continue
            if not isinstance(d.get('rows'),list) or len(d['rows'])>3500:raise ValueError()
            if not live()['live']:return {'state':'waiting'}
            matches=[match(row) for row in d['rows']]
            return dict(state='ok',ids=sorted(set(matches)-{None}),unmatched=matches.count(None),passes=d['passes'],errors=d['errors'])
        except FileNotFoundError:pass
        except (OSError,ValueError,OverflowError,RecursionError):state='invalid'
    return {'state':state}


def event_status():
    reason='missing'
    for name,livefile in SOURCES:
        if name!='Explorer CN':continue
        path=livefile.with_name('events.json')
        try:
            now=time.time()
            info=path.stat()
            if not -2<=now-info.st_mtime<=12:
                reason='stale'
                continue
            if not 0<info.st_size<65000:raise ValueError()
            d=json.loads(path.read_text('utf-8-sig'))
            if type(d)!=dict or d.get('schema')!=1 or any(type(d.get(k))!=int for k in ('ts','counter','active','errors')):raise ValueError()
            if not -2000<=now*1000-d['ts']<=12000:
                reason='stale'
                continue
            if d['active'] not in (-1,-2) and str(d['active']) not in EVENT_KEYS:raise ValueError()
            if type(d.get('flag'))!=bool or not -1<=d['counter']<=120 or d['errors']<0:raise ValueError()
            if type(d.get('rows'))!=list or len(d['rows'])>len(EVENT_KEYS):raise ValueError()
            seen=set()
            for row in d['rows']:
                if type(row)!=list or len(row)!=4 or not all(type(v)==int for v in row):raise ValueError()
                key,state,started,at=row
                if str(key) not in EVENT_KEYS or key in seen or state not in (1,3) or not 0<started<=at<=d['ts']:raise ValueError()
                seen.add(key)
            if not live()['live']:return {'state':'waiting'}
            return dict(state='ok',rows=d['rows'],flag=d['flag'],active=d['active'],counter=d['counter'],errors=d['errors'])
        except FileNotFoundError:pass
        except (ValueError,OverflowError,OSError,RecursionError):reason='invalid'
    return {'state':reason}

class Handler(BaseHTTPRequestHandler):
    def log_message(self,*args): pass
    def send(self,data,status=200,fmt='application/json'):
        body=data if isinstance(data,bytes) else json.dumps(data,ensure_ascii=False,allow_nan=False).encode()
        self.send_response(status)
        self.send_header('Content-Type',fmt+'; charset=utf-8')
        self.send_header('Cache-Control','no-store')
        self.send_header('X-Content-Type-Options','nosniff')
        self.send_header('X-Frame-Options','DENY')
        self.send_header('Referrer-Policy','no-referrer')
        self.send_header('Content-Length',str(len(body)))
        self.end_headers()
        try:self.wfile.write(body)
        except (ConnectionError,OSError):pass

    def do_GET(self):
        host='127.0.0.1:'+str(self.server.server_port)
        if self.headers.get('Host')!=host: return self.send({},403)
        post=self.command=='POST'
        if not post:
            if self.path in ('/','/Map.html'):return self.send((ROOT/'Map.html').read_bytes(),200,'text/html')
            if self.path=='/api/events':return self.send(event_status())
            if self.path=='/api/live':return self.send(live())
            if self.path=='/api/collected':return self.send(collected())
            if self.path=='/api/setup':return self.send(setup())
        m=re.fullmatch(r'/api/slot/([1-5])',self.path)
        prefs=self.path=='/api/settings'
        if not m and not prefs:return self.send({},404)
        path=STORE/('settings.json' if prefs else 'slot-'+m[1]+'.json')
        with LOCK:
            try:
                if prefs:
                    current=settings(json.loads(path.read_text('utf8'))) if path.exists() else {}
                else:current=read_slot(path)
                if not post:return self.send(current)
                if self.headers.get('Origin')!='http://'+host or self.headers.get('Content-Type')!='application/json':
                    return self.send({},403)
                size=int(self.headers.get('Content-Length',0))
                if not 0<size<=4_000_000: return self.send({},413)
                d=json.loads(self.rfile.read(size))
                if prefs:
                    data=settings(d)
                    if 'ev' in current and 'ev' not in data:data['ev']=current['ev']
                    if current.get('at',0)>data['at']:return self.send({},409)
                else:
                    validate(d)
                    if current['v']!=d['v']:return self.send({},409)
                    data={'eventCutoffs':d.get('eventCutoffs',current.get('eventCutoffs',{})),'events':d.get('events',current.get('events',{})),'v':d['v']+1,'done':d['done'],'notes':d['notes'],'ignored':d.get('ignored',current.get('ignored',[]))}
                STORE.mkdir(exist_ok=True)
                tmp=path.with_suffix('.tmp')
                tmp.write_text(json.dumps(data,ensure_ascii=False),'utf8')
                tmp.replace(path)
                return self.send({'at':data['at']} if prefs else {'v':data['v']})
            except (OSError,ValueError,OverflowError,RecursionError):return self.send({},400)
    do_POST=do_GET

class LocalServer(ThreadingHTTPServer):
    allow_reuse_address = False

def start():
    for port in range(8791,8811):
        try: return LocalServer(('127.0.0.1',port),Handler)
        except OSError:pass
    raise RuntimeError('Ports 8791-8810 busy')
if __name__=='__main__':
    migrate_progress()
    server=start()
    url='http://127.0.0.1:%d/' % server.server_port
    print('Explorer CN | Story Mode Only | Ctrl+C to stop\n'+url,flush=True)
    if '--no-browser' not in sys.argv:webbrowser.open(url)
    try:server.serve_forever()
    except KeyboardInterrupt:pass
    finally:server.server_close()
