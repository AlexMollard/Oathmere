"""Full adventure driven through the qualifier's ordinary input helpers."""
import time
if __package__:
    from .station_recipe_native_ui import start_recipe
else:
    from station_recipe_native_ui import start_recipe


def capture_animation_pair(api, pose, label, action, target_id=None, timeout=6, moving=False):
    """Observe the existing public animator clock without extending/replaying work."""
    deadline=time.monotonic()+timeout
    # The reviewed modular import manifest publishes this canonical clip order.
    expected_clip=('Idle','Walk','Run','Chop','Mine','Attack','Hit','Work','Hammer','Death').index(pose)
    first=None
    keys=('AnimationPose','AnimationClip','AnimationClipCount','AnimationTime','AnimationTransitions',
          'AnimationModelId','CurrentAction','ActionPhase','ActionTarget','ActionProgressTicks','ActionTotalTicks',
          'PlayerX','PlayerZ','ServerTick')
    while time.monotonic()<deadline:
        current=api['state']()
        valid=(current.get('AnimationPose')==pose and current.get('AnimationClipCount',0)>=10
               and current.get('AnimationClip',-1)==expected_clip and current.get('AnimationTime',-1)>=0
               and current.get('CurrentAction')==action
               and (moving or current.get('ActionPhase')=='active')
               and (target_id is None or current.get('ActionTarget')==target_id))
        if valid:
            if first is not None and current['AnimationTransitions']==first['AnimationTransitions']:
                displacement=((current['PlayerX']-first['PlayerX'])**2+(current['PlayerZ']-first['PlayerZ'])**2)**.5
                if abs(current['AnimationTime']-first['AnimationTime'])>.01 and (displacement>=.01 if moving else displacement<.04):
                    evidence={'label':label,'pose':pose,'first':first,'second':{key:current.get(key) for key in keys},'moving':moving}
                    api.get('report',{}).setdefault('adventureAnimation',[]).append(evidence)
                    api['record']('adventure-animation-'+label,current)
                    if 'call' in api and 'args' in api:
                        api['call']('viewport.screenshot',{'path':str(api['args'].report_dir/('native-adventure-animation-'+label+'.png'))})
                    return evidence
            first={key:current.get(key) for key in keys}
        else:
            first=None
        time.sleep(.08)
    raise AssertionError(('No bounded actual animation pair',pose,label,api['state']()))


def adventure_actions(api):
    state, wait, click, pixel, walk_near, equip, item_pixel, record = (
        api[name] for name in ('state','wait','click','pixel','walk_near','equip','item_pixel','record'))
    world=api['world']
    sampled=set()
    def target(value,height=.7):return (value['x'],height,value['z'])
    def stop():
        current=state()
        pixel([current['StopActionX'],current['StopActionY']])
        wait(lambda s:s['CurrentAction']=='idle')
    def station(id,changed):
        value=next(x for x in world['stations'] if x['id']==id)
        walk_near(target(value))
        if id in (601,602):
            recipe=next(r for r in world['recipes'] if r['target']==id and r['command']=='interact')
            start_recipe(api,id,recipe['id'])
        else:
            click(target(value))
        if id in (601,602) and id not in sampled:
            capture_animation_pair(api,'Work' if id==601 else 'Hammer','smelt' if id==601 else 'anvil','interact',id)
            sampled.add(id)
        wait(changed)
    def gather(kind,field,quantity):
        if state()[field]>=quantity:return
        equip('bronze_axe' if kind=='tree' else 'bronze_pickaxe')
        resource=next(r for r in world['resources'] if r['kind']==kind)
        walk_near(target(resource,1.5 if kind=='tree' else .5))
        deadline=time.monotonic()+100
        while state()[field]<quantity:
            assert time.monotonic()<deadline,('Gather quota',field,quantity,state())
            if state()['CurrentAction']=='idle':
                before=state()[field];click(target(resource,1.5 if kind=='tree' else .5),'right')
                menu=wait(lambda s:s['ContextOpen']);label='Chop' if kind=='tree' else 'Mine'
                if label not in menu['ContextActions'].split(' | '):
                    api['key']('escape',.1);time.sleep(.3);continue
                api['menu_action'](label)
                observed=wait(lambda s:s[field]>before or s['CurrentAction']=='gather' and s['ActionTarget']==resource['id'] and s['ActionPhase']=='active')
                if kind not in sampled and observed['CurrentAction']=='gather' and observed['ActionPhase']=='active':
                    capture_animation_pair(api,'Chop' if kind=='tree' else 'Mine',kind,'gather',resource['id'])
                    sampled.add(kind)
            time.sleep(.3)
        stop()
    return stop,station,gather


def qualify(api):
    state,wait,click,pixel,walk_near,equip,item_pixel,record=(api[name] for name in ('state','wait','click','pixel','walk_near','equip','item_pixel','record'))
    world=api['world'];stop,station,gather=adventure_actions(api)
    def target(value,height=.7):return (value['x'],height,value['z'])
    if state()['AdventureStage']==0:
        gather('tree','Logs',5)
        walk_near(target(world['guide'],1));click(target(world['guide'],1))
        wait(lambda s:s['AdventureStage']==1)
        record('adventure-repaired-village',state())
    assert state()['AdventureStage']==1,('New profile must have completed only legacy repair task',state())
    gather('tree','Logs',2)
    gather('ore','Ore',4)
    for n in (1,2):station(601,lambda s,n=n:s['CopperBars']>=n)
    station(602,lambda s:s['CopperSwords']>=1)
    record('adventure-crafted-copper-sword',state())
    walk_near(target(world['guide'],1));click(target(world['guide'],1))
    wait(lambda s:s['AdventureStage']==2)
    loaves=1+max(0,(90-state()['Health']+24)//25)
    for n in range(1,loaves+1):station(603,lambda s,n=n:s['Bread']>=n)
    while state()['Health']<90:
        before=state();pixel(item_pixel('bread'))
        wait(lambda s:s['Bread']==before['Bread']-1);time.sleep(1.1)
    equip('copper_sword')
    warden=world['warden']
    walk_near(target(warden,1));click(target(warden,1))
    wait(lambda s:s['Health']<=75 and s['AdventureStage']==2 and s['CurrentAction']=='attack'
         and abs(s['PlayerX']-warden['x'])<1.7 and abs(s['PlayerZ']-warden['z'])<1.7)
    before=state();pixel(item_pixel('bread'))
    after=wait(lambda s:s['Bread']==before['Bread']-1)
    assert after['Health']>before['Health'],('Food did not heal during combat',before,after)
    record('adventure-ate-in-combat',after)
    wait(lambda s:s['AdventureStage']==3,timeout=60)
    record('adventure-warden-defeated',state())
    walk_near(target(world['guide'],1));click(target(world['guide'],1))
    completed=wait(lambda s:s['AdventureStage']==4)
    record('adventure-story-complete',completed)
    time.sleep(1.2);click(target(world['guide'],1));time.sleep(1.5)
    assert state()['Coins']==completed['Coins'] and state()['Experience']==completed['Experience'],'Guide paid twice'
    gather('tree','Logs',3);gather('ore','Ore',2)
    before=state()
    station(604,lambda s:s['ContractsCompleted']==before['ContractsCompleted']+1)
    after=state()
    assert after['Logs']==before['Logs']-3 and after['Ore']==before['Ore']-2
    assert after['Coins']==before['Coins']+10 and after['Experience']==before['Experience']+40
    record('adventure-repeatable-contract',after)
    player=after['PlayerId']
    pixel([after['DisconnectX'],after['DisconnectY']]);wait(lambda s:not s['Connected'])
    pixel([after['ReconnectX'],after['ReconnectY']])
    restored=wait(lambda s:s['Connected'] and s['AdventureStage']==4)
    assert restored['PlayerId']==player and restored['ContractsCompleted']==after['ContractsCompleted'] and restored['Coins']==after['Coins']
    record('adventure-reconnect-preserved',restored)
