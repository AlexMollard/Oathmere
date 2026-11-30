"""Qualify a running Oathmere Editor through ordinary input and public observations."""
from pathlib import Path
from collections import deque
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
parser.add_argument("--world", type=Path, default=ROOT / "game/assets/world/world.json", help="Frozen authored world matching the candidate under test")
parser.add_argument("--width", type=float, help="Override physical input/render-target width for world projection")
parser.add_argument("--height", type=float, help="Override physical input/render-target height for world projection")
parser.add_argument("--report-dir", type=Path, default=ROOT / "logs/oathmere")
parser.add_argument("--menus-only", action="store_true", help="Check actual menu geometry and lifetime without repeating gameplay")
parser.add_argument("--adventure-only", action="store_true", help="Run the fresh-profile adventure journey without repeating the camera/menu regression route")
parser.add_argument("--workshop-only", action="store_true", help="Gather and smelt ordinarily, orbit inside workshop303, then verify exterior return")
parser.add_argument("--recipes-only", action="store_true", help="Inspect recipes and earn Smithing 2, then forge a tempered sword through ordinary controls")
parser.add_argument("--chat-reader-only", action="store_true", help="Exercise the owned native chat reader, history controls, draft restoration and responsive HUD")
parser.add_argument("--skills-only", action="store_true", help="Earn skill levels and exercise locked/unlocked recipes through real input")
parser.add_argument("--skills-resume-combat", action="store_true", help="Continue an already earned, recorded skills journey from Combat 2")
parser.add_argument("--backpack-only", action="store_true", help="Qualify persistent slots and deliberate drag/click gestures")
parser.add_argument("--hud-only", action="store_true", help="Qualify the themed HUD, tabs and backpack interaction")
parser.add_argument("--editor-receipt", type=Path, help="Ownership receipt for the hidden Editor being qualified")
parser.add_argument("--resize-script", type=Path, help="Guarded owned-window resize helper for actual native viewport-size checks")
args = parser.parse_args()
if bool(args.editor_receipt)!=bool(args.resize_script):parser.error("--editor-receipt and --resize-script must be supplied together")
if args.resize_script and (args.width or args.height):parser.error("Actual owned-window resizing cannot use projection-size overrides")
args.report_dir = args.report_dir.resolve()
args.report_dir.mkdir(parents=True, exist_ok=True)
world = json.loads(args.world.read_text())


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


resize_count=0
def resize_game(width,height):
    global resize_count
    assert args.resize_script and args.editor_receipt,'Explicit owned resize helper and Editor receipt required'
    resize_count+=1
    path=args.report_dir/('native-resize-'+str(resize_count)+'-'+str(width)+'x'+str(height)+'.json')
    result=subprocess.run(['pwsh','-NoProfile','-File',str(args.resize_script.resolve()),'-ReceiptPath',str(args.editor_receipt.resolve()),'-Width',str(width),'-Height',str(height),'-Entity',str(args.entity),'-ReportPath',str(path)],capture_output=True,text=True,timeout=45)
    assert result.returncode==0,('Owned resize failed; preserve same process and receipt',result.stdout,result.stderr,str(path))
    receipt=json.loads(path.read_text(encoding='utf-8-sig'));assert receipt['status']=='passed'
    return receipt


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
    def observed_frames():
        before = state()["Ticks"]
        deadline = time.monotonic()+5
        while state()["Ticks"] < before+2:
            assert time.monotonic()<deadline, "Gameplay did not observe the synthetic input state"
            time.sleep(.03)
    call("engine.send_input", {"mouse_up": [button]})
    call("engine.send_input", {"mouse_pos": position})
    observed_frames()
    call("engine.send_input", {"mouse_down": [button]})
    # Input::Update derives edges from consecutive held samples. Both the up
    # and down state must reach gameplay; a short release can lose the next edge.
    observed_frames()
    call("engine.send_input", {"mouse_up": [button]})
    observed_frames()


def input_frames(frames=2):
    before = state()["Ticks"]
    deadline = time.monotonic()+5
    while state()["Ticks"] < before+frames:
        assert time.monotonic()<deadline, "Gameplay did not observe drag input state"
        time.sleep(.03)


def begin_drag(position):
    call("engine.send_input", {"mouse_up": ["left"], "mouse_pos": position})
    input_frames()
    call("engine.send_input", {"mouse_down": ["left"]})
    input_frames()


def move_drag(position):
    call("engine.send_input", {"mouse_pos": position})
    input_frames()


def end_drag(position):
    move_drag(position)
    call("engine.send_input", {"mouse_up": ["left"]})
    input_frames()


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
    # World rays and raw mouse input use physical screen pixels. HUD dimensions
    # are authored canvas units and public UI coordinates are already converted.
    height = args.height or current["ScreenHeight"]
    width = args.width or current["ScreenWidth"]
    focal = height / (2*math.tan(math.radians(camera["fovDegrees"])/2))
    position = [width/2+dot(delta, right)*focal/depth, height/2-dot(delta, up)*focal/depth]
    assert 0 < position[0] < width and 0 < position[1] < height, (at, position)
    pixel(position, button)


def qualification_navigation(world):
    """Pure half-metre route planner using server wall and furniture clearance."""
    bounds, pad = world["bounds"], .22
    step = bounds.get("cellSize", 1) * (.5 if any(r.get("enterable") for r in world["buildings"]) else 1)
    rectangles, circles = list(world["water"]), []
    def wall(x0,x1,z0,z1): rectangles.append(dict(minX=x0,maxX=x1,minZ=z0,maxZ=z1))
    for r in world["buildings"]:
        if not r.get("enterable"): rectangles.append(r); continue
        x0,x1,z0,z1,t,d,f = (r[k] for k in ("minX","maxX","minZ","maxZ","wallThickness","doorWidth","facing"))
        mx,mz=(x0+x1)/2,(z0+z1)/2
        for side in ("north","south"):
            z=z1-t if side=="north" else z0
            if f==side: wall(x0,mx-d/2,z,z+t); wall(mx+d/2,x1,z,z+t)
            else: wall(x0,x1,z,z+t)
        for side in ("east","west"):
            x=x1-t if side=="east" else x0
            if f==side: wall(x,x+t,z0,mz-d/2); wall(x,x+t,mz+d/2,z1)
            else: wall(x,x+t,z0,z1)
    circles.extend(dict(r,radius=r.get("collisionRadius",.45)) for r in world["resources"])
    for r in world.get("scenery",[]):
        if r.get("blocksMovement"):
            if "minX" in r: rectangles.append(r)
            else: circles.append(dict(r,radius=r.get("radius",.5)))
    def center(cell): return (bounds["minX"]+(cell[0]+.5)*step,bounds["minZ"]+(cell[1]+.5)*step)
    def clear(cell):
        x,z=center(cell)
        return (bounds["minX"]<=x<bounds["maxX"] and bounds["minZ"]<=z<bounds["maxZ"]
                and not any(r["minX"]-pad<=x<=r["maxX"]+pad and r["minZ"]-pad<=z<=r["maxZ"]+pad for r in rectangles)
                and not any(math.hypot(x-r["x"],z-r["z"])<=r["radius"]+pad for r in circles))
    def route(origin,target,radius):
        start=(math.floor((origin[0]-bounds["minX"])/step),math.floor((origin[1]-bounds["minZ"])/step))
        queue,parents,finish=deque([start]),{start:None},None
        while queue:
            cell=queue.popleft(); x,z=center(cell)
            if math.hypot(x-target[0],z-target[1])<=radius and clear(cell): finish=cell; break
            for dx,dz in ((1,0),(-1,0),(0,1),(0,-1),(1,1),(-1,1),(1,-1),(-1,-1)):
                nxt=(cell[0]+dx,cell[1]+dz)
                if nxt not in parents and clear(nxt) and (not dx or not dz or clear((cell[0]+dx,cell[1])) and clear((cell[0],cell[1]+dz))): parents[nxt]=cell; queue.append(nxt)
        assert finish is not None, ("No walkable approach",origin,target,radius)
        result=[]
        while finish!=start: result.append(center(finish)); finish=parents[finish]
        return list(reversed(result))
    return step,clear,center,route


def walk_near(at, radius=4.0):
    # Each short waypoint still uses ordinary input and authoritative arrival.
    if any(math.hypot(s["x"]-at[0],s["z"]-at[2])<.01 for s in world["stations"]) and any(b.get("enterable") and b["minX"]<at[0]<b["maxX"] and b["minZ"]<at[2]<b["maxZ"] for b in world["buildings"]):
        radius=min(radius,2)
    current=state()
    _,_,_,route=qualification_navigation(world)
    points=route((current["PlayerX"],current["PlayerZ"]),(at[0],at[2]),radius)
    for index in range(0,len(points),3):
        x,z=points[min(index+2,len(points)-1)]
        click((x,0,z), "right")
        menu_action("Walk here")
        wait(lambda state: abs(state["PlayerX"]-x)<.25 and abs(state["PlayerZ"]-z)<.25)
        time.sleep(.3)


def item_pixel(item):
    current = state()
    index = current["BackpackItems"].split("|").index(item)
    return [current["FirstSlotX"]+(index % 4)*current["SlotStepX"], current["FirstSlotY"]+(index // 4)*current["SlotStepY"]]


def menu_action(label):
    current = wait(lambda s: s["ContextOpen"])
    row = current["ContextActions"].split(" | ").index(label)
    header=current.get("ContextHeaderHeight",25);pitch=current.get("ContextRowHeight",24)
    pixel([current["ContextX"]+30, current["ContextY"]+header+(row+.5)*pitch])
    wait(lambda s: not s["ContextOpen"])


def equip(item):
    if state()["EquippedWeapon"] != item:
        pixel(item_pixel(item))
        wait(lambda s: s["EquippedWeapon"] == item)


def menu_geometry():
    elements = call("ui.layout")["elements"]
    panel = next(e for e in elements if e.get("name") == "Oathmere context panel")
    labels = [e for e in elements if e.get("name") in ("Oathmere context heading", "Oathmere context action", "Oathmere context hint")]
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
    if not args.chat_reader_only and not args.recipes_only and not args.workshop_only and not args.adventure_only and not args.skills_only and not args.backpack_only and not args.hud_only:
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
        wait(lambda s: abs(s["CameraYaw"]-225) < .01 and abs(s["CameraPitch"]-42) < .01 and abs(s["CameraDistance"]-18) < .01)
        current = state()
        w, h = current["HudWidth"], current["HudHeight"]
        call("engine.send_input", {"mouse_pos": [w*.5, h*.45], "mouse_down": ["middle"]})
        time.sleep(.15)
        call("engine.send_input", {"mouse_pos": [w*.5+80, h*.45+40]})
        time.sleep(.15)
        call("engine.send_input", {"mouse_up": ["middle"]})
        dragged = wait(lambda s: abs(s["CameraYaw"]-225) > 5 and abs(s["CameraPitch"]-42) > 2)
        assert dragged["CommandSequence"] == current["CommandSequence"], "MMB emitted gameplay intent"
        record("middle-drag", dragged)
        call("viewport.screenshot", {"path": str(args.report_dir / "native-camera-orbit.png")})
        key("home", .1)
        current = wait(lambda s: abs(s["CameraYaw"]-225) < .01)
        key("down", .7)
        horizon = wait(lambda s: abs(s["CameraPitch"]-15) < .01)
        assert horizon["CommandSequence"] == current["CommandSequence"], "Low-angle orbit emitted gameplay intent"
        record("low-angle-horizon", horizon)
        call("viewport.screenshot", {"path": str(args.report_dir / "native-camera-horizon.png")})
        key("home", .1)
        current = wait(lambda s: abs(s["CameraPitch"]-42) < .01 and abs(s["CameraYaw"]-225) < .01)
        pixel([current["NameX"], current["NameY"]])
        key("right")
        captured = state()
        assert abs(captured["CameraYaw"]-225) < .01 and captured["KeyboardCaptured"], captured
        assert captured["CommandSequence"] == current["CommandSequence"], "HUD emitted gameplay intent"
        key("escape", .1)
        record("nickname-captures-arrows", captured)

        tree = next(r for r in world["resources"] if r["kind"] == "tree")
        ore = next(r for r in world["resources"] if r["kind"] == "ore")
        walk_point=(world["spawn"]["x"]-3,0,world["spawn"]["z"]+3)
        walk_near(walk_point)
        click(walk_point)
        animation_sample("Walk", "walk")
        record("walk-toward-mere", wait(lambda s: abs(s["PlayerX"]-walk_point[0])<.3 and abs(s["PlayerZ"]-walk_point[2])<.3))
        time.sleep(.9)
        animation_sample("Idle", "idle")
        if not state()["QuestComplete"]:
            walk_near(target(tree,1.5))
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
            walk_near(target(world["guide"],1))
            pixel(item_pixel("log"), "right")
            menu_action("Use")
        walk_near(target(world["guide"],1))
        click(target(world["guide"], 1))
        record("guide-quest-reward", wait(lambda s: s["QuestComplete"] and s["Coins"] >= 5))
        equip("bronze_pickaxe")
        walk_near(target(ore,.5))
        click(target(ore, .5))
        animation_sample("Mine", "mine")
        record("mine-ore", wait(lambda s: s["Ore"] >= 1))
        coins = state()["Coins"]
        equip("bronze_sword")
        walk_near(target(world["slime"],.5))
        click(target(world["slime"], .5))
        animation_sample("Attack", "attack")
        record("hit-reaction", wait(lambda s: s["AnimationHitCount"] > 0))
        record("combat-reward", wait(lambda s: s["Coins"] >= coins+2))
        walk_near(walk_point)
        click(walk_point)
        moved = wait(lambda s: abs(s["PlayerX"]-walk_point[0]) < .3 and abs(s["PlayerZ"]-walk_point[2]) < .3)
        record("perspective-ground-movement", moved)
        if world.get("water"):
            water = world["water"][0]
            blocked=(water["minX"]+.5,0,water["minZ"]+.5)
            walk_near(blocked)
            click(blocked)
            record("water-blocked-feedback", wait(lambda s: s["Connected"] and "blocked" in s["Feedback"].lower()))
    if args.chat_reader_only:
        from chat_reader_native_route import qualify
        qualify(globals())
    elif args.recipes_only:
        from station_recipe_native_route import qualify
        qualify(globals())
    elif args.workshop_only:
        from workshop_native_route import qualify
        qualify(globals())
    elif args.hud_only:
        from hud_native_route import qualify
        qualify(globals())
    elif args.backpack_only:
        from backpack_native_route import qualify
        qualify(globals())
    elif args.skills_only:
        from skills_native_route import qualify
        qualify(globals())
    elif world.get("stations"):
        from adventure_native_route import qualify
        qualify(globals())
    call("viewport.screenshot", {"path": str(args.report_dir / "native-gameplay.png")})
    report["status"] = "passed"
except Exception:
    report["error"] = traceback.format_exc()
    raise
finally:
    call("engine.send_input", {"clear": True})
    (args.report_dir / "native-gameplay.json").write_text(json.dumps(report, indent=2))
print(json.dumps(report, indent=2))
