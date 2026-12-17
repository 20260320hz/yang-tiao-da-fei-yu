"""Check Meshy v2, submit one explicitly approved reference, or resume a saved task.
Only the one extracted still goes to Meshy. Never log credentials or signed URLs.
"""
import argparse
import json
import os
from pathlib import Path
import shutil
import struct
import subprocess

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'Logs' / 'FryMeshy'
CLI = ROOT / 'Logs' / 'MeshyCLI' / 'node_modules' / '.bin' / ('meshy.cmd' if os.name=='nt' else 'meshy')
TICKET = OUT / 'task.json'
LOCK = OUT / 'submitted.lock'
MODEL = OUT / 'Fry.glb'
REFERENCE = OUT / 'front.png'

def invoke(*args):
    if any(os.environ.get(k) for k in ('MESHY_BASE_URL','MESHY_BASE_URL_V2')):
        raise SystemExit('Use the official API host.')
    p=subprocess.run([str(CLI),*map(str,args),'--format','json'],cwd=ROOT,capture_output=True,
                     env=dict(os.environ,MESHY_CLI_NO_UPDATE_NOTIFIER='1',MESHY_REGION='global'))
    try:
        msg=json.loads(p.stdout)
    except ValueError:
        raise SystemExit('No CLI result. Check meshy operations list before retrying.')
    if p.returncode or not msg.get('ok'):
        code=(msg.get('error') or {}).get('code','unknown')
        raise SystemExit(f'Meshy {args[0]} failed ({code}). Do not resubmit. Check the CLI operation journal.')
    return msg['result']

def prepare(video):
    if not CLI.exists():
        subprocess.run([shutil.which('npm.cmd' if os.name=='nt' else 'npm'),'install','--prefix','Logs/MeshyCLI',
                       '--no-save','--no-audit','--no-fund','--ignore-scripts','meshy-cli@1.1.1'],cwd=ROOT,check=True)
    if video:
        if TICKET.exists() or LOCK.exists():
            raise SystemExit('Reference locked for the existing task')
        subprocess.run(['ffmpeg','-loglevel','error','-ss','13.5','-i',str(Path(video).resolve()),
                       '-frames:v','1','-y',str(REFERENCE)],check=True)
    if not REFERENCE.is_file():
        raise SystemExit('Pass --video with the local reference clip.')
    balance=invoke('balance','get')['balance']
    if balance<15:
        raise SystemExit('Not enough credits')
    opts=['image-to-3d','create','--image-url',str(REFERENCE),'--ai-model','meshy-t2.5',
          '--texture-model','meshy-n1','--texture-resolution','2k','--should-texture=true',
          '--pose-mode','a-pose','--target-formats','glb','--target-polycount','14000']
    out=invoke(*opts,'--dry-run')
    request=out['request']
    body=request['body']
    if not out['dry_run'] or request['url']!='https://api.meshy.ai/openapi/v2/image-to-3d' or \
        body.get('ai_model')!='meshy-t2.5' or body.get('texture_model')!='meshy-n1' or \
        body.get('texture_resolution')!='2k' or body.get('target_polycount')!=14000 or \
        body.get('add_low_poly') or body.get('target_formats')!=['glb']:
        raise SystemExit('Unexpected request')
    print('Balance and dry run OK. T2.5 + N1 / 2K / 14k triangles / A-pose / GLB. Estimate: 15 credits.')
    return opts

def resume():
    ident=json.loads(TICKET.read_text())['id']
    if not MODEL.exists():
        result=invoke('tasks','wait',ident,'--timeout','900')
        if result.get('task', result)['status']!='SUCCEEDED':
            raise SystemExit('Task not successful')
        invoke('download',ident,'-o',MODEL)
    with MODEL.open('rb') as f:
        magic,version,size,length,kind=struct.unpack('<4sIIII',f.read(20))
        if magic!=b'glTF' or version!=2 or size!=MODEL.stat().st_size or kind!=0x4E4F534A:
            raise SystemExit('Invalid GLB')
        data=json.loads(f.read(length))
    if not data.get('meshes') or not data.get('images'):
        raise SystemExit('Missing mesh or textures')
    print('Meshy GLB ready:',MODEL,'skins:',len(data.get('skins',[])))

if __name__=='__main__':
    ap=argparse.ArgumentParser(description=__doc__)
    ap.add_argument('action',choices=['check','submit','resume'])
    ap.add_argument('--video')
    ap.add_argument('--approve-15',action='store_true',help='one paid generation only')
    a=ap.parse_args()
    OUT.mkdir(parents=True,exist_ok=True)
    if a.action=='resume':
        resume()
    else:
        args=prepare(a.video)
        if a.action=='submit':
            if not a.approve_15 or TICKET.exists() or LOCK.exists():
                raise SystemExit('Requires --approve-15 and no previous submission.')
            LOCK.touch(exist_ok=False)
            item=invoke(*args)
            task=item.get('task', item)
            ident=task.get('id') or task.get('task_id')
            if not ident:
                raise SystemExit('Read the task ID from meshy operations list. Do not resubmit.')
            TICKET.write_text(json.dumps({'id':ident}))
            print('Task recorded. Use resume to wait and download.')

