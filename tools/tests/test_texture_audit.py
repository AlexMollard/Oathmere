import json
import tempfile
import unittest
from pathlib import Path
from PIL import Image
from tools.audit_textures import audit,family,mip_bytes


class TextureAuditTests(unittest.TestCase):
 def test_curated_woodland_has_its_own_environment_family(self):
  self.assertEqual(family('assets/vendor/quaternius_nature/textures/bark.png'),'environment-quaternius')
 def setUp(self):
  self.temporary=tempfile.TemporaryDirectory();self.addCleanup(self.temporary.cleanup)
  self.project=Path(self.temporary.name)/'game';self.assets=self.project/'assets';self.assets.mkdir(parents=True)
 def image(self,name,size=(8,4),mode='RGBA'):
  path=self.assets/name;path.parent.mkdir(parents=True,exist_ok=True);Image.new(mode,size).save(path);return path
 def gltf(self,document):
  path=self.assets/'models/model.gltf';path.parent.mkdir(parents=True,exist_ok=True);path.write_text(json.dumps(document));return path
 def test_dimensions_family_and_reproducible_budget(self):
  self.image('ui/items/axe.png');self.image('vendor/polyhaven/dirt.jpg',(3,5),'RGB');self.image('.aether/cache.png')
  first=audit(self.project);self.assertEqual(first,audit(self.project));self.assertEqual(first['totals']['images'],2)
  icon=next(i for i in first['images'] if i['family']=='item-icons');self.assertEqual((icon['width'],icon['height'],icon['mode']),(8,4,'RGBA'));self.assertEqual(icon['decodedRgba8Bytes'],128);self.assertEqual(icon['referenceStatus'],'unreferenced')
  self.assertEqual(mip_bytes(3,5),(15+2+1)*4);self.assertEqual(family('assets/vendor/quaternius/test.png'),'characters-quaternius')
 def test_gltf_classifies_normal_separately_from_albedo_and_unknown(self):
  for name in ['color','normal','unbound']:self.image(name+'.png')
  self.gltf({'images':[{'uri':'../'+name+'.png'} for name in ['color','normal','unbound']],
             'textures':[{'source':0},{'source':1}],'materials':[{'pbrMetallicRoughness':{'baseColorTexture':{'index':0}},'normalTexture':{'index':1}}]})
  report=audit(self.project);self.assertEqual(report['status'],'passed');roles={i['path']:i['roles'] for i in report['images']}
  self.assertEqual(roles['assets/color.png'],['albedo']);self.assertEqual(roles['assets/normal.png'],['normal']);self.assertEqual(roles['assets/unbound.png'],['unknown'])
  self.assertIn('not observed',report['scope'])
 def test_missing_and_outside_asset_references_are_errors(self):
  self.gltf({'images':[{'uri':'../missing.png'},{'uri':'../../../escape.png'}]})
  report=audit(self.project);self.assertEqual(report['status'],'failed');self.assertEqual({r['status'] for r in report['references']},{'missing','outside-root'})
 def test_scene_catalog_hud_and_avatar_colorway_references(self):
  image=self.image('vendor/quaternius/palette.png');uri='project://assets/vendor/quaternius/palette.png'
  scene=self.project/'scenes/village.scene.toml';scene.parent.mkdir();scene.write_text('[[entities]]\n[entities.material]\nalbedo="'+uri+'"\n')
  catalog=self.assets/'world/world.json';catalog.parent.mkdir();catalog.write_text(json.dumps({'items':[{'id':'axe','icon':uri}]}))
  script=self.project/'scripts/OathmereHudTheme.cs';script.parent.mkdir();script.write_text('Ui.SetImageTexture(body,"'+uri+'");')
  manifest=image.parent/'import-manifest.json';manifest.write_text(json.dumps({'colorways':{'Peasant':['palette.png']}}))
  report=audit(self.project);self.assertEqual(report['status'],'passed');self.assertEqual({r['evidence'] for r in report['references']},{'scene-prefab-material','item-catalog','hud-skin-literal','avatar-manifest-colorway'})
  self.assertEqual(report['images'][0]['referenceCount'],4)


if __name__=='__main__':unittest.main()
