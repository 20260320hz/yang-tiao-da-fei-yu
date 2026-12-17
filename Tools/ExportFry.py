"""Export the baked, articulated local hatchling as a standalone glTF 2.0 viewer asset."""
import re
import json
import struct
from pathlib import Path
import numpy as np

ROOT=Path(__file__).resolve().parents[1]
REEF=ROOT/'Assets/Reef'
scene=(ROOT/'Assets/Scenes/FirstLight.unity').read_text(encoding='utf8')
parts=re.split(r'^--- !u!\d+ &(\d+)\s*$',scene,flags=re.M)
records=dict(zip(parts[1::2],parts[2::2]))
def field(record,key):
    return re.search(r'^  '+key+r': (.+)$',record,re.M)[1]
def vector(record,key):
    return [float(x) for x in re.findall(r'[xyzw]: ([^,}]+)',field(record,key))]
def obj(record):
    return records[re.search(r'fileID: (\d+)',field(record,'m_GameObject'))[1]]
root=next(r for r in records.values() if r.startswith('\nTransform:') and field(obj(r),'m_Name')=='Fry')
prefix='MeshyFry' if (REEF/'Art/MeshyFryHead.asset').exists() else 'Fry'
data=bytearray()
g=dict(asset={'version':'2.0','generator':'LumaReef / Unity Fry'},scene=0,
       scenes=[dict(nodes=[0])],nodes=[],meshes=[],bufferViews=[],accessors=[],
       extensionsUsed=['KHR_materials_unlit'],textures=[{'source':0}],
       materials=[dict(name='Lagoon',doubleSided=True,extensions={'KHR_materials_unlit':{}},
                       pbrMetallicRoughness=dict(baseColorTexture={'index':0},metallicFactor=0,roughnessFactor=1))])
def view(b):
    base=len(data)
    data.extend(b);data.extend(bytes(-len(data)%4))
    g['bufferViews'].append(dict(buffer=0,byteOffset=base,byteLength=len(b)))
    return len(g['bufferViews'])-1
def buf(a,typ):
    entry=dict(bufferView=view(a.tobytes()),componentType=5123 if typ=='SCALAR' else 5126,count=len(a),type=typ)
    if typ=='VEC3':entry.update(min=a.min(axis=0).tolist(),max=a.max(axis=0).tolist())
    g['accessors'].append(entry)
    return len(g['accessors'])-1
def mesh(name):
    src=(REEF/'Art'/(prefix+name+'.asset')).read_text()
    def binary(key):
        return bytes.fromhex(re.search(r' '+key+r': ([a-fA-F0-9]+)',src)[1])
    vertices=np.frombuffer(binary('_typelessdata'),dtype='<f4').reshape((-1,8)).copy()
    assert len(vertices)==int(re.search(r'm_VertexCount: (\d+)',src)[1])
    indices=np.frombuffer(binary('m_IndexBuffer'),dtype='<u2').reshape((-1,3))
    assert indices.max()<len(vertices) and np.isfinite(vertices).all()
    vertices[:,2]*=-1
    vertices[:,7]=1-vertices[:,7]
    attributes=dict(POSITION=buf(vertices[:,:3],'VEC3'),TEXCOORD_0=buf(vertices[:,6:],'VEC2'))
    p=dict(indices=buf(indices.flatten(),'SCALAR'),material=0,attributes=attributes)
    g['meshes'].append(dict(name=name,primitives=[p]))
    return len(g['meshes'])-1
def visit(r):
    name=field(obj(r),'m_Name')
    p=vector(r,'m_LocalPosition');p[2]*=-1
    assert vector(r,'m_LocalRotation')==[0,0,0,1]
    n=dict(name=name,translation=p,scale=vector(r,'m_LocalScale'))
    if name!='Fry':n['mesh']=mesh(name)
    i=len(g['nodes']);g['nodes'].append(n)
    kids=[visit(records[k]) for k in re.findall(r'^  - \{fileID: (\d+)\}',r,re.M)]
    if kids:n['children']=kids
    return i
visit(root)
assert len(g['meshes'])==(11 if prefix=='MeshyFry' else 12)
g['images']=[dict(bufferView=view((REEF/(prefix+'.png')).read_bytes()),mimeType='image/png')]
g['buffers']=[dict(byteLength=len(data))]
meta=json.dumps(g,separators=(',',':')).encode()
meta+=b' '*(-len(meta)%4)
out=ROOT/'Builds/Models'/('ChubbyFish-parts.glb' if prefix=='MeshyFry' else 'ChubbyFish-local.glb')
out.parent.mkdir(parents=True,exist_ok=True)
out.write_bytes(struct.pack('<4sIIII',b'glTF',2,28+len(meta)+len(data),len(meta),0x4E4F534A)+meta+
                struct.pack('<II',len(data),0x004E4942)+data)
print(out,out.stat().st_size,'bytes',sum(a['count']//3 for a in g['accessors'] if a['type']=='SCALAR'),'triangles')
