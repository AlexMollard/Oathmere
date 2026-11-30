import test from 'node:test';
import assert from 'node:assert/strict';
import {availableHarvestResource} from '../adventure_browser_route.mjs';

test('timed-motion preparation chooses a received healthy node instead of the final instant charge',()=>{
 const world={resources:[{id:1,kind:'tree'},{id:2,kind:'tree'},{id:3,kind:'ore'}]},state={resources:[{id:1,available:true,remaining:1},{id:2,available:true,remaining:5},{id:3,available:true,remaining:5}]};
 assert.equal(availableHarvestResource(world,state,'tree',2).id,2);
 assert.equal(availableHarvestResource(world,state,'tree',1).id,1);
 state.resources[1].available=false;assert.equal(availableHarvestResource(world,state,'tree',2),undefined);
 assert.equal(availableHarvestResource(world,{resources:[]},'tree',1),undefined,'Never assume an unseen resource has charges');
 assert.equal(availableHarvestResource(world,state,'ore',2).id,3);
});
