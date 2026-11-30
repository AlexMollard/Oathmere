"""Copy reviewed icon art without making ordinary imports depend on Blender."""
from pathlib import Path
import hashlib
import json

CACHE=Path(__file__).resolve().parent/'art/ui-item-icons'

def copy_reviewed_item_icon(name,destination,cache=CACHE):
 cache=Path(cache);manifest=json.loads((cache/'provenance.json').read_text())
 entry=next((e for e in manifest['outputs'] if e['name']==name),None)
 if entry is None or entry['path']!=name+'.png':raise ValueError('No reviewed item icon: '+name)
 data=(cache/entry['path']).read_bytes()
 if hashlib.sha256(data).hexdigest()!=entry['sha256']:raise ValueError('Reviewed item icon hash mismatch: '+name)
 destination=Path(destination);destination.parent.mkdir(parents=True,exist_ok=True);destination.write_bytes(data)
