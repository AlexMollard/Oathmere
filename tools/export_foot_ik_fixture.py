"""Export independent authored FK and actual shoe geometry for the engine IK oracle.

Run dotnet test with AETHER_FOOT_IK_FIXTURE pointing to the resulting JSON. No
game/engine state is changed; the source glTF, binary and manifest are hashed.
"""
import argparse
import hashlib
import json
from pathlib import Path

import numpy as np
import import_modular_characters as m


def export_fixture(project_root: Path, output: Path):
    folder = project_root / 'game/assets/vendor/quaternius'
    asset = m.Asset.load(folder / 'OathmereAdultModular.gltf')
    manifest = json.loads((folder / 'import-manifest.json').read_text())
    document = asset.doc
    names = [node.get('name', '') for node in document['nodes']]
    skin = document['skins'][0]
    parts = {part['name']: part for part in manifest['parts']}
    worlds, parents = m.worlds(document)
    sources = {name: hashlib.sha256((folder / name).read_bytes()).hexdigest() for name in
               ['OathmereAdultModular.gltf', 'OathmereAdultModular.bin', 'import-manifest.json']}
    fixture = {'sourceHash': sources['OathmereAdultModular.gltf'], 'sources': sources,
               'names': names, 'parents': parents, 'skinJoints': skin['joints'],
               'inverseBind': asset.read(skin['inverseBindMatrices']),
               'scale': manifest['prefabScale'], 'samples': [], 'motion': [], 'feet': []}
    for part_name in ['MalePeasantFeet', 'FemalePeasantFeet', 'MaleRangerFeetBoots', 'FemaleRangerFeet']:
        body_type = 1 if part_name.startswith('Female') else 0
        outfit = 'Ranger' if 'Ranger' in part_name else 'Peasant'
        profile = next(p for p in manifest['footContacts'] if p['bodyType'] == body_type and p['outfit'] == outfit)
        primitive = document['meshes'][0]['primitives'][parts[part_name]['index']]
        positions = np.asarray(asset.read(primitive['attributes']['POSITION']))
        joints = np.asarray(asset.read(primitive['attributes']['JOINTS_0']))
        weights = np.asarray(asset.read(primitive['attributes']['WEIGHTS_0']))
        selected = []
        for side, ankle in [(1, 'foot_l'), (-1, 'foot_r')]:
            subset = np.where(positions[:, 0] * side > 0)[0]
            minimum = positions[subset, 1].min()
            subset = subset[positions[subset, 1] < minimum + .025]
            # The oracle skins every distinct low vertex, independently of the runtime hull.
            distinct = {}
            for index in subset:
                key = tuple(np.round(positions[index], 7)) + tuple(joints[index]) + tuple(np.round(weights[index], 7))
                distinct.setdefault(key, int(index))
            indices = list(distinct.values())
            selected.extend(indices)
        fixture['feet'].append({'body': part_name, 'profile': profile, 'positions': positions[selected].tolist(),
                                'joints': joints[selected].tolist(), 'weights': weights[selected].tolist()})
    for clip in document['animations']:
        if clip['name'] not in ['Idle', 'Walk', 'Run', 'Chop', 'Mine', 'Attack']:
            continue
        duration = max(asset.read(sampler['input'])[-1][0] for sampler in clip['samplers'])
        for fraction in np.linspace(0, .999, 12):
            time = float(fraction) * duration
            pose = m.sample(asset, clip, time)
            fixture['samples'].append({'clip': clip['name'], 'time': time,
                                      'pose': [m.flat(pose.get(name, np.eye(4))) for name in names]})
        if clip['name'] in ['Idle', 'Walk', 'Run']:
            for frame in range(int(duration * 60)):
                time = frame / 60
                pose = m.sample(asset, clip, time)
                fixture['motion'].append({'clip': clip['name'], 'time': time,
                                          'pose': [m.flat(pose.get(name, np.eye(4))) for name in names]})
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_text(json.dumps(fixture, separators=(',', ':')))
    return fixture


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--output', type=Path, required=True)
    args = parser.parse_args()
    result = export_fixture(Path(__file__).resolve().parents[1], args.output)
    print(json.dumps({'output': str(args.output.resolve()), 'samples': len(result['samples']),
                      'footwear': [part['body'] for part in result['feet']], 'sources': result['sources']}))
