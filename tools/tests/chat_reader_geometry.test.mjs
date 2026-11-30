import test from 'node:test';
import assert from 'node:assert/strict';
import {prepareHudGeometry,hudGeometry} from '../hud_geometry.mjs';

prepareHudGeometry();
const overlap=(a,b)=>a[0]<b[0]+b[2]&&b[0]<a[0]+a[2]&&a[1]<b[1]+b[3]&&b[1]<a[1]+a[3];

test('compiled chat reader exposes independent physical input targets at both densities',()=>{
 for(const css of [{w:1280,h:720},{w:834,h:469},{w:640,h:360}])for(const density of [1,2]){
  const layout=hudGeometry({w:css.w*density,h:css.h*density,displayScale:density},'reference');
  const full=layout.chatLayout(true),reading=layout.chatLayout(true,true),normal=layout.chatLayout(false);
  assert.ok(full.older?.[2]>0&&full.newer?.[2]>0,'Expanded chat has actual authored page controls');
  assert.ok(reading.latest?.[2]>0,'Scrolled chat exposes its separate Latest target');
  assert.equal(full.latest[2],0,'Latest is absent while following new messages');
  assert.equal(normal.older[2],0,'Default chat keeps its full log width');
  assert.ok(reading.input[2]<full.input[2],'Latest has its own footer space');
  assert.deepEqual(reading.log,full.log,'Unread changes do not reflow anchored history');
  assert.deepEqual(reading.expandCenter,full.expandCenter,'More/Less stays a stable, distinct target');
  for(const rect of [reading.older,reading.newer,reading.latest]){
   assert.ok(rect[0]>=reading.panel[0]&&rect[1]>=reading.panel[1]);
   assert.ok(rect[0]+rect[2]<=reading.panel[0]+reading.panel[2]+.01&&rect[1]+rect[3]<=reading.panel[1]+reading.panel[3]+.01);
   assert.equal(overlap(rect,reading.log),false,'History text never renders beneath a reader action');
   assert.equal(overlap(rect,reading.input),false,'Reader actions never cover the draft');
  }
  assert.equal(overlap(reading.latest,reading.expand),false,'Latest and size change remain separate actions');
 }
});
