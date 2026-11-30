#!/usr/bin/env python3
"""Portable Oathmere build entry point. Python standard library only."""
import argparse
import json
import os
from pathlib import Path
import subprocess
import sys
import uuid

ROOT = Path(__file__).resolve().parents[1]
WINDOWS = os.name == "nt"


def executable(build, subdirectory, name, configuration):
    suffix = ".exe" if WINDOWS else ""
    candidates = [build / subdirectory / configuration / (name + suffix), build / subdirectory / (name + suffix)]
    return next((path for path in candidates if path.is_file()), candidates[0] if WINDOWS else candidates[1])


def make_plan(args):
    engine = Path(args.engine_dir).resolve()
    engine_build = Path(args.engine_build).resolve() if args.engine_build else engine / "build" / args.engine_preset
    server_build = Path(args.server_build).resolve()
    tool = Path(args.project_tool).resolve() if args.project_tool else executable(engine_build, "src/app", "aether-project", args.engine_config)
    environment = {"AETHER_REPO": str(engine), "AETHER_BUILD_DIR": str(engine_build), "AETHER_PROJECT_TOOL": str(tool),
                   "AetherCoreRoot": str(engine)}
    packer = executable(engine_build, "tools", "AssetPacker", args.engine_config)
    # Respect explicit toolchain overrides supplied by the operator.
    environment["AETHER_WEB_ASSETPACKER"] = os.environ.get("AETHER_WEB_ASSETPACKER", str(packer))
    plan = {"cwd": str(ROOT), "commands": [], "environment": environment}
    if args.action == "build-server":
        configure = ["cmake", "-S", str(ROOT), "-B", str(server_build), "-DBUILD_TESTING=ON"]
        if not (server_build / "CMakeCache.txt").exists():
            configure += ["-G", "Visual Studio 18 2026", "-A", "x64"] if WINDOWS else ["-G", "Ninja"]
        if not WINDOWS:
            configure += ["-DCMAKE_BUILD_TYPE=" + args.server_config]
        if args.dependency_dir:
            configure += ["-DOATHMERE_DEPENDENCY_DIR=" + str(Path(args.dependency_dir).resolve())]
        plan["commands"] = [configure, ["cmake", "--build", str(server_build), "--config", args.server_config, "--parallel", str(args.jobs), "--target", "OathmereServer", "OathmereServerTests", "OathmereInventoryTests", "OathmereProbe"]]
    elif args.action == "build-engine":
        plan["cwd"] = str(engine)
        configure = ["cmake", "--preset", args.engine_preset, "-B", str(engine_build)]
        if not WINDOWS:
            configure += ["-DCMAKE_BUILD_TYPE=" + args.engine_config]
        plan["commands"] = [configure,
                            ["cmake", "--build", str(engine_build), "--config", args.engine_config, "--parallel", str(args.jobs), "--target", "Editor", "GameRuntime", "aether-project", "AssetPacker", "NetGateway"]]
    elif args.action == "test":
        plan["commands"] = [["ctest", "--test-dir", str(server_build), "-C", args.server_config, "--output-on-failure"],
                            ["dotnet", "run", "--project", str(ROOT / "client-tests"), "--configuration", "Release"],
                            ["dotnet", "run", "--project", str(ROOT / "animation-tests"), "--configuration", "Release"],
                            ["dotnet", "run", "--project", str(ROOT / "client-tests/avatar-adapter"), "--configuration", "Release"],
                            ["dotnet", "run", "--project", str(ROOT / "client-tests/inventory-dispatch/InventoryDispatchTests.csproj")],
                            ["dotnet", "run", "--project", str(ROOT / "client-tests/social-ui/SocialUiTests.csproj")],
                            [sys.executable, "-m", "unittest", "tools.tests.test_qualification_projection"],
                            ["dotnet", "run", "--project", str(ROOT / "client-tests/hud-skins/HudSkinTests.csproj")],
                            ["dotnet", "run", "--project", str(ROOT / "client-tests/connection-recovery/ConnectionRecoveryTests.csproj")],
                            [sys.executable, "-m", "unittest", "tools.tests.test_world", "tools.tests.test_terrain", "tools.tests.test_countryside", "tools.tests.test_lived_world", "tools.test_generate_characters", "tools.tests.test_adventure_art", "tools.tests.test_progression_art", "tools.tests.test_import_kaykit", "tools.tests.test_import_modular_characters", "tools.tests.test_world_textures", "tools.tests.test_texture_audit", "tools.tests.test_metric_world", "tools.tests.test_house_interiors", "tools.tests.test_qualification_navigation", "tools.tests.test_presentation", "tools.tests.test_shore_presentation", "tools.tests.test_adventure_animation_evidence"]]
        plan["commands"].insert(-1,["dotnet", "run", "--project", str(ROOT / "client-tests/harvest-visuals"), "--configuration", "Release"])
        plan["commands"][-1].extend(["tools.tests.test_world_density", "tools.tests.test_tree_interactions", "tools.tests.test_interaction_bounds", "tools.tests.test_ground_grass", "tools.tests.test_anchor_boulders", "tools.tests.test_canopy_meshes", "tools.tests.test_woodland_materials", "tools.tests.test_import_kenney_nature", "tools.tests.test_geometry_lod", "tools.tests.test_surface_seams", "tools.tests.test_creature_rig"])
        plan["commands"][-1].append("tools.tests.test_ui_item_icons")
        plan["commands"][-1].extend(["tools.tests.test_warden_arena", "tools.tests.test_art_accessor_validation", "tools.tests.test_workshop_cutaway", "tools.tests.test_workshop_qualification"])
        plan["commands"].append([sys.executable, "-m", "unittest", "discover", "-s", "tools/tests", "-p", "test_*_dispatch.py"])
        plan["commands"].append(["dotnet", "run", "--project", str(ROOT / "client-tests/slime-visuals"), "--configuration", "Release"])
    elif args.action == "editor":
        plan["cwd"] = str(engine_build)
        plan["commands"] = [[str(executable(engine_build, "src/app", "Editor", args.engine_config)), "--project", str(ROOT / "game")]]
        plan["detached"] = True
    else:
        request = {"project": str(ROOT / "game"), "operation": "inspect" if args.action == "inspect" else "publish",
                   "target": "web" if args.action == "publish-web" else "desktop", "timeoutMs": args.timeout_ms}
        plan["request"] = request
        request_path = ROOT / "logs/build" / "request.json"
        plan["commands"] = [[os.environ.get("AETHER_PYTHON", sys.executable), str(engine / "tools/project/gameplay_jobs.py"), "--repo", str(engine), "start", "--request", str(request_path), "--wait"]]
    return plan


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("action", choices=("inspect", "build-engine", "build-server", "test", "publish-web", "publish-native", "editor"))
    parser.add_argument("--engine-dir", default=str(ROOT / "engine/AetherCore"))
    parser.add_argument("--engine-build", default="")
    parser.add_argument("--engine-preset", default="vs2026-msvc" if WINDOWS else "linux-clang")
    parser.add_argument("--engine-config", "--configuration", default="Debug")
    parser.add_argument("--server-config", default="Release")
    parser.add_argument("--server-build", default=str(ROOT / "out" / ("server-win" if WINDOWS else "server-linux")))
    parser.add_argument("--dependency-dir", default="")
    parser.add_argument("--project-tool", default="")
    parser.add_argument("--timeout-ms", type=int, default=600000)
    parser.add_argument("--jobs", type=int, default=8, help="Maximum parallel native build jobs")
    parser.add_argument("--dry-run", action="store_true", help="Print resolved commands and paths without starting a process")
    args = parser.parse_args()
    if args.jobs < 1 or not 100 <= args.timeout_ms <= 600000:
        parser.error("--jobs must be positive and --timeout-ms must be 100..600000")
    plan = make_plan(args)
    if args.dry_run:
        print(json.dumps(plan, indent=2))
        return 0
    environment = {**os.environ, **plan["environment"]}
    try:
        if "request" in plan:
            pipeline = Path(plan["commands"][0][1])
            if not pipeline.is_file():
                raise ValueError(f"Engine gameplay pipeline is missing: {pipeline}; initialize engine/AetherCore or supply --engine-dir")
            if not Path(environment["AETHER_PROJECT_TOOL"]).is_file():
                raise ValueError(f"Engine project tool is missing: {environment['AETHER_PROJECT_TOOL']}; use build-engine or supply --engine-build/--configuration/--project-tool")
            if args.action == "publish-web":
                version = subprocess.run([plan["commands"][0][0], "-c", "import sys; print(sys.version_info.major * 100 + sys.version_info.minor)"], capture_output=True, text=True, check=True)
                if int(version.stdout.strip()) < 312:
                    raise ValueError("Web publishing requires Python 3.12 or newer; invoke this script with it or set AETHER_PYTHON to its executable")
            request_path = ROOT / "logs/build" / (str(uuid.uuid4()) + ".json")
            request_path.parent.mkdir(parents=True, exist_ok=True)
            request_path.write_text(json.dumps(plan["request"], indent=2), encoding="utf-8")
            plan["commands"][0][-2] = str(request_path)
        if args.action == "build-engine" and not (Path(args.engine_dir) / "CMakeLists.txt").is_file():
            raise ValueError("Engine CMakeLists.txt is missing; initialize engine/AetherCore or supply --engine-dir")
        if plan.get("detached"):
            if not Path(plan["commands"][0][0]).is_file():
                raise ValueError(f"Editor is missing: {plan['commands'][0][0]}; use build-engine or supply --engine-build/--configuration")
            log_dir = ROOT / "logs/editor"
            log_dir.mkdir(parents=True, exist_ok=True)
            with (log_dir / "editor.log").open("ab") as log:
                process = subprocess.Popen(plan["commands"][0], cwd=plan["cwd"], env=environment,
                    stdin=subprocess.DEVNULL, stdout=log, stderr=subprocess.STDOUT,
                    creationflags=(subprocess.DETACHED_PROCESS | subprocess.CREATE_NO_WINDOW) if WINDOWS else 0,
                    start_new_session=not WINDOWS)
            print(json.dumps({"pid": process.pid, "log": str(log_dir / "editor.log")}))
        else:
            for command in plan["commands"]:
                subprocess.run(command, cwd=plan["cwd"], env=environment, check=True)
        return 0
    except (OSError, ValueError, subprocess.CalledProcessError) as error:
        print(f"Oathmere {args.action} failed: {error}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    raise SystemExit(main())
