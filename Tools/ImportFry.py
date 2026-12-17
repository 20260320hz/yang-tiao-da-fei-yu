"""Prepare the approved Meshy single-mesh GLB for the PICO Transform rig.
One-time import, never downloads or spends credits. Coordinates specific to this sculpt.
Requires NumPy + SciPy. Unity bakes the result into shared .asset files.
"""
from pathlib import Path
import hashlib, json, struct
import numpy as np
from scipy.sparse import csr_matrix
from scipy.sparse.csgraph import connected_components

root = Path(__file__).resolve().parents[1]
work = root/'Logs/FryMeshy'
data = (work/'Fry.glb').read_bytes()
if hashlib.sha256(data).hexdigest() != 'd1d77267cde0ea2acce87d7b467f74023c35f6d0c2a8fa4b11dd65a71839c862':
    raise ValueError('Different sculpt. Review joint locations before importing.')
n = struct.unpack_from('<I',data,12)[0]
doc = json.loads(data[20:20+n])
def view(i):
    v = doc['bufferViews'][i]
    start = n+28+v.get('byteOffset',0)
    return data[start:start+v['byteLength']]
def read(i):
    v = doc['accessors'][i]
    return np.frombuffer(view(v['bufferView']),'<f4' if v['componentType']==5126 else '<u4').reshape(v['count'],-1)

points = read(1).copy()
faces = read(0).reshape(-1,3)
uv = read(2).copy()
uv[:,1] = 1-uv[:,1]
# Join identical positions for connectivity only. Preserve all UV seams on export.
_,ids = np.unique(points,axis=0,return_inverse=True)
weld = ids.reshape(-1)[faces]
x,y,z = points[faces].mean(1).T
x = x+.013
def island(mask,seed):
    rows = weld[mask]
    edges = np.vstack([rows[:,[0,1]],rows[:,[1,2]],rows[:,[2,0]]])
    graph = csr_matrix((np.ones(len(edges)),edges.T), shape=(ids.max()+1,)*2)
    labels = connected_components(graph,directed=False)[1]
    index = np.argmin(np.where(mask,(x-seed[0])**2+(y-seed[1])**2+(z-seed[2])**2,np.inf))
    return mask & (labels[weld[:,0]]==labels[weld[index,0]])

parts = {}
free = np.ones(len(faces),bool)
def take(name,mask,pivot):
    mask = mask & free
    if mask.sum()<24:
        raise ValueError(name)
    free[mask]=False
    parts[name]=(mask.copy(),np.array(pivot))
    print(name,mask.sum(),points[faces[mask]].min((0,1)).round(3),points[faces[mask]].max((0,1)).round(3))

legs = island(y<0,(.05,-.44,.06))
for s,suffix in [(-1,'L'),(1,'R')]:
    take('Leg'+suffix,legs & (s*x>0),(s*.055-.013,-.24,.04))
    arm = island((x*s>.096)&(y<.03),(s*.226,-.137,.048))
    take('Arm'+suffix,arm,(s*.096-.013,-.016,.037))
    take('Fin'+suffix,(s*x>.192)&(y>.091)&(y<.206)&(z<.06),(s*.191-.013,.143,.005))
back = island((y<.049)&free,(.08,-.08,-.18))
take('Tail',back & (x>.167)&(y<-.181)&(z>-.116),(.155,-.249,-.074))
for s,suffix in [(-1,'L'),(1,'R')]:
    lock = island(free & (s*x>.075)&(y<.045)&(z>.022),(s*.137,.016,.086))
    take('Hair'+suffix,lock,(s*.124-.013,.045,.08))
take('Head',back | (y>.056) | ((y>.031)&(abs(x)>.094)&(z>.045)),(-.013,.057,.023))
take('Dress',free,(0,-.47583,0))

# The source clip shows about one tenth of the height below the skirt.
# Shorten only the shins. Leave the shoe, skirt, shoulders and face at full scale.
lift=.085
legs_indices=np.unique(faces[legs])
points[legs_indices,1] += lift*np.clip((-.289-points[legs_indices,1])/.126,0,1)
# Rebuild smooth normals across UV seams for external lit viewers as well.
corners=points[faces]
normal=np.cross(corners[:,1]-corners[:,0],corners[:,2]-corners[:,0])
acc=np.zeros((ids.max()+1,3),dtype='<f4')
for column in weld.T: np.add.at(acc,column,normal)
acc /= np.maximum(np.linalg.norm(acc,axis=1,keepdims=True),1e-12)
glb=bytearray(data)
for i,values in [(1,points),(3,acc[ids.reshape(-1)])]:
    start=n+28+doc['bufferViews'][doc['accessors'][i]['bufferView']]['byteOffset']
    glb[start:start+values.nbytes]=values.tobytes()
    doc['accessors'][i].update(min=values.min(0).tolist(),max=values.max(0).tolist())
doc['extensionsUsed']=['KHR_materials_unlit']
doc['materials'][0]['extensions']={'KHR_materials_unlit':{}}
header=json.dumps(doc,separators=(',',':')).encode()
header+=b' '*(-len(header)%4)
result=root/'Builds/Models/ChubbyFish-Short.glb'
result.parent.mkdir(parents=True,exist_ok=True)
result.write_bytes(struct.pack('<4sIIII',b'glTF',2,len(glb)-n+len(header),len(header),0x4e4f534a)+header+glb[20+n:])
print(result)
# Extend cut edges into the adjoining volume to avoid cracks during movement.
def local(p):
    return (p+[.013,.47583-lift,-.036])*[1.87,1.87,-1.87]
with (work/'rig.bin').open('wb') as f:
    f.write(struct.pack('<I',len(parts)))
    for name,(mask,pivot) in parts.items():
        v,idx = np.unique(faces[mask],return_inverse=True)
        idx = idx.reshape(-1,3)
        vertices = np.hstack([local(points[v])-local(pivot),uv[v]])
        edges = np.vstack([idx[:,[0,1]],idx[:,[1,2]],idx[:,[2,0]]])
        ordered = np.sort(ids.reshape(-1)[v][edges],axis=1)
        _,first,count = np.unique(ordered,axis=0,return_index=True,return_counts=True)
        a,b = edges[first[count==1]].T
        if len(a):
            border,inner = np.unique(np.hstack([a,b]),return_inverse=True)
            c,d = np.split(inner+len(v),2)
            pad = vertices[border].copy()
            pad[:,:3] *= .65
            if name.startswith('Arm'): pad[:,0] += .028 if name.endswith('L') else -.028
            if name.startswith('Fin'): pad[:,0] += .02 if name.endswith('L') else -.02
            if name=='Head': pad[:,1] -= .024
            if name=='Dress': pad[:,1] = vertices[border,1]+.025
            vertices = np.vstack([vertices,pad])
            idx = np.vstack([idx,np.stack([a,b,c],1),np.stack([b,d,c],1)])
        f.write(struct.pack('<B',len(name))+name.encode())
        f.write(struct.pack('<3fII',*local(pivot),len(vertices),idx.size))
        f.write(vertices.astype('<f4').tobytes())
        f.write(idx.astype('<i4').tobytes())
(root/'Assets/Reef/MeshyFry.png').write_bytes(view(2))

