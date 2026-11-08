"""Qualify a running Oathmere Editor through ordinary input and public observations."""
from pathlib import Path
import argparse
import json
import math
import subprocess
import sys
import time
import traceback

ROOT = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--ctl", type=Path, default=ROOT / "engine/AetherCore/build/vs2026-msvc/tools/control-client/Debug/aether-ctl.exe")
parser.add_argument("--port", default="19010")
parser.add_argument("--entity", type=int, default=1048576)
parser.add_argument("--width", type=float, help="Override actual HUD render-target width")
parser.add_argument("--height", type=float, help="Override actual HUD render-target height")
parser.add_argument("--report-dir", type=Path, default=ROOT / "logs/oathmere")
parser.add_argument("--menus-only", action="store_true", help="Check actual menu geometry and lifetime without repeating gameplay")
args = parser.parse_args()
args.report_dir.mkdir(parents=True, exist_ok=True)
world = json.loads((ROOT / "game/assets/world/world.json").read_text())


def call(method, params=None):
    command = [str(args.ctl), "--port", str(args.port), method]
    if params is not None:
        command.append(json.dumps(params))
    result = subprocess.run(command, capture_output=True, text=True, timeout=15)
    if result.returncode:
        raise RuntimeError(result.stderr or result.stdout)
    value = json.loads(result.stdout)
    if "error" in value:
        raise RuntimeError(value)
    if method == "engine.send_input" and value.get("unknown"):
        raise AssertionError("Control endpoint rejected input names: " + repr(value["unknown"]))
    return value


def state():
    scripts = call("scene.scripts", {"id": args.entity})["scripts"]
    return next(s["properties"] for s in scripts if "CameraYaw" in s.get("properties", {}))


def wait(check, timeout=45):
    deadline = time.monotonic() + timeout
    while time.monotonic() < deadline:
        current = state()
        if check(current):
            return current
        time.sleep(.25)
    raise AssertionError(state())


def animation_sample(pose, label):
    deadline = time.monotonic() + 20
    while True:
        first = wait(lambda s: s["AnimationPose"] == pose and s["AnimationClipCount"] >= 6
                     and s["ReadyAnimatedActorCount"] == s["AnimatedActorCount"])
        time.sleep(.12)
        second = state()
        if second["AnimationPose"] == pose and second["AnimationTransitions"] == first["AnimationTransitions"]:
            break
        # A real HP hit can legitimately interrupt the combat clip.
        assert time.monotonic() < deadline, ("No stable animation interval", first, second)
    assert first["GuideAnimationClip"] >= 0 and first["GuideAnimationTime"] >= 0, first
    assert abs(second["AnimationTime"] - first["AnimationTime"]) > .01, "Skeletal clip time did not advance"
    call("viewport.screenshot", {"path": str(args.report_dir / ("native-animation-" + label + "-a.png"))})
    time.sleep(.16)
    call("viewport.screenshot", {"path": str(args.report_dir / ("native-animation-" + label + "-b.png"))})
    report.setdefault("animation", []).append({"pose": pose, "first": first, "second": second})


def dot(a, b):
    return sum(x*y for x, y in zip(a, b))


def cross(a, b):
    return [a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0]]


def pixel(position, button="left"):
    call("engine.send_input", {"mouse_up": [button]})
    time.sleep(.1)
    call("engine.send_input", {"mouse_pos": position, "mouse_down": [button]})
    time.sleep(.15)
    call("engine.send_input", {"mouse_up": [button]})


def click(at, button="left"):
    # Actual engine camera makes this independent of the script's picking helper.
    current = state()
    camera = call("camera.info")
    assert camera["projection"] == "perspective", camera
    forward = camera["forward"]
    right = cross(forward, [0, 1, 0])
    length = math.sqrt(dot(right, right))
    right = [v/length for v in right]
    up = cross(right, forward)
    delta = [at[i]-camera["position"][i] for i in range(3)]
    depth = dot(delta, forward)
    assert depth > 0, (at, camera)
    height = args.height or current["HudHeight"]
    width = args.width or current["HudWidth"]
    focal = height / (2*math.tan(math.radians(camera["fovDegrees"])/2))
    position = [width/2+dot(delta, right)*focal/depth, height/2-dot(delta, up)*focal/depth]
    assert 0 < position[0] < width and 0 < position[1] < height, (at, position)
    pixel(position, button)


def item_pixel(item):
    current = state()
    index = current["BackpackItems"].split("|").index(item)
    return [current["FirstSlotX"]+(index % 4)*current["SlotStepX"], current["FirstSlotY"]+(index // 4)*current["SlotStepY"]]


def menu_action(label):
    current = wait(lambda s: s["ContextOpen"])
    row = current["ContextActions"].split(" | ").index(label)
    pixel([current["ContextX"]+30, current["ContextY"]+25+row*24+12])
    wait(lambda s: not s["ContextOpen"])


def equip(item):
    if state()["EquippedWeapon"] != item:
        pixel(item_pixel(item))
        wait(lambda s: s["EquippedWeapon"] == item)


def menu_geometry():
    elements = call("ui.layout")["elements"]
    panel = next(e for e in elements if e.get("name") == "Oathmere context panel")
    labels = [e for e in elements if e.get("name") in ("Oathmere context heading", "Oathmere context action")]
    px, py, pw, ph = panel["rect"]
    assert labels, "Open menu has no rendered text"
    for label in labels:
        x, y, w, h = label["rect"]
        assert x >= px and y >= py and x+w <= px+pw+.1 and y+h <= py+ph+.1, ("Menu text rendered outside panel", label, panel)
    return {"panel": panel["rect"], "labels": [{"text": e["text"], "rect": e["rect"]} for e in labels]}


def stable_scene_counts():
    # Script equipment fields update before deferred UI destruction/layout. Sample
    # both counts across frames so the baseline describes the settled backpack.
    previous = None
    repeats = 0
    deadline = time.monotonic()+5
    while time.monotonic() < deadline:
        counts = (call("ui.layout")["count"], len(call("scene.entities")["entities"]))
        repeats = repeats+1 if counts == previous else 0
        if repeats >= 3:
            return counts
        previous = counts
        time.sleep(.1)
    raise AssertionError(("UI/entity counts did not settle", previous))


def target(item, height):
    return (item["x"], height, item["z"])


def key(name, seconds=.3):
    call("engine.send_input", {"down": [name]})
    time.sleep(seconds)
    call("engine.send_input", {"up": [name]})
    time.sleep(.1)


report = {"status": "failed", "steps": [], "limitations": ["Native wheel injection unavailable in engine.send_input; verify the physical wheel separately."]}
try:
    def record(step, current):
        report["steps"].append({"step": step, "state": current, "camera": call("camera.info")})

    record("connected", wait(lambda s: s["Connected"]))
    equip("bronze_sword")
    baseline_ui, baseline_entities = stable_scene_counts()
    report["baselineCounts"] = {"ui": baseline_ui, "entities": baseline_entities}
    menu_cycles = []
    for cycle in range(6):
        current = state()
        pixel([current["WeaponX"], current["WeaponY"]], "right")
        wait(lambda s: s["ContextOpen"])
        geometry = menu_geometry()
        if cycle == 0:
            report["contextGeometry"] = geometry
            call("viewport.screenshot", {"path": str(args.report_dir / "native-context-open-geometry.png")})
        opened_ui = call("ui.layout")["count"]
        assert opened_ui > baseline_ui, "Menu did not create its heading/actions"
        menu_action("Cancel")
        closed_ui, closed_entities = stable_scene_counts()
        assert closed_ui == baseline_ui, ("Orphan menu UI after close", cycle, baseline_ui, closed_ui)
        assert closed_entities == baseline_entities, ("Entity count grew after menu close", cycle, baseline_entities, closed_entities)
        menu_cycles.append({"openedUi": opened_ui, "closedUi": closed_ui, "closedEntities": closed_entities})
    report["contextLifecycle"] = {"baselineUi": baseline_ui, "baselineEntities": baseline_entities, "cycles": menu_cycles}
    call("viewport.screenshot", {"path": str(args.report_dir / "native-context-cycle-clean.png")})
    if args.menus_only:
        report["status"] = "passed"
        sys.exit(0)
    current = state()
    pixel([current["WeaponX"], current["WeaponY"]], "right")
    menu_action("Examine")
    assert state()["CommandSequence"] == current["CommandSequence"], "Examine emitted gameplay input"
    pixel([current["WeaponX"], current["WeaponY"]])
    wait(lambda s: s["EquippedWeapon"] == "")
    before_drop = state()
    pixel(item_pixel("bronze_sword"), "right")
    menu_action("Drop one")
    dropped = wait(lambda s: s["GroundItemCount"] > before_drop["GroundItemCount"])
    click((dropped["PlayerX"], .35, dropped["PlayerZ"]))
    record("equip-unequip-drop-pickup", wait(lambda s: "bronze_sword" in s["BackpackItems"] and s["GroundItemCount"] == before_drop["GroundItemCount"]))
    current = state()
    click((current["PlayerX"]-2, 0, current["PlayerZ"]+2), "right")
    wait(lambda s: s["ContextOpen"])
    pixel([current["HudWidth"]*.5, current["HudHeight"]*.25])
    assert not state()["ContextOpen"] and state()["CommandSequence"] == current["CommandSequence"], "Outside close moved player"
    equip("bronze_axe")
    initial = state()
    key("right")
    rotated = wait(lambda s: abs(s["CameraYaw"]-initial["CameraYaw"]) > 5)
    assert rotated["CommandSequence"] == initial["CommandSequence"], "Orbit emitted gameplay intent"
    record("arrow-orbit", rotated)
    key("home", .1)
    wait(lambda s: abs(s["CameraYaw"]-35) < .01 and abs(s["CameraPitch"]-55) < .01 and abs(s["CameraDistance"]-30) < .01)
    current = state()
    w, h = current["HudWidth"], current["HudHeight"]
    call("engine.send_input", {"mouse_pos": [w*.5, h*.45], "mouse_down": ["middle"]})
    time.sleep(.15)
    call("engine.send_input", {"mouse_pos": [w*.5+80, h*.45+40]})
    time.sleep(.15)
    call("engine.send_input", {"mouse_up": ["middle"]})
    dragged = wait(lambda s: abs(s["CameraYaw"]-35) > 5 and abs(s["CameraPitch"]-55) > 2)
    assert dragged["CommandSequence"] == current["CommandSequence"], "MMB emitted gameplay intent"
    record("middle-drag", dragged)
    call("viewport.screenshot", {"path": str(args.report_dir / "native-camera-orbit.png")})
    key("home", .1)
    current = wait(lambda s: abs(s["CameraYaw"]-35) < .01)
    pixel([current["NameX"], current["NameY"]])
    key("right")
    captured = state()
    assert abs(captured["CameraYaw"]-35) < .01 and captured["KeyboardCaptured"], captured
    assert captured["CommandSequence"] == current["CommandSequence"], "HUD emitted gameplay intent"
    key("escape", .1)
    record("nickname-captures-arrows", captured)

    tree = next(r for r in world["resources"] if r["kind"] == "tree")
    ore = next(r for r in world["resources"] if r["kind"] == "ore")
    click((-1, 0, 7))
    animation_sample("Walk", "walk")
    record("walk-toward-mere", wait(lambda s: abs(s["PlayerX"]+1)<.3 and abs(s["PlayerZ"]-7)<.3))
    time.sleep(.9)
    animation_sample("Idle", "idle")
    if not state()["QuestComplete"]:
        click(target(tree, 1.5))
        animation_sample("Chop", "chop")
        # The self-host is persistent: another traveller may have partly harvested
        # this tree. Re-click after depletion/regrowth instead of assuming five
        # untouched charges, while still requiring the real earned inventory.
        deadline = time.monotonic()+60
        while state()["Logs"] < 5:
            current = state()
            assert current["Connected"], current
            assert time.monotonic() < deadline, current
            if current["CurrentAction"] == "idle":
                click(target(tree, 1.5))
            time.sleep(.5)
        record("gather-five-logs", state())
        pixel(item_pixel("log"), "right")
        menu_action("Use")
    click(target(world["guide"], 1))
    record("guide-quest-reward", wait(lambda s: s["QuestComplete"] and s["Coins"] >= 5))
    equip("bronze_pickaxe")
    click(target(ore, .5))
    animation_sample("Mine", "mine")
    record("mine-ore", wait(lambda s: s["Ore"] >= 1))
    coins = state()["Coins"]
    equip("bronze_sword")
    click(target(world["slime"], .5))
    animation_sample("Attack", "attack")
    record("hit-reaction", wait(lambda s: s["AnimationHitCount"] > 0))
    record("combat-reward", wait(lambda s: s["Coins"] >= coins+2))
    click((10.5, 0, 9.5))
    moved = wait(lambda s: abs(s["PlayerX"]-10.5) < .3 and abs(s["PlayerZ"]-9.5) < .3)
    record("perspective-ground-movement", moved)
    if world.get("water"):
        water = world["water"][0]
        click(((water["minX"]+water["maxX"])/2, 0, (water["minZ"]+water["maxZ"])/2))
        record("water-blocked-feedback", wait(lambda s: s["Connected"] and "blocked" in s["Feedback"].lower()))
    call("viewport.screenshot", {"path": str(args.report_dir / "native-gameplay.png")})
    report["status"] = "passed"
except Exception:
    report["error"] = traceback.format_exc()
    raise
finally:
    call("engine.send_input", {"clear": True})
    (args.report_dir / "native-gameplay.json").write_text(json.dumps(report, indent=2))
print(json.dumps(report, indent=2))
