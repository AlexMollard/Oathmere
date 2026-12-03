"""Qualify authoritative backpack placement through held/released native input."""
import time


def qualify(api):
    state, wait, pixel, click, walk_near, record, key, menu_action = (
        api[n] for n in ('state', 'wait', 'pixel', 'click', 'walk_near', 'record', 'key', 'menu_action'))
    begin, move, end = (api[n] for n in ('begin_drag', 'move_drag', 'end_drag'))
    xp_fields = ('WoodcuttingXp', 'MiningXp', 'SmithingXp', 'CombatXp', 'Experience', 'LegacyExperience')

    def slots():
        result = state()['BagSlotItems'].split('|')
        assert len(result) == 28, ('Private authoritative slots', result)
        return result

    def point(index):
        s = state()
        return [s['FirstSlotX']+(index % 4)*s['SlotStepX'], s['FirstSlotY']+(index // 4)*s['SlotStepY']]

    def weapon():
        s = state()
        return [s['WeaponX'], s['WeaponY']]

    def economic():
        s = state()
        return (sorted(x for x in s['BackpackItems'].split('|') if x), s['EquippedWeapon'], s['Coins'], s['Health'], *(s[n] for n in xp_fields))

    def screenshot(label):
        if 'call' in api:
            path = api['args'].report_dir / (label+'.png')
            api['call']('viewport.screenshot', {'path': str(path)})
        record(label, state())

    def drag(source, target):
        begin(source)
        move(target)
        wait(lambda s: s['InventoryDragging'])
        end(target)
        wait(lambda s: not s['InventoryDragging'])

    initial = slots()
    assert initial == ['bronze_axe', 'bronze_pickaxe', 'bronze_sword']+['']*25, ('Fresh starter placement required', initial)
    assert not state()['EquippedWeapon']
    original_economic = economic()
    expected = initial[:]
    before = state()['CommandSequence']
    begin(point(0))
    assert state()['CommandSequence'] == before, 'Press must not equip'
    move(point(1))
    held = wait(lambda s: s['InventoryDragging'])
    assert held['DragSourceSlot'] == 0 and held['DragTargetSlot'] == 1 and held['DragItem'] == 'bronze_axe' and not held['DragFromEquipment']
    screenshot('native-backpack-drag-ghost')
    end(point(1))
    expected[0], expected[1] = expected[1], expected[0]
    wait(lambda s: s['BagSlotItems'].split('|') == expected)
    assert economic() == original_economic and state()['CommandSequence'] == before+1, 'Swap changes placement once only'
    drag(point(0), point(10))
    expected[10], expected[0] = expected[0], ''
    wait(lambda s: s['BagSlotItems'].split('|') == expected)
    assert economic() == original_economic
    screenshot('native-backpack-holes')

    for cancel in ('hud', 'escape', 'right', 'offcanvas', 'skills'):
        before = state()
        begin(point(10))
        move(point(9))
        wait(lambda s: s['InventoryDragging'])
        destination = point(9)
        if cancel == 'hud':
            # Non-slot HUD: the backpack title row, one row step above slot 0 (physical pixels at any HudScale).
            destination = [before['FirstSlotX'], before['FirstSlotY']-before['SlotStepY']]
            move(destination)
        elif cancel == 'escape':
            key('escape', .1)
        elif cancel == 'right':
            pixel(destination, 'right')
        elif cancel == 'offcanvas':
            destination = [-8, -8]
            move(destination)
        else:
            key('k', .1)
            wait(lambda s: s['SkillsOpen'])
        end(destination)
        wait(lambda s: not s['InventoryDragging'])
        assert slots() == expected and economic() == original_economic
        assert state()['CommandSequence'] == before['CommandSequence'], ('Cancelled drag emitted intent', cancel, state())
        if cancel == 'skills':
            s = state()
            pixel([s['BagToggleX'], s['BagToggleY']])
        record('backpack-cancel-'+cancel, state())

    # A held click cannot equip until release over its original slot.
    before = state()['CommandSequence']
    begin(point(2))
    time.sleep(.4)
    assert not state()['EquippedWeapon'] and state()['CommandSequence'] == before
    end(point(2))
    wait(lambda s: s['EquippedWeapon'] == 'bronze_sword')
    expected[2] = ''
    assert slots() == expected
    drag(point(1), weapon())
    wait(lambda s: s['EquippedWeapon'] == 'bronze_axe')
    expected[1] = 'bronze_sword'
    assert slots() == expected, 'Previous weapon returns to the dragged source slot'
    drag(weapon(), point(5))
    wait(lambda s: not s['EquippedWeapon'])
    expected[5] = 'bronze_axe'
    assert slots() == expected
    pixel(point(1), 'right')
    before = state()['CommandSequence']
    menu_action('Examine')
    assert state()['CommandSequence'] == before, 'Examine must remain local'
    drag(point(5), weapon())
    wait(lambda s: s['EquippedWeapon'] == 'bronze_axe')
    expected[5] = ''
    tree = next(r for r in reversed(api['world']['resources']) if r['kind'] == 'tree')
    at = (tree['x'], 1.5, tree['z'])
    walk_near(at, radius=2)
    deadline = time.monotonic()+100
    while state()['Logs'] < 1:
        assert time.monotonic() < deadline, ('Tree regrowth', state())
        if state()['CurrentAction'] == 'idle':
            click(at)
            # Park over Stop before the first receipt. Moving the pointer and
            # acknowledging a release after receipt can take a full action
            # interval on a slow validation frame and accidentally gather twice.
            current = state()
            api['call']('engine.send_input', {'mouse_pos': [current['StopActionX'],current['StopActionY']]})
            api['input_frames']()
        time.sleep(.2)
    s = state()
    stop_sequence=s['CommandSequence']
    api['call']('engine.send_input', {'mouse_down':['left']})
    api['input_frames']()
    api['call']('engine.send_input', {'mouse_up':['left']})
    api['input_frames']()
    wait(lambda s: s['CurrentAction'] == 'idle')
    received=state()['Logs']
    assert 1<=received<tree['capacity'], ('Stop must interrupt before the node empties',state())
    assert state()['CommandSequence']==stop_sequence+1, 'Stop must dispatch exactly one actual command'
    for _ in range(received): expected[expected.index('')]='log'
    assert slots() == expected and state()['WoodcuttingXp'] == received*10, ('Every receipt must fill the next hole without sorting and award exact XP', state())
    screenshot('native-backpack-earned-log-stable-placement')
    # A world release intentionally drops one physical item. Pick it back up
    # through the actual scene target and retain exact economic/skill state.
    before = state()
    preserved = economic()
    log_slot = slots().index('log')
    drag(point(log_slot), [before['HudWidth']*.5, before['HudHeight']*.6])
    dropped = wait(lambda s: s['Logs'] == received-1 and s['GroundItemCount'] == before['GroundItemCount']+1)
    assert dropped['WoodcuttingXp'] == before['WoodcuttingXp'] and dropped['EquippedWeapon'] == before['EquippedWeapon']
    click((dropped['PlayerX'], .35, dropped['PlayerZ']))
    wait(lambda s: s['Logs'] == received and s['GroundItemCount'] == before['GroundItemCount'])
    assert slots() == expected and economic() == preserved, ('World drag/drop/pickup changed economy or XP', state())
    record('backpack-world-drag-drop-pickup', state())
    after = state()
    saved = (slots(), economic(), after['PlayerId'])
    pixel([after['DisconnectX'], after['DisconnectY']])
    wait(lambda s: not s['Connected'])
    pixel([after['ReconnectX'], after['ReconnectY']])
    wait(lambda s: s['Connected'] and s['WoodcuttingXp'] == received*10)
    assert (slots(), economic(), state()['PlayerId']) == saved, ('Reconnect placement persistence', saved, state())
    record('backpack-reconnect-exact-placement', state())
