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
if ROOT.name=='ExplorerCN-Lite' and (ROOT.parent/'ExplorerCN'/'server.py').is_file() and not STORE.exists():
    STORE=ROOT.parent/'ExplorerCN'/'progress'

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
        return dict(found=True,hook=hook,loader=loader,tracker=tracker,net=net,script=script)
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

def validate(d):
    if not isinstance(d,dict) or type(d.get('v'))!=int or not isinstance(d.get('done'),list) or not isinstance(d.get('notes'),dict):
        raise ValueError()
    def valid(s):return isinstance(s,str) and re.fullmatch(r'[a-zA-Z0-9_-]{1,80}',s)
    if not all(map(valid,d['done'])) or not all(valid(k) and type(v)==str and len(v)<=120 for k,v in d['notes'].items()):
        raise ValueError()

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
            if self.path=='/api/live':return self.send(live())
            if self.path=='/api/setup':return self.send(setup())
        m=re.fullmatch(r'/api/slot/([1-5])',self.path)
        if not m:return self.send({},404)
        path=STORE/('slot-'+m[1]+'.json')
        with LOCK:
            try:
                current=read_slot(path)
                if not post:return self.send(current)
                if self.headers.get('Origin')!='http://'+host or self.headers.get('Content-Type')!='application/json':
                    return self.send({},403)
                size=int(self.headers.get('Content-Length',0))
                if not 0<size<=4_000_000: return self.send({},413)
                d=json.loads(self.rfile.read(size))
                validate(d)
                if current['v']!=d['v']:return self.send({},409)
                data={'v':d['v']+1,'done':d['done'],'notes':d['notes']}
                STORE.mkdir(exist_ok=True)
                tmp=path.with_suffix('.tmp')
                tmp.write_text(json.dumps(data,ensure_ascii=False),'utf8')
                tmp.replace(path)
                return self.send({'v':data['v']})
            except (OSError,ValueError):return self.send({},400)
    do_POST=do_GET

class LocalServer(ThreadingHTTPServer):
    allow_reuse_address = False

def start():
    for port in range(8791,8811):
        try: return LocalServer(('127.0.0.1',port),Handler)
        except OSError:pass
    raise RuntimeError('Ports 8791-8810 busy')
if __name__=='__main__':
    server=start()
    url='http://127.0.0.1:%d/' % server.server_port
    print('Explorer CN | Story Mode Only | Ctrl+C to stop\n'+url,flush=True)
    if '--no-browser' not in sys.argv:webbrowser.open(url)
    try:server.serve_forever()
    except KeyboardInterrupt:pass
    finally:server.server_close()
