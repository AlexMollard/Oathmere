"""Earn and preserve skill unlocks using ordinary native client input."""
import time
if __package__:
    from .station_recipe_native_ui import start_recipe
else:
    from station_recipe_native_ui import start_recipe


def qualify(api):
    state, wait, click, pixel, walk_near, equip, item_pixel, record, menu_action = (
        api[n] for n in ('state', 'wait', 'click', 'pixel', 'walk_near', 'equip', 'item_pixel', 'record', 'menu_action'))
    world = api['world']
    fields = ('WoodcuttingXp', 'MiningXp', 'SmithingXp', 'CombatXp')

    def skills():
        current = state()
        return tuple(current[n] for n in fields)

    def check(expected):
        assert skills() == expected, ('Earned skill XP', expected, skills())

    def target(value, height=.7):
        return (value['x'], height, value['z'])

    def approach(value, height=.7):
        at = target(value, height)
        walk_near(at, radius=2)
        return at

    def stop():
        s = state()
        pixel([s['StopActionX'], s['StopActionY']])
        wait(lambda s: s['CurrentAction'] == 'idle')

    def gather(kind, field, quantity):
        equip('bronze_axe' if kind == 'tree' else 'bronze_pickaxe')
        resource = next(r for r in world['resources'] if r['kind'] == kind)
        at = approach(resource, 1.5 if kind == 'tree' else .5)
        deadline = time.monotonic() + 150
        while state()[field] < quantity:
            assert time.monotonic() < deadline, ('Gather quota', field, quantity, state())
            if state()['CurrentAction'] == 'idle':
                click(at)
            time.sleep(.25)
        stop()
        assert state()[field] == quantity, ('Gather overshot quota', field, state())

    def station(identifier, changed):
        fixture = next(s for s in world['stations'] if s['id'] == identifier)
        at=approach(fixture)
        if identifier in (601,602):
            recipe=next(r for r in world['recipes'] if r['target']==identifier and r['command']=='interact')
            start_recipe(api,identifier,recipe['id'])
        else:
            click(at)
        return wait(changed)

    def specialty(identifier, changed):
        recipe = next(r for r in world['recipes'] if r['id'] == identifier)
        fixture = next(s for s in world['stations'] if s['id'] == recipe['target'])
        click(approach(fixture), 'right')
        opened = wait(lambda s: s['ContextOpen'])
        # The label names its output by icon token ("Forge <token> / Smithing 3"), so match verb and level.
        label = next(label for label in opened['ContextActions'].split(' | ') if label.startswith(recipe['name'].split()[0]) and label.endswith(f" / Smithing {recipe['requiredLevel']}"))
        menu_action(label)
        return wait(changed)

    def guide(stage):
        click(approach(world['guide'], 1))
        return wait(lambda s: s['AdventureStage'] == stage)

    def panel(label):
        before = state()
        hidden_slot = item_pixel('bronze_sword')
        pixel([before['SkillsToggleX'], before['SkillsToggleY']])
        opened = wait(lambda s: s['SkillsOpen'])
        pixel(hidden_slot)
        after = state()
        assert after['SkillsOpen'] and after['CommandSequence'] == before['CommandSequence'], 'Skills/hidden inventory emitted intent'
        assert after['EquippedWeapon'] == before['EquippedWeapon'], 'Hidden item equipped'
        record(label, after)
        if 'call' in api:
            path = api.get('screenshot')
            if not path and 'args' in api:
                path = str(api['args'].report_dir / (label + '.png'))
            if path:
                api['call']('viewport.screenshot', {'path': str(path)})
        pixel([opened['BagToggleX'], opened['BagToggleY']])
        closed = wait(lambda s: not s['SkillsOpen'])
        assert closed['CommandSequence'] == before['CommandSequence'], 'Bag tab emitted intent'

    if api['args'].skills_resume_combat:
        check((90,120,155,60))
        assert state()['AdventureStage']==2 and state()['EquippedWeapon']=='tempered_sword'
    else:
        assert state()['AdventureStage'] == 0, ('Skills route requires fresh profile', state())
        check((0, 0, 0, 0))
        assert state()['LegacyExperience'] == 0
        gather('tree', 'Logs', 5)
        check((50, 0, 0, 0))
        assert state()['WoodcuttingLevel'] == 2
        panel('native-skills-woodcutting-level-two')
        guide(1)
        assert state()['Coins'] == 5
        gather('tree', 'Logs', 4)
        gather('ore', 'Ore', 8)
        check((90, 120, 0, 0))
        assert state()['MiningLevel'] == 2
        for n in range(1, 5):
            station(601, lambda s, n=n: s['CopperBars'] == n)
            check((90, 120, n*20, 0))
        station(602, lambda s: s['CopperSwords'] == 1)
        check((90, 120, 110, 0))
        specialty('tempered_sword', lambda s: s['SmithingXp'] == 155)
        check((90, 120, 155, 0))
        assert state()['SmithingLevel'] == 3 and state()['Coins'] == 0
        before = state()
        pixel(item_pixel('tempered_sword'))
        wait(lambda s: s['CommandSequence'] > before['CommandSequence'])
        time.sleep(.6)
        rejected = state()
        assert rejected['EquippedWeapon'] != 'tempered_sword'
        assert rejected['BackpackItems'] == before['BackpackItems'] and skills() == (90, 120, 155, 0), ('Rejected wield changed inventory/XP', rejected)
        record('skills-rejected-early-tempered-wield', rejected)
        equip('copper_sword')
        guide(2)
        for xp in (30, 60):
            at = approach(world['slime'], .5)
            deadline = time.monotonic() + 60
            while state()['CombatXp'] < xp:
                assert time.monotonic() < deadline, ('Slime respawn/kill', state())
                if state()['CurrentAction'] == 'idle':
                    click(at)
                time.sleep(.4)
            check((90, 120, 155, xp))
        assert state()['CombatLevel'] == 2
        equip('tempered_sword')
        panel('native-skills-tempered-unlocked')
    for n in range(state()['Bread']+1, 3):
        station(603, lambda s, n=n: s['Bread'] == n)
    assert state()['Coins'] == 0
    # Food shares the completed station's one-second cooldown.
    time.sleep(1.1)
    while state()['Health'] < 100:
        before = state()
        assert before['Bread'] > 0, ('Two loaves must heal before Warden', before)
        pixel(item_pixel('bread'))
        wait(lambda s: s['Bread'] == before['Bread']-1)
        time.sleep(1.1)
    click(approach(world['warden'], 1))
    wait(lambda s: s['AdventureStage'] == 3, timeout=60)
    check((90, 120, 155, 160))
    assert state()['CombatLevel'] == 3
    guide(4)
    gather('tree', 'Logs', 4)
    gather('ore', 'Ore', 4)
    for n in (1, 2):
        station(601, lambda s, n=n: s['CopperBars'] == n)
    before = state()
    specialty('artisan_contract', lambda s: s['SmithingXp'] == 275)
    after = state()
    check((130, 180, 275, 160))
    assert after['Coins'] == before['Coins']+20 and after['Logs'] == before['Logs']-2 and after['CopperBars'] == before['CopperBars']-2
    panel('native-skills-artisan-order')
    after = state()
    exact = {name: after[name] for name in (*fields, 'WoodcuttingLevel', 'MiningLevel', 'SmithingLevel', 'CombatLevel', 'LegacyExperience', 'Experience', 'Coins', 'AdventureStage', 'PlayerId', 'EquippedWeapon', 'BackpackItems')}
    pixel([after['DisconnectX'], after['DisconnectY']])
    wait(lambda s: not s['Connected'])
    pixel([after['ReconnectX'], after['ReconnectY']])
    restored = wait(lambda s: s['Connected'] and s['AdventureStage'] == 4)
    assert {name: restored[name] for name in exact} == exact, ('Reconnect did not preserve skills', exact, restored)
    record('skills-reconnect-preserved-exact-progress', restored)
