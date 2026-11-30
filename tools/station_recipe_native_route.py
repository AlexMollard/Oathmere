"""Earn and use a newly unlocked recipe through ordinary Vulkan client input."""
if __package__:
    from .adventure_native_route import adventure_actions
    from .station_recipe_native_ui import start_recipe,select_recipe
else:
    from adventure_native_route import adventure_actions
    from station_recipe_native_ui import start_recipe,select_recipe


def select_walk_here(api):
    current=api['state']()
    assert current['ContextOpen'],'Walk selection requires an open context menu'
    index=current['ContextActions'].split(' | ').index('Walk here')
    # Native control exposes Home/arrows; End is only available to real OS input.
    api['key']('home',.1)
    for _ in range(index):api['key']('down',.1)
    return api['wait'](lambda s:s['ContextKeyboard'] and s['ContextSelectedIndex']==index and s['ContextActions'].split(' | ')[index]=='Walk here')


def qualify(api):
    state,wait,click,pixel,walk,key,call=(api[name] for name in ('state','wait','click','pixel','walk_near','key','call'))
    world=api['world'];result={'status':'failed','visualReview':'pending','captures':[],'inspections':[]}
    api['report']['stationRecipes']=result
    stop,_,gather=adventure_actions(api)
    resize=api['resize_game'] if getattr(api['args'],'resize_script',None) else None
    anvil=next(value for value in world['stations'] if value['id']==602)
    def photo(label):
        before=state();filename=(api['args'].report_dir/('native-recipes-'+label+'.png')).resolve()
        call('render.capture_texture',{'name':'PostProcess.FinalColor','path':str(filename)})
        after=state();assert after['CommandSequence']==before['CommandSequence']
        result['captures'].append({'label':label,'path':str(filename),'before':before,'after':after,'captureSource':'PostProcess.FinalColor','visualReview':'pending'})
    def inspect(recipe_id,label,unavailable=False,size=None):
        initial=state();click((anvil['x'],.7,anvil['z']))
        opened=wait(lambda s:s['RecipeOpen'] and s['RecipeStation']==602)
        assert opened['CommandSequence']==initial['CommandSequence'],'Opening recipes sends no command'
        if size:
            result.setdefault('resizes',[]).append(resize(*size));opened=state()
            if opened['CompactHud'] and opened['RecipeDetail']:
                pixel([opened['RecipeBackX'],opened['RecipeBackY']]);opened=wait(lambda s:not s['RecipeDetail'])
            if opened['CompactHud']:photo(label+'-list')
        selected=select_recipe(api,602,recipe_id)
        assert selected['CommandSequence']==initial['CommandSequence'];photo(label)
        for page in range(1,selected['RecipePages']):
            current=state();pixel([current['RecipeNextX'],current['RecipeNextY']]);wait(lambda s:s['RecipePage']==page);photo(label+'-page-'+str(page+1))
        if unavailable:
            pixel([selected['RecipeCraftX'],selected['RecipeCraftY']])
            assert state()['CommandSequence']==initial['CommandSequence'],'Unavailable recipe must remain local'
        current=state();pixel([current['RecipeCloseX'],current['RecipeCloseY']]);closed=wait(lambda s:not s['RecipeOpen'])
        assert closed['CommandSequence']==initial['CommandSequence'],'Recipe Close sends no Stop'
        result['inspections'].append({'recipe':recipe_id,'before':initial,'selected':selected,'after':closed})
        if size:result.setdefault('resizes',[]).append(resize(1280,720))
    def craft(target,recipe_id,done):
        station=next(value for value in world['stations'] if value['id']==target)
        walk((station['x'],0,station['z']),1.4);start_recipe(api,target,recipe_id)
        wait(done);stop()
    def probe(target,point,label,outside=False):
        station=next(value for value in world['stations'] if value['id']==target);walk((station['x'],0,station['z']),1.4)
        before=state();click(point,'right' if outside else 'left')
        if outside:
            opened=wait(lambda s:s['ContextOpen']);assert opened['ContextTitle']!=station['name'],'Outside-model ray must retain ordinary scenery identity'
            assert not any(label.startswith(('Smelt','Forge')) for label in opened['ContextActions'].split(' | ')),'Outside-model ray cannot borrow station actions'
            photo(label);key('escape',.1);wait(lambda s:not s['ContextOpen'])
        else:
            opened=wait(lambda s:s['RecipeOpen'] and s['RecipeStation']==target);photo(label)
            pixel([opened['RecipeCloseX'],opened['RecipeCloseY']]);wait(lambda s:not s['RecipeOpen'])
        assert state()['CommandSequence']==before['CommandSequence'],'Edge inspection and outside-model menu send no gameplay command'
        result.setdefault('stationProbes',[]).append({'target':target,'point':point,'outside':outside,'before':before,'opened':opened,'after':state()})
    try:
        assert state()['AdventureStage']==0,'Native recipes require a fresh ordinary profile'
        if resize:result.setdefault('resizes',[]).append(resize(1280,720))
        key('escape',.1);key('escape',.1)
        probe(602,(12.14,.85,-4.76),'anvil-visible-bench-edge');probe(602,(10.8,2.8,-4.5),'anvil-outside-model',True)
        probe(601,(12.40,.65,-4.93),'furnace-visible-jamb-edge');probe(601,(13,3.2,-4.5),'furnace-outside-model',True)
        walk((anvil['x'],0,anvil['z']),1.4)
        before=state();click((anvil['x'],.7,anvil['z']),'right');wait(lambda s:s['ContextOpen'])
        key('home',.1);highlight=wait(lambda s:s['ContextKeyboard'] and s['ContextSelectedIndex']==0)
        assert highlight['ContextPreview'],'Selected station quick action has its authored visible hint';photo('keyboard-station-hint')
        key('escape',.1);wait(lambda s:not s['ContextOpen'])
        current=state();click((current['PlayerX'],0,current['PlayerZ']),'right');wait(lambda s:s['ContextOpen'])
        menu=select_walk_here(api)
        assert menu['CommandSequence']==before['CommandSequence'];photo('keyboard-walk-here')
        key('enter',.1);moved=wait(lambda s:s['CommandSequence']==before['CommandSequence']+1 and not s['ContextOpen'])
        wait(lambda s:s['CurrentAction']=='idle');result['keyboardNavigation']={'before':before,'hint':highlight,'selected':menu,'after':moved}
        inspect('tempered_sword','locked-tempered',True);inspect('warden_blade','locked-warden',True)
        if resize:
            inspect('warden_blade','locked-compact',True,(834,469));inspect('tempered_sword','locked-tiny',True,(416,234))
        gather('tree','Logs',5);guide=world['guide'];walk((guide['x'],1,guide['z']));click((guide['x'],1,guide['z']));wait(lambda s:s['AdventureStage']==1)
        gather('tree','Logs',4);gather('ore','Ore',8)
        for n in range(1,5):craft(601,'copper_bar',lambda s,n=n:s['CopperBars']==n)
        craft(602,'copper_sword',lambda s:s['CopperSwords']==1)
        assert state()['SmithingXp']==110 and state()['CopperBars']==2 and state()['Coins']==5
        inspect('tempered_sword','unlocked-tempered')
        if resize:
            inspect('tempered_sword','unlocked-compact',False,(834,469));inspect('tempered_sword','unlocked-tiny',False,(416,234))
        before=state();start_recipe(api,602,'tempered_sword')
        wait(lambda s:not s['RecipeOpen']);after=wait(lambda s:s['SmithingXp']==before['SmithingXp']+45 and 'tempered_sword' in s['BackpackItems'].split('|'))
        assert (after['CopperBars'],after['Coins'],after['SmithingXp'],after['Experience'])==(before['CopperBars']-2,before['Coins']-5,before['SmithingXp']+45,before['Experience']+45),'Exact existing tempered exchange'
        stop();result['craft']={'before':before,'after':after}
        inspect('tempered_sword','completed-needs-materials',True)
        result['status']='passed';return result
    except Exception as error:
        result['error']=str(error);raise
    finally:
        if state()['CurrentAction']!='idle':stop()
