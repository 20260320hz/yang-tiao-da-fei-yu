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


def check(apk):
    scene, buf = read_scene(apk)
    nodes = scene['nodes']
    groups = {'Action0': (0, 60), 'Action1': (0, 60),
              'Answer0': (48, 60), 'Answer1': (48, 60),
              'Lesson': (72, 124), 'Selected': (0, 48),
              **{f'Metric{i}': (60, 72) for i in range(3)}}
    if any(node.get('name') == 'TideDesk' for node in nodes):
        groups.update(TideDesk=(0, 24), Notes=(0, 52 if any(node.get("name") == "Visitors" for node in nodes) else 20))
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
            if key in ('TideDesk', 'Notes'):
                target = 'Garden'
                width, height = (512 if key == 'TideDesk' else 1024), 128
                n = 2048 // width
                left, top = num % n * width, num // n * height + (768 if key == 'Notes' else 0)
                if key == 'Notes' and num >= 20:
                    target = 'Arrival'
                    left, top = (num-20) % n * width, (num-20) // n * height
            corners = {(round(u*2048)-left, round(v*2048)-top) for u, v in uv}
            if mat != target or corners != {(x, y) for x in (2, width-2) for y in (2, height-2)}:
                raise ValueError(f'{key} {num}: unexpected texture {mat} or cell {corners}')
            count += 1
    print(f'Checked {count} spatial labels across {len(groups)} scene groups.')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('apk')
    check(parser.parse_args().apk)
