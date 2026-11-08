"""Native HUD qualification using public observations and ordinary input."""
import time


def qualify(api):
    from backpack_native_route import qualify as qualify_backpack
    qualify_backpack(api)
    state, wait, pixel, key, record, call = (api[n] for n in ('state', 'wait', 'pixel', 'key', 'record', 'call'))

    def economic():
        s = state()
        return {n: s[n] for n in ('BagSlotItems', 'BackpackItems', 'EquippedWeapon', 'WoodcuttingXp', 'MiningXp', 'SmithingXp', 'CombatXp', 'Experience', 'LegacyExperience', 'Coins', 'Health')}

    def shot(label):
        call('viewport.screenshot', {'path': str(api['args'].report_dir / (label+'.png'))})
        record(label, state())

    def stop():
        s = state()
        pixel([s['StopActionX'], s['StopActionY']])
        wait(lambda s: s['ActionPhase'] == 'idle')

    def item(item_id):
        s = state()
        index = s['BagSlotItems'].split('|').index(item_id)
        return [s['FirstSlotX']+(index % 4)*s['SlotStepX'], s['FirstSlotY']+(index // 4)*s['SlotStepY']]

    def travel(x, z):
        sequence = state()['CommandSequence']
        key('m', .1)
        s = wait(lambda s: s['MapExpanded'])
        assert s['CommandSequence'] == sequence, 'Map toggle must be local'
        width, height = min(620, s['HudWidth']-24), min(500, s['HudHeight']-24)
        left, top = (s['HudWidth']-width)/2, (s['HudHeight']-height)/2
        bounds = api['world']['bounds']
        at = [left+8+(x-bounds['minX'])/(bounds['maxX']-bounds['minX'])*(width-min(150,width*.3)-16), top+20+(1-(z-bounds['minZ'])/(bounds['maxZ']-bounds['minZ']))*(height-40-28)]
        pixel(at)
        if state()['MapExpanded']:
            s = state()
            pixel([s['MapCloseX'], s['MapCloseY']])
        wait(lambda s: not s['MapExpanded'])

    # Run/walk controls and energy are observed while actual map travel moves.
    s = state()
    if s['RunEnabled']:
        pixel([s['RunToggleX'], s['RunToggleY']])
        wait(lambda s: not s['RunEnabled'])
    wait(lambda s: s['RunEnergy'] >= 50, timeout=60)
    s = state()
    pixel([s['RunToggleX'], s['RunToggleY']])
    wait(lambda s: s['RunEnabled'])
    energy = state()['RunEnergy']
    spawn = api['world']['spawn']
    travel(spawn['x']-3, spawn['z']+3)
    running = wait(lambda s: s['Running'] and s['RunEnergy'] < energy)
    from adventure_native_route import capture_animation_pair
    capture_animation_pair(api,'Run','run',running['CurrentAction'],timeout=2,moving=True)
    shot('native-hud-running-energy')
    pixel([running['RunToggleX'], running['RunToggleY']])
    wait(lambda s: not s['RunEnabled'] and not s['Running'])
    stop()
    depleted = state()['RunEnergy']
    wait(lambda s: s['RunEnergy'] > depleted, timeout=20)
    before_walk = state()
    travel(spawn['x']+3, spawn['z']+3)
    wait(lambda s: not s['Running'] and not s['RunEnabled'] and abs(s['PlayerX']-before_walk['PlayerX'])+abs(s['PlayerZ']-before_walk['PlayerZ']) > .5)
    shot('native-hud-walking-regeneration')
    stop()

    # Earn ore and smelt through approach/active phases, never seeded inventory.
    pixel(item('bronze_pickaxe'))
    wait(lambda s: s['EquippedWeapon'] == 'bronze_pickaxe')
    ore = next(r for r in api['world']['resources'] if r['kind'] == 'ore')
    at = (ore['x'], .5, ore['z'])
    api['walk_near'](at, radius=6)
    before_mining = state()
    api['click'](at)
    wait(lambda s: s['ActionPhase'] == 'approaching' and s['ActionTarget'] == ore['id'])
    shot('native-hud-gather-approaching')
    wait(lambda s: s['ActionPhase'] == 'active' and s['ActionTotalTicks'] > 0 and s['ActionProgressTicks'] > 0)
    shot('native-hud-gather-progress')
    wait(lambda s: s['Ore'] >= before_mining['Ore']+2)
    stop()
    mined = state()
    assert mined['MiningXp']-before_mining['MiningXp'] == (mined['Ore']-before_mining['Ore'])*15
    assert mined['EarnedFeedback'], ('Gather receipt missing', mined)
    furnace = next(s for s in api['world']['stations'] if s['id'] == 601)
    at = (furnace['x'], .7, furnace['z'])
    api['walk_near'](at, radius=6)
    before_smithing = state()
    api['click'](at)
    wait(lambda s: s['ActionPhase'] == 'approaching' and s['ActionTarget'] == 601)
    wait(lambda s: s['ActionPhase'] == 'active' and s['ActionProgressTicks'] > 0 and s['ActionTotalTicks'] > 0)
    shot('native-hud-smelting-progress')
    smelted = wait(lambda s: s['CopperBars'] == before_smithing['CopperBars']+1)
    assert smelted['SmithingXp'] == before_smithing['SmithingXp']+20 and smelted['Ore'] == before_smithing['Ore']-2 and smelted['Logs'] == before_smithing['Logs']-1
    assert smelted['EarnedFeedback'], ('Smelting receipt missing', smelted)
    shot('native-hud-smelting-receipt')

    def tab(name):
        s = state()
        pixel([s[name+'ToggleX'], s[name+'ToggleY']])
        wait(lambda s: s['SkillsOpen'] == (name == 'Skills') and s['JournalOpen'] == (name == 'Journal'))

    def unchanged():
        assert economic() == saved, ('Local HUD action changed authoritative state', state())
        assert state()['CommandSequence'] == sequence, ('Local HUD action emitted world intent', state())

    saved, sequence = economic(), state()['CommandSequence']
    pixel([28, 18])
    wait(lambda s: s['MapExpanded'])
    shot('native-hud-expanded-map')
    s = state()
    pixel([s['MapCloseX'], s['MapCloseY']])
    wait(lambda s: not s['MapExpanded'])
    unchanged()
    shot('native-hud-bag')
    for name in ('Skills', 'Journal'):
        tab(name)
        if name == 'Skills':
            s = state()
            small, medium = s['HudHeight'] < 400, 400 <= s['HudHeight'] < 570
            width, header = (180, 100) if small else (208, 142) if medium else (224, 170)
            tile_height, gap = (38, 4) if small else (42, 6) if medium else (48, 6)
            tile_width = (width-24-gap)/2
            for index, skill in enumerate(('woodcutting', 'mining', 'smithing', 'combat')):
                pixel([s['HudWidth']-8-width+12+(index % 2)*(tile_width+gap)+tile_width/2, 8+header+4+(index // 2)*(tile_height+gap)+tile_height/2])
                wait(lambda s, skill=skill: s['SelectedSkill'] == skill)
            pages = state()['SkillGuidePages']
            for _ in range(pages):
                s = state()
                if s['SkillGuidePage'] >= pages-1:
                    break
                pixel([s['SkillGuideNextX'], s['SkillGuideNextY']])
            assert '20' in state()['SkillGuideText'], 'All20levels must be reachable'
            shot('native-hud-skills-level-twenty-guide')
        s = state()
        pixel([s['FirstSlotX'], s['FirstSlotY']])
        assert state()['SelectedItem'] == '' and not state()['InventoryDragging'], 'Hidden bag hit target activated'
        unchanged()
        shot('native-hud-'+name.lower())
    tab('Bag')
    s = state()
    pixel([s['ObjectiveX'], s['ObjectiveY']])
    wait(lambda s: s['JournalOpen'] and not s['SkillsOpen'])
    assert state()['JournalObjective'], 'Full quest instructions remain observable'
    unchanged()
    tab('Bag')
    for key_name, observation in (('j', 'JournalOpen'), ('k', 'SkillsOpen')):
        key(key_name, .1)
        wait(lambda s: s[observation])
        key(key_name, .1)
        wait(lambda s: not s['SkillsOpen'] and not s['JournalOpen'])
    s = state()
    pixel([s['NameX'], s['NameY']])
    key('j', .1)
    key('k', .1)
    key('m', .1)
    captured = state()
    assert captured['KeyboardCaptured'] and not captured['JournalOpen'] and not captured['SkillsOpen'] and not captured['MapExpanded'], ('Text entry leaked J/K/M', captured)
    unchanged()
    key('escape', .1)
    s = state()
    index = s['BagSlotItems'].split('|').index('bronze_sword')
    at = [s['FirstSlotX']+(index % 4)*s['SlotStepX'], s['FirstSlotY']+(index // 4)*s['SlotStepY']]
    call('engine.send_input', {'mouse_pos': at})
    time.sleep(.5)
    shot('native-hud-hover-tooltip')
    pixel(at, 'right')
    opened = wait(lambda s: s['ContextOpen'])
    call('engine.send_input', {'mouse_pos': [opened['ContextX']+30, opened['ContextY']+37]})
    time.sleep(.2)
    shot('native-hud-context-hover')
    api['menu_action']('Examine')
    unchanged()
    shot('native-hud-final-bag')
    after = state()
    final = economic()
    pixel([after['DisconnectX'], after['DisconnectY']])
    wait(lambda s: not s['Connected'])
    pixel([after['ReconnectX'], after['ReconnectY']])
    wait(lambda s: s['Connected'] and s['SmithingXp'] == final['SmithingXp'])
    assert economic() == final, 'Activities/skills/placements survive reconnect'
    record('native-hud-activity-reconnect-preserved', state())
