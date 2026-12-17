"""Inspect spatial UI bindings in a LumaReef APK. Follow with an emulator check."""
import argparse
import json
import struct
import zipfile


def read_scene(apk):
    with zipfile.ZipFile(apk) as archive:
        data = archive.read('assets/SpatialAdapterExport/Assets/Scenes/FirstLight.unity.glb')
    if data[:4] != b'glTF':
        raise ValueError('Unexpected spatial scene')
    n = struct.unpack_from('<I', data, 12)[0]
    return json.loads(data[20:20+n]), memoryview(data)[28+n:]


def check_showcase(scene, buf, arrival=False):
    """Fail closed on a stripped scene or an older build missing the new gameplay."""
    nodes = scene['nodes']

    def one(name, parent=None):
        pool = nodes if parent is None else (nodes[i] for i in parent.get('children', []))
        matches = [n for n in pool if n.get('name') == name]
        if len(matches) != 1:
            raise ValueError(f'Expected one {name}, found {len(matches)}')
        return matches[0]

    def geometry(parent, name):
        node = one(name, parent)
        primitive = scene['meshes'][node['mesh']]['primitives'][0]
        if scene['accessors'][primitive['attributes']['POSITION']]['count'] < 3:
            raise ValueError(f'Empty geometry for {name}')
        return primitive

    def card(parent, name, atlas, index, height, left=2, right=510):
        prim = geometry(parent, name)
        if scene['materials'][prim['material']]['name'] != atlas:
            raise ValueError(f'Wrong atlas for {name}')
        a = scene['accessors'][prim['attributes']['TEXCOORD_0']]
        if a['componentType'] != 5126 or a['count'] != 4 or a['type'] != 'VEC2':
            raise ValueError(f'Unexpected texture coordinates on {name}')
        view = scene['bufferViews'][a['bufferView']]
        offset = view.get('byteOffset', 0) + a.get('byteOffset', 0)
        uv = [struct.unpack_from('<ff', buf, offset+i*view.get('byteStride', 8)) for i in range(4)]
        actual = {(round(u*2048)-index%4*512, round(v*2048)-index//4*height) for u, v in uv}
        if actual != {(x, y) for x in (left, right) for y in (2, height-2)}:
            raise ValueError(f'Wrong atlas cell for {name}: {actual}')

    desk = one('TideDesk')
    if arrival:
        coach = one('FirstSteps')
        for item in ('Halo', 'Glove'):
            geometry(coach, item)
        for i in range(11):
            item = f'Cue{i}' if i < 10 else 'Key63'
            primitive = geometry(coach if i < 10 else desk, item)
            if scene['materials'][primitive['material']]['name'] != 'FirstSteps':
                raise ValueError(f'Wrong teaching material on {item}')
            channel = scene['accessors'][primitive['attributes']['TEXCOORD_0']]
            view = scene['bufferViews'][channel['bufferView']]
            offset = view.get('byteOffset', 0) + channel.get('byteOffset', 0)
            uv = [struct.unpack_from('<ff', buf, offset+j*view.get('byteStride', 8)) for j in range(4)]
            if {(round(u*1024),round(v*2048)-i*128) for u,v in uv} != {
                    (x,y) for x in (0,1024 if i<10 else 512) for y in ((3,125) if i<10 else (0,128))}:
                raise ValueError(f'Wrong tutorial text on {item}')
        print('Arrival: ten prompts, three-dimensional pointer, ring and toolbar verified.')
    for i in range(63):
        geometry(desk, f'Key{i}')
    book = one('Journal', desk)
    text = one('Words', book)
    for i in range(8, 72):
        card(text, f'Word{i}', 'Journal', i, 88)
    for column in range(9):
        for digit in range(10):
            card(book, f'Digit{column}_{digit}', 'Journal', 72+digit, 88, 224, 288)
    booth = one('Booth', desk)
    for i in range(8, 90):
        if i not in (55, 56, 57, 58, 71, 72):
            card(booth, f'Slip{i}', 'Bazaar', i, 84)

    pantry = one('Pantry', one('Wilds'))
    for i in range(6):
        geometry(pantry, f'Snack{i}')
    weather = one('Weather', one('Forum', one('Voyage')))
    for i in range(1, 4):
        arena = one(f'Set{i}', weather)
        expected = ['Boundary'] + [f'Visitor{j}' for j in range(16)]
        # Stadium animates these by sibling index. Names alone are insufficient.
        if [nodes[j]['name'] for j in arena['children']] != expected:
            raise ValueError(f'Wrong prop order in arena {i}')
        for name in expected:
            geometry(arena, name)
    for actor in (one('Cub', one('Garden')), one('Runner0', one('Forum')), one('Runner1', one('Forum'))):
        kit = one('Lineage', actor)
        for i in range(1, 6):
            geometry(kit, f'Orbiter{i}')
        for i in range(1, 10):
            for side in 'LR':
                geometry(kit, f'Graft{i}{side}')
    print('Showcase: 230 additional atlas cells, 6 snacks, 3 arenas, 3 mutation and graft rigs checked.')


def check_fry(scene, buf):
    babies=[n for n in scene['nodes'] if n.get('name')=='Fry']
    if len(babies)!=6:
        raise ValueError('Missing birth, nursery, arena or closeup model')
    expected=set('Head Dress ArmL ArmR LegL LegR FinL FinR Tail HairL HairR'.split())
    for root in babies:
        children=list(root.get('children',[]))
        found=set()
        bounds={}
        while children:
            node=scene['nodes'][children.pop()]
            children.extend(node.get('children',[]))
            if node['name']=='ShellPin':
                names={scene['nodes'][j]['name'] for j in node.get('children', [])}
                if names!={'Pin0','Pin1','Pin2','Pin3'} or len(node['children'])!=4:
                    raise ValueError('Expected four hairpin choices')
                continue
            if node['name'] in ('Pin0','Pin1','Pin2','Pin3'):
                part=scene['meshes'][node['mesh']]['primitives'][0]
                if (scene['materials'][part['material']].get('name')!='Silk'
                        or scene['accessors'][part['indices']]['count']<120):
                    raise ValueError('Incomplete birth pin')
                continue
            if node['name'] in ('BrowL','BrowR'):
                if 'mesh' not in node:
                    raise ValueError('Missing brow geometry')
                continue
            prim=scene['meshes'][node['mesh']]['primitives'][0]
            paint=scene['materials'][prim['material']]
            if paint.get('name')!='MeshyFry' or 'TEXCOORD_0' not in prim['attributes']:
                raise ValueError('Missing Meshy texture coordinates or material')
            if 'KHR_materials_unlit' not in paint.get('extensions',{}):
                raise ValueError('Unexpected lit material on the hatchling')
            tex=paint['pbrMetallicRoughness']['baseColorTexture']['index']
            image=scene['images'][scene['textures'][tex]['source']]
            start=scene['bufferViews'][image['bufferView']].get('byteOffset',0)
            if image['mimeType']!='image/png' or struct.unpack_from('>II',buf,start+16)!=(2048,2048):
                raise ValueError('Expected the embedded 2K color map')
            coords=scene['accessors'][prim['attributes']['POSITION']]
            y=node.get('translation',[0,0,0])[1]
            bounds[node['name']]=[coords[key][1]+y for key in ('min','max')]
            if node['name'] not in ('SmileLids', 'BlinkLids'):
                found.add(node['name'])
        if found!=expected:
            raise ValueError('Wrong body parts: '+str(found))
        for leg in ['LegL','LegR']:
            foot=bounds[leg][0]
            ratio=(bounds['Dress'][0]-foot)/(bounds['Head'][1]-foot)
            if abs(foot)>.01 or not .08<ratio<.125:
                raise ValueError(f'Wrong short leg ratio or ground contact: {ratio}, {foot}')
    print('Fry: 6 characters, 11 moving parts each, 2K unlit texture, short legs grounded.')

def check_portal_collider(apk):
    """The GLB has renderers only. Read the actual Unity Android player scene."""
    stem = 'assets/bin/Data/level0'
    with zipfile.ZipFile(apk) as archive:
        names = archive.namelist()
        count = sum(name.startswith(stem+'.split') for name in names)
        data = (b''.join(archive.read(f'{stem}.split{i}') for i in range(count))
                if count else archive.read(stem))

    # Unity 6000.3 Android, serialized file v22, little endian, stripped type
    # tree. Reject unknown layouts rather than inferring components by name.
    size, base = struct.unpack_from('>QQ', data, 24)
    if (struct.unpack_from('>I', data, 8)[0] != 22 or data[16] or size != len(data)
            or not data.startswith(b'6000.3.', 48)):
        raise ValueError('Unsupported Unity player scene for portal collider check')
    pos = data.index(0, 48)+1
    platform, tree, type_count = struct.unpack_from('<iBi', data, pos)
    if platform != 13 or tree or not 0 < type_count < 4096:
        raise ValueError('Expected stripped Android scene')
    pos += 9
    classes = []
    for _ in range(type_count):
        kind, = struct.unpack_from('<i', data, pos)
        classes.append(kind)
        pos += 23 + (16 if kind == 114 else 0)  # MonoBehaviour script hash
    total, = struct.unpack_from('<I', data, pos)
    pos = (pos+7) & ~3
    if pos+24*total > base:
        raise ValueError('Invalid Unity scene object table')
    objects = {}
    raw = memoryview(data)
    for j in range(total):
        key, offset, length, index = struct.unpack_from('<qQIi', data, pos+j*24)
        objects[key] = classes[index], raw[base+offset:base+offset+length]

    def game_object(label):
        hits = []
        for key, (kind, obj) in objects.items():
            if kind != 1:
                continue
            n, = struct.unpack_from('<I', obj)
            start = 12+12*n  # component list, layer, name length
            if obj[start-4:start+len(label)] == struct.pack('<I', len(label))+label:
                ids = [struct.unpack_from('<q', obj, 8+12*i)[0] for i in range(n)]
                hits.append((key, ids))
        if len(hits) != 1:
            raise ValueError(f'Expected one serialized {label!r} object, got {len(hits)}')
        return hits[0]

    portal, parts = game_object(b'Portal')
    _, group = game_object(b'ReefTrial')
    transform, = [objects[i][1] for i in parts if objects[i][0] == 4]
    parent, = struct.unpack_from('<q', transform, len(transform)-8)
    spheres = [objects[i][1] for i in parts if objects[i][0] == 135]
    if parent not in group or len(spheres) != 1:
        raise ValueError('Missing sphere on ReefTrial/Portal')
    sphere = spheres[0]
    if (len(sphere) != 60 or struct.unpack_from('<iq', sphere) != (0, portal)
            or sphere[40] != 1 or not .0779 < struct.unpack_from('<f', sphere, 44)[0] < .0781):
        raise ValueError('Wrong portal collider owner, enabled flag or radius')


def check_horizon(scene, buf, root, child):
    """Verify the panorama embedded by the spatial exporter, not the source painting."""
    import io
    from PIL import Image

    sky = child(root, "Horizon")
    prim = scene["meshes"][sky["mesh"]]["primitives"][0]
    material = scene["materials"][prim["material"]]
    texture = material["pbrMetallicRoughness"]["baseColorTexture"]["index"]
    image = scene["images"][scene["textures"][texture]["source"]]
    if material["name"] != "Solstice" or image.get("name") != "Solstice":
        raise ValueError("Wrong sky texture")
    view = scene["bufferViews"][image["bufferView"]]
    start = view.get("byteOffset", 0)
    with Image.open(io.BytesIO(buf[start:start+view["byteLength"]])) as sky:
        width, height = sky.size
        if width < 1024 or height * 2 != width:
            raise ValueError("Wrong sky resolution")
        error = sum(abs(a-b) for y in range(height)
                    for a, b in zip(sky.getpixel((0, y))[:3], sky.getpixel((width-1, y))[:3]))
        mean = error / (3 * height)
        if mean > 4:
            raise ValueError(f"Horizon wrap mismatch {mean:.2f}/255")
        print(f"Horizon: {width} x {height}, edge difference {mean:.2f}/255.")


def check_return_route(scene, root, child):
    """Check what the vendor spatial exporter actually wrote, not just Editor meshes."""
    nodes = scene['nodes']

    def geometry(host, label):
        node = child(host, label)
        for prim in scene['meshes'][node['mesh']]['primitives']:
            if scene['accessors'][prim['indices']]['count'] < 12:
                raise ValueError(f'Empty guide geometry: {label}')
        return node

    def descendants(node):
        yield node
        for i in node.get('children', []):
            yield from descendants(nodes[i])

    for name in ('Keeper', 'Rift', 'Stream', 'Ward', 'Front', 'Nova'):
        old = [nodes[i] for i in root['children'] if nodes[i].get('name') == name]
        if any('mesh' in n for target in old for n in descendants(target)):
            raise ValueError('Old prologue art still present: ' + name)
    guides = child(root, 'GuideSchool')
    for i in range(3):
        geometry(geometry(guides, f'Pilot{i}'), 'Tail')
    fish = child(child(root, 'Wilds'), 'Courier')
    for name in ('Body', 'FinL', 'FinR', 'Escort'):
        geometry(fish, name)
    tail = geometry(fish, 'Train')
    for side in 'LR':
        geometry(tail, 'Fan'+side)
    for name in ('BlinkLids', 'SmileLids'):
        geometry(child(child(root, 'Fry'), 'Head'), name)
    geometry(child(child(root, 'QuestGifts'), 'Prize'), 'Coin')
    # A caption is a quad (six indices), unlike the solid guides above.
    # The trial atlas check validates all 16 cells, including these two.
    for index in (14, 15):
        card = child(child(root, 'ReefTrial'), 'Line'+str(index))
        prim, = scene['meshes'][card['mesh']]['primitives']
        if scene['accessors'][prim['indices']]['count'] != 6:
            raise ValueError(f'Expected a two-triangle trial label: {index}')
    print('Return: animated guides, whale, intro lids, prize and encouragement prompts verified.')


def check_quest(scene, buf, apk, require_poke=False, require_reunion=False, require_school=False):
    """Check the baked trial, label pixels and UVs, and opening set."""
    nodes = scene['nodes']

    def child(parent, name):
        found = [nodes[i] for i in parent['children'] if nodes[i].get('name') == name]
        if len(found) != 1:
            raise ValueError(f'Expected one {name} under {parent.get("name")}')
        return found[0]

    def model(node, count, material='Silk'):
        prim, = scene['meshes'][node['mesh']]['primitives']
        vertices = scene['accessors'][prim['attributes']['POSITION']]
        paint = scene['materials'][prim['material']]
        if (vertices['count'] != count or paint.get('name') != material
                or scene['accessors'][prim['indices']]['count'] < 6):
            raise ValueError(f'Wrong quest geometry or material on {node["name"]}')
        return prim

    roots = scene['scenes'][scene['scene']]['nodes']
    root = child({'children': roots}, 'FirstLight')
    if require_reunion:
        if require_school:
            check_return_route(scene, root, child)
            check_horizon(scene, buf, root, child)
        def mesh_at(path, minimum=30):
            node = root
            for name in path.split('/'):
                node = child(node, name)
            meshes = scene['meshes'][node['mesh']]['primitives']
            if not meshes or sum(scene['accessors'][m['indices']]['count'] for m in meshes) < minimum:
                raise ValueError(f'Empty prop in exported scene: {path}')

        if require_school:
            for i in range(2):
                for path in (f'Voyage/Forum/Runner{i}/Lineage', f'Voyage/Closeup{i}/Bust'):
                    for part in ('SmileLids', 'BlinkLids', 'BrowL', 'BrowR'):
                        mesh_at(path+'/Fry/Head/'+part)
        for state in ('SmileLids', 'BlinkLids'):
            mesh_at('Garden/Cub/Lineage/Fry/Head/' + state)
        for side in 'LR':
            for graft in (7, 8, 9):
                mesh_at(f'QuestGifts/Prize/Graft{graft}{side}')
        for kind in range(4):
            mesh_at(f'Garden/Cub/Lineage/Fry/Head/ShellPin/Pin{kind}')
        for prop in ('Bump', 'Heart'):
            mesh_at('QuestGifts/Pet/Cue/' + prop)
        child(child(root, 'Seed'), 'PeekTail')
        child(child(root, 'ReefTrial'), 'Seconds')
        print('Reunion: peek, second serving, smile, four pins, two responses, six trophy meshes.')
    if require_poke:
        head = root
        for name in ('Garden', 'Cub', 'Lineage', 'Fry', 'Head'):
            head = child(head, name)
        for side in 'LR':
            brow = child(head, 'Brow'+side)
            prim, = scene['meshes'][brow['mesh']]['primitives']
            if (scene['accessors'][prim['indices']]['count'] < 120
                    or 'POSITION' not in prim['attributes']):
                raise ValueError('Missing cheek reaction expression')
        print('Poke: both eyebrow meshes verified on nursery head.')
    quest = child(root, 'ReefTrial')
    row_count = 16 if any(nodes[i].get("name") == "Line14" for i in quest["children"]) else 14
    portal = child(quest, 'Portal')
    model(portal, 1280)
    model(child(portal, 'Fins'), 2072)
    model(child(portal, 'Orbit'), 1056)
    check_portal_collider(apk)
    materials = set()
    for i in range(row_count):
        label = child(quest, f'Line{i}')
        prim = model(label, 4, 'FryTrial')
        materials.add(prim['material'])
        a = scene['accessors'][prim['attributes']['TEXCOORD_0']]
        if a['type'] != 'VEC2' or a['componentType'] != 5126 or a['count'] != 4:
            raise ValueError(f'Invalid UVs for trial line {i}')
        view = scene['bufferViews'][a['bufferView']]
        offset = view.get('byteOffset', 0)+a.get('byteOffset', 0)
        uv = [struct.unpack_from('<ff', buf, offset+j*view.get('byteStride', 8)) for j in range(4)]
        if {(round(u*1024), round(v*2048)-128*i) for u, v in uv} != {
                (x, y) for x in (0, 1024) for y in (2, 126)}:
            raise ValueError(f'Wrong trial text cell {i}')
    material, = materials
    paint = scene['materials'][material]
    tex = paint['pbrMetallicRoughness']['baseColorTexture']['index']
    image = scene['images'][scene['textures'][tex]['source']]
    view = scene['bufferViews'][image['bufferView']]
    start = view.get('byteOffset', 0)
    # Pillow is also used by Tools/Trial.py. Only this optional gate needs it.
    from io import BytesIO
    from PIL import Image
    with Image.open(BytesIO(buf[start:start+view['byteLength']])) as atlas:
        if atlas.size != (1024, 2048) or paint.get('alphaMode') != 'BLEND':
            raise ValueError('Expected transparent FryTrial 1024x2048 atlas')
        captions = set()
        for i in range(row_count):
            tile = atlas.crop((150, i*128+24, 874, i*128+104)).convert('L')
            if sum(tile.histogram()[175:]) < 1200:
                raise ValueError(f'Empty trial caption {i}')
            captions.add(tile.tobytes())
        if len(captions) != row_count:
            raise ValueError('Duplicate trial captions')

    splash = child(root, 'FirstSplash')
    bed = child(splash, 'Bed')
    model(child(bed, 'Tidepool'), 4044)
    model(child(splash, 'Whack'), 5749)
    for i in range(2):
        model(child(splash, f'Spray{i}'), 5491)
    sea = child(child(root, 'Wilds'), 'Biome1')
    for name in ['Sand', 'Coral', 'Outcrops', 'BlueWater',
                 *(f'Shoal{i}' for i in range(3)), *(f'Bubbles{i}' for i in range(7))]:
        host = bed if name in ('Sand', 'Coral', 'Outcrops') else splash
        if child(host, name)['mesh'] != child(sea, name)['mesh']:
            raise ValueError(f'Opening missing shared lagoon mesh {name}')
    print(f'Quest: portal with enabled 78 mm sphere, {row_count} atlas lines, opening seabed, fluke and sprays checked.')


def check(apk, require_range=False, require_showcase=False, require_arrival=False, require_fry=False,
          require_quest=False, require_poke=False, require_reunion=False, require_school=False):
    scene, buf = read_scene(apk)
    require_reunion = require_reunion or require_school
    print(f'FirstLight: {len(buf):,} binary bytes, {len(scene["nodes"])} nodes, {len(scene["meshes"])} meshes.')
    if require_quest or require_poke or require_reunion:
        check_quest(scene, buf, apk, require_poke or require_reunion, require_reunion, require_school)
        require_fry = True
    if require_fry:
        check_fry(scene, buf)
        require_arrival=True
    if require_showcase or require_arrival:
        check_showcase(scene, buf, require_arrival)
        require_range = True
    nodes = scene['nodes']
    if require_range:
        def require(parent, label):
            children = [nodes[i] for i in parent['children'] if nodes[i].get('name') == label]
            if len(children) != 1:
                raise ValueError(f'Missing or duplicate {label}')
            return children[0]
        wild = next(n for n in nodes if n.get('name') == 'Wilds')
        grove, sea, sky = [require(wild, f'Biome{i}') for i in range(3)]
        for n in (grove, sky):
            for label in ('Landscape', 'Sky', 'Grove'):
                require(n, label)
        for label in ('Sand', 'BlueWater', 'Outcrops', 'Coral'):
            require(sea, label)
        for owner, name, amount in [(sea, 'Shoal', 5), (sea, 'Bubbles', 14),
                                    (wild, 'Hare', 3), (wild, 'Sprite', 7)]:
            for i in range(amount):
                require(owner, name+str(i))
        print('Three biomes with underwater meshes and wildlife present.')
    groups = {'Action0': (0, 60), 'Action1': (0, 60),
              'Answer0': (48, 60), 'Answer1': (48, 60),
              'Lesson': (72, 124), 'Selected': (0, 48),
              **{f'Metric{i}': (60, 72) for i in range(3)}}
    if any(node.get('name') == 'TideDesk' for node in nodes):
        outdoors = any(node.get('name') == 'Wilds' for node in nodes)
        bond=any(node.get('name') == 'Nuzzle' for node in nodes)
        if require_range and not bond:
            raise ValueError('Missing cub interaction')
        forms=any(node.get("name")=="Lineage" for node in nodes)
        if require_range and not forms:
            raise ValueError('Missing lineage parts')
        if forms and require_range:
            kits=[n for n in nodes if n.get("name")=="Lineage"]
            if len(kits)!=3:
                raise ValueError("Expected one nursery kit and two fighters")
            for kit in kits:
                for section,slots in [("Body",11),("Head",3),("Foot",8),("Fin",4),("Arm",6)]:
                    for i in range(slots):
                        require(kit,section+str(i))
        encore = any(node.get("name") == "Encore" for node in nodes)
        if encore and require_range:
            stage=require(require(wild,"Circus"),"Encore")
            for form in range(11):
                row=require(stage,f"Club{form}")
                for j in range(6):
                    require(row,f"Fan{j}")
            for j in range(3):
                require(stage,f"Pop{j}")
            gems=require(wild,"Strays")
            for j in range(9):
                require(gems,f"Trinket{j}")
            print("Eleven fan clubs, three comic bursts, nine roaming finds.")
        booth=any(node.get('name')=='Booth' for node in nodes)
        journal=any(node.get("name")=="Journal" for node in nodes)
        mixed=any(node.get("name")=="Graft1L" for node in nodes)
        if mixed and require_range:
            for kit in kits:
                for slot in range(1,10):
                    for side in ("L","R"):
                        require(kit,f"Graft{slot}{side}")
        warm=any(node.get('name')=='Homecoming' for node in nodes)
        fitting=any(node.get("name")=="Key60" for node in nodes)
        duo=any(node.get('name')=='Key62' for node in nodes)
        groups.update(TideDesk=(0, 63 if duo else 61 if fitting else 57 if booth else 49 if journal else 41 if warm else 39 if encore else 38 if forms else 30 if bond else 29 if outdoors else 24), Notes=(0, 110 if mixed else 99 if warm else 92 if encore else 89 if forms else 61 if bond else 53 if outdoors else 52 if any(node.get("name") == "Visitors" for node in nodes) else 20))
    if any(n.get("name")=="Dispatch" for n in nodes):
        voices = next(n for n in nodes if n.get("name") == "Dispatch")
        groups["Dispatch"]=(0,64 if len(voices["children"])>=64 else 32)
    count = 0
    for key, bounds in groups.items():
        parent = next(node for node in nodes if node.get('name') == key)
        labels = {nodes[j]['name']: nodes[j] for j in parent['children']}
        for num in range(*bounds):
            prefix = 'Key' if key == 'TideDesk' else 'Tag'
            node = labels[f'{prefix}{num}']
            primitive = scene['meshes'][node['mesh']]['primitives'][0]
            mat = scene['materials'][primitive['material']]['name']
            target = 'SkillType' if num < 60 else 'GrowthType'
            cell = num if num < 60 else num - 60
            accessor = scene['accessors'][primitive['attributes']['TEXCOORD_0']]
            view = scene['bufferViews'][accessor['bufferView']]
            offset = view.get('byteOffset', 0) + accessor.get('byteOffset', 0)
            if accessor['componentType'] != 5126 or accessor['count'] != 4:
                raise ValueError(f'{key} {num}: unexpected attribute')
            uv = [struct.unpack_from('<ff', buf, offset+i*view.get('byteStride', 8)) for i in range(4)]
            left, top = cell % 4 * 512, cell // 4 * 128 + 32
            width, height = 512, 64
            if key == 'Dispatch':
                target = 'Calls' if num < 32 else 'Chants'
                width,height = 1024,128
                left,top = ((num%32)//16)*1024,(num%16)*128
            if key in ('TideDesk', 'Notes'):
                target = 'Garden'
                width, height = (512 if key == 'TideDesk' else 1024), 128
                n = 2048 // width
                left, top = num % n * width, num // n * height + (768 if key == 'Notes' else 0)
                if key == 'Notes' and num >= 20:
                    target = 'Arrival'
                    left, top = (num-20) % n * width, (num-20) // n * height
            if key=="TideDesk" and num>=49:
                cell=num+10 if num>=61 else num-2 if num>=57 else num-49
                x,y=cell%4*512,cell//4*84
                corners={(round(u*2048)-x,round(v*2048)-y) for u,v in uv}
                if mat!='Bazaar' or corners!={(a,b) for a in (2,510) for b in (2,82)}:
                    raise ValueError(f'Bazaar label mismatch {num}')
                count+=1
                continue
            if key=="TideDesk" and num>=41:
                x,y=(num-41)%4*512,(num-41)//4*88
                corners={(round(u*2048)-x,round(v*2048)-y) for u,v in uv}
                if mat!='Journal' or corners!={(a,b) for a in (2,510) for b in (2,86)}:
                    raise ValueError(f'Journal label mismatch {num} {corners}')
                count+=1
                continue
            if key=="Notes" and num>=99:
                corners={(round(u*1024),round(v*2048)-(num-99)*128) for u,v in uv}
                if mat!='Mixed' or corners!={(x,y) for x in (2,1022) for y in (2,126)}:
                    raise ValueError(f'Hybrid label mismatch {num} {corners}')
                count+=1
                continue
            if (key=="Notes" and num>=92) or (key=="TideDesk" and num>=39):
                top=(num-91)*128 if key=="Notes" else 0
                left=(num-39)*512 if key=="TideDesk" else 0
                corners = {(round(u*1024)-left, round(v*1024)-top) for u,v in uv}
                if mat != 'Homecoming' or corners!={(x,y) for x in (2,width-2) for y in (2,126)}:
                    raise ValueError(f'Homecoming label mismatch {key} {num} {corners}')
                count+=1
                continue
            if (key=="Notes" and num>=89) or (key=="TideDesk" and num==38):
                top = (num - 88)*128 if key == 'Notes' else 0
                corners = {(round(u*1024), round(v*512)-top) for u,v in uv}
                if mat != 'Thunder' or corners != {(x,y) for x in (2,width-2) for y in (2,126)}:
                    raise ValueError(f'Encore label mismatch {key} {num} {corners}')
                count += 1
                continue
            if (key=="Notes" and num>=61) or (key=="TideDesk" and num>=30):
                top=0 if key=="TideDesk" else 256
                cell=num-(30 if key=="TideDesk" else 61)
                left=cell % (2048//width)*width
                top+=cell//(2048//width)*128
                corners={(round(u*2048)-left,round(v*2048)-top) for u,v in uv}
                if mat!='Era' or corners!={(x,y) for x in (2,width-2) for y in (2,height-2)}:
                    raise ValueError(f'Era label mismatch {key} {num} {corners}')
                count+=1
                continue
            if key == 'Notes' and 53 <= num < 61:
                corners = {(round(u*1024),round(v*1024)-(num-53)*128) for u,v in uv}
                if mat != 'Bond' or corners != {(x,y) for x in (1,1023) for y in (1,127)}:
                    raise ValueError(f'Bond label mismatch {num} {corners}')
                count += 1
                continue
            if (key == 'TideDesk' and num >= 24) or (key == 'Notes' and num == 52):
                target = 'Wild'
                left, top = ((num-24)%2*512, (num-24)//2*128) if key == 'TideDesk' else (0,384)
                corners = {(round(u*1024)-left, round(v*512)-top) for u,v in uv}
                if mat != target or corners != {(x,y) for x in (1,width-1) for y in (1,height-1)}:
                    raise ValueError(f'Wild label mismatch {key} {num} {corners}')
                count += 1
                continue
            corners = {(round(u*2048)-left, round(v*2048)-top) for u, v in uv}
            if mat != target or corners != {(x, y) for x in (2, width-2) for y in (2, height-2)}:
                raise ValueError(f'{key} {num}: unexpected texture {mat} or cell {corners}')
            count += 1
    print(f'Checked {count} spatial labels across {len(groups)} scene groups.')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('apk')
    parser.add_argument('--require-range',action='store_true')
    parser.add_argument('--require-showcase', action='store_true',
                        help='Require the competition build content and all range checks')
    parser.add_argument('--require-arrival', action='store_true',
                        help='Require the first meal rig and competition content')
    parser.add_argument('--require-fry', action='store_true', help='Require Meshy characters and arrival checks')
    parser.add_argument('--require-quest', action='store_true',
                        help='Require trial entrance, collider, intro and all fry checks (Pillow)')
    parser.add_argument('--require-poke', action='store_true',
                        help='Require nursery brow meshes plus all quest and fry checks')
    parser.add_argument('--require-reunion', action='store_true',
                        help='Also verify physical quest gifts, shell pins and expressions')
    parser.add_argument('--require-school', action='store_true',
                        help='Also require guiding fish, whale, result badges, retry prompts and joined sky')
    args = parser.parse_args()
    check(args.apk, args.require_range, args.require_showcase, args.require_arrival, args.require_fry,
          args.require_quest, args.require_poke, args.require_reunion, args.require_school)
