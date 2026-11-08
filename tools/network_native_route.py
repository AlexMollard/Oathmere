"""Exercise automatic recovery using a root-owned QA network outage callback."""
import time


def qualify(api):
    state, wait, pixel, record = (api[n] for n in ('state', 'wait', 'pixel', 'record'))
    network_cycle = api['network_cycle']
    assert callable(network_cycle), 'Supply an owned QA network_cycle callback'
    fields = ('PlayerId', 'BagSlotItems', 'BackpackItems', 'EquippedWeapon', 'Health', 'Coins', 'Experience', 'LegacyExperience', 'WoodcuttingXp', 'MiningXp', 'SmithingXp', 'CombatXp', 'AdventureStage', 'QuestComplete', 'ContractsCompleted', 'RunEnabled')

    def profile():
        s = state()
        return {name: s[name] for name in fields}

    def idle():
        return wait(lambda s: s['Connected'] and s['CurrentAction'] == 'idle' and s['ActionPhase'] == 'idle')

    def shot(label):
        if 'call' in api and 'args' in api:
            api['call']('viewport.screenshot', {'path': str(api['args'].report_dir / (label+'.png'))})
        record(label, state())

    idle()
    saved = profile()
    for cycle in range(1, 4):
        before = state()
        network_cycle({'renderer': 'native', 'cycle': cycle, 'label': 'native-network-auto-cycle-'+str(cycle)})
        recovered = wait(lambda s: s['Connected'] and s['RetryAttempts'] > before['RetryAttempts'] and all(s[name] == value for name, value in saved.items()), timeout=120)
        idle()
        assert profile() == saved, ('Automatic recovery changed authoritative profile', saved, state())
        assert recovered['CommandSequence'] == 0, ('Automatic recovery replayed an intent', recovered)
        assert not recovered['AutoReconnectPending'], ('Recovery retained pending retry', recovered)
        shot('native-network-auto-cycle-'+str(cycle))

    before = state()
    pixel([before['DisconnectX'], before['DisconnectY']])
    disconnected = wait(lambda s: not s['Connected'])
    attempts = disconnected['RetryAttempts']
    deadline = time.monotonic()+25
    while time.monotonic() < deadline:
        s = state()
        assert not s['Connected'] and not s['AutoReconnectPending'] and s['RetryAttempts'] == attempts, ('Manual Disconnect automatically retried', s)
        time.sleep(min(1, max(0, deadline-time.monotonic())))
    shot('native-network-manual-disconnect-no-auto-retry')
    current = state()
    pixel([current['ReconnectX'], current['ReconnectY']])
    wait(lambda s: s['Connected'] and all(s[name] == value for name, value in saved.items()), timeout=60)
    idle()
    assert profile() == saved, ('Explicit reconnect changed authoritative profile', saved, state())
    assert state()['CommandSequence'] == 0, 'Explicit reconnect cannot replay old gameplay intents'
    shot('native-network-manual-reconnect-preserved')
    return {'cycles': 3, 'manualDisconnectQuietSeconds': 25, 'profile': saved}
