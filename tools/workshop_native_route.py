"""Ordinary Vulkan workshop qualification; no profile or scene-state injection."""
if __package__:
    from .adventure_native_route import adventure_actions
    from .station_recipe_native_ui import start_recipe
else:
    from adventure_native_route import adventure_actions
    from station_recipe_native_ui import start_recipe


def capture_settled_work(api,result):
    state=api['state'];before=state();cycle=before['ServerTick']-before['ActionProgressTicks']
    filename=(api['args'].report_dir/'native-workshop-settled-smelt.png').resolve()
    receipt={'label':'settled-smelt','path':str(filename),'before':before,'cycleStartTick':cycle,'captureSource':dict(result['captureSource']),'visualReview':'pending'}
    result['captures'].append(receipt)
    def active(sample):
        assert sample['CurrentAction']=='interact' and sample['ActionTarget']==601 and sample['ActionPhase']=='active','Actual furnace work must remain active'
        assert sample['ActionProgressTicks']>=8 and sample['ServerTick']-sample['ActionProgressTicks']==cycle,'Same settled work cycle required'
        assert sample['InsideHouseId']==303 and sample['AnimationPose']=='Work' and sample['AnimationClip']==7 and sample['AnimationClipCount']>=10
        assert ((sample['PlayerX']-before['PlayerX'])**2+(sample['PlayerZ']-before['PlayerZ'])**2)**.5<.03,'Stationary work image required'
    active(before);assert before['ActionTotalTicks']-before['ActionProgressTicks']>=8,'Current work capture window required'
    api['call']('render.capture_texture',{'name':result['captureSource']['textureName'],'path':str(filename)});after=state();receipt['after']=after;active(after)
    assert after['AnimationTransitions']==before['AnimationTransitions'] and abs(after['AnimationTime']-before['AnimationTime'])>.01,'Real Work clip clock must advance without a transition'
    api['record']('workshop-settled-smelt',after);return receipt


def opposite_orbit(api):
    state=api['state'];start=state();receipt={'before':start,'gestures':[]}
    for _ in range(24):
        current=state();arc=(current['CameraYaw']-start['CameraYaw'])%360
        if 170<=arc<=190:
            assert current['CommandSequence']==start['CommandSequence'],'Camera orbit must not send gameplay commands'
            receipt['after']=current;return receipt
        direction='right' if arc<170 else 'left';remaining=180-arc if arc<170 else arc-180
        duration=max(.03,min(.15,remaining/180))
        api['key'](direction,duration);after=state();receipt['gestures'].append({'direction':direction,'seconds':duration,'before':current,'after':after})
        assert after['CommandSequence']==start['CommandSequence'],'Camera gesture must remain ordinary camera input'
    raise AssertionError(('No bounded observed opposite orbit',receipt))


def lower_wall_point(house,camera_position):
    assert house['id']==303 and camera_position[0]>house['maxX'],'Opposite view must face the retained east lower wall'
    return (house['maxX'],.3,(house['minZ']+house['maxZ'])/2)


def qualify(api):
    state,wait,click,walk_near,key,record,call,pixel=(api[name] for name in ('state','wait','click','walk_near','key','record','call','pixel'))
    world=api['world'];house=next(value for value in world['buildings'] if value['id']==303);furnace=next(value for value in world['stations'] if value['id']==601)
    assert house['enterable'] and house['facing']=='west' and furnace['name']=='Village furnace'
    result={'status':'failed','scope':'Ordinary Vulkan gather, repair, workshop303 entry, smelt, orbit and exterior return','visualReview':'pending','captures':[]}
    api['report']['workshop']=result;stop,station,gather=adventure_actions(api)
    def photo(label,inside):
        before=state();assert (before['InsideHouseId']==303)==inside,before
        assert before['HiddenRoofCount']>0 if inside else before['HiddenRoofCount']==0
        filename=(api['args'].report_dir/('native-workshop-'+label+'.png')).resolve()
        call('render.capture_texture',{'name':result['captureSource']['textureName'],'path':str(filename)});after=state();assert (after['InsideHouseId']==303)==inside,after
        assert after['HiddenRoofCount']>0 if inside else after['HiddenRoofCount']==0
        result['captures'].append({'label':label,'path':str(filename),'before':before,'after':after,'captureSource':dict(result['captureSource']),'visualReview':'pending'})
        record('workshop-'+label,after)
    try:
        texture=next((value for value in call('render.textures')['textures'] if value['name']=='PostProcess.FinalColor'),None)
        assert texture and texture['width']>0 and texture['height']>0,'Registered game-only final color texture required'
        result['captureSource']={'method':'render.capture_texture','textureName':'PostProcess.FinalColor','extent':[texture['width'],texture['height']],'format':texture['format']}
        key('home',.1)
        initial=state();assert initial['PartyMemberCount']==0 and not initial['PartyRosterOpen'],'Fresh empty-party view required'
        pixel([initial['PartyToggleX'],initial['PartyToggleY']]);opened=wait(lambda s:s['PartyRosterOpen'])
        assert 'PARTY 0/4' in opened['PartySummary'] and 'Right-click player: Invite' in opened['PartySummary'];photo('empty-party',False)
        pixel([initial['PartyToggleX'],initial['PartyToggleY']]);wait(lambda s:not s['PartyRosterOpen'])
        pixel([initial['PartyToggleX'],initial['PartyToggleY']]);wait(lambda s:s['PartyRosterOpen']);key('escape',.1);closed=wait(lambda s:not s['PartyRosterOpen'])
        assert closed['CommandSequence']==initial['CommandSequence'],'Party help open/close must not send gameplay commands';result['partyHelp']={'before':initial,'opened':opened,'closed':closed}
        if state()['AdventureStage']==0:
            gather('tree','Logs',5);walk_near((world['guide']['x'],1,world['guide']['z']));click((world['guide']['x'],1,world['guide']['z']));wait(lambda s:s['AdventureStage']==1)
        assert state()['AdventureStage']==1
        key('escape',.1);key('escape',.1);gather('tree','Logs',1);gather('ore','Ore',2);stop()
        door=(house['minX']-1.25,0,(house['minZ']+house['maxZ'])/2)
        walk_near(door,.5);photo('exterior-before',False)
        walk_near((furnace['x'],0,furnace['z']),1.6);wait(lambda s:s['CurrentAction']=='idle' and s['InsideHouseId']==303);photo('interior-default',True)
        before=state();recipe=next(value for value in world['recipes'] if value['target']==601 and value['command']=='interact');start_recipe(api,601,recipe['id'])
        wait(lambda s:s['CurrentAction']=='interact' and s['ActionTarget']==601 and s['ActionPhase']=='active' and s['ActionProgressTicks']>=8)
        capture_settled_work(api,result)
        after=wait(lambda s:s['CopperBars']==before['CopperBars']+1)
        assert (after['Logs'],after['Ore'],after['Experience'],after['Coins'])==(before['Logs']-1,before['Ore']-2,before['Experience']+20,before['Coins'])
        result['smelt']={'before':before,'after':after};stop()
        result['opposite']=opposite_orbit(api);photo('interior-opposite',True)
        start=state();camera=call('camera.info');point=lower_wall_point(house,camera['position']);result['lowerWall']={'point':point,'camera':camera,'before':start}
        click(point,'right');menu=wait(lambda s:s['ContextOpen']);result['lowerWall']['menu']=menu
        assert menu['ContextTitle']==house['name'] and 'Examine' in menu['ContextActions'],'Actual surviving lower wall retains house Examine';photo('lower-wall-examine-menu',True)
        api['menu_action']('Examine');wait(lambda s:not s['ContextOpen']);assert state()['CommandSequence']==start['CommandSequence'];result['lowerWall']['after']=state()
        walk_near(door,.5);wait(lambda s:s['CurrentAction']=='idle' and s['InsideHouseId']==0);photo('exterior-restored',False)
        result['status']='passed';return result
    except Exception as error:
        result['error']=str(error);raise
    finally:
        if state()['CurrentAction']!='idle':stop()
