"""Qualify a published UI through a temporary page and an existing QA gateway."""
import argparse
import functools
import http.server
import os
from pathlib import Path
import subprocess
import threading

from host_world import StaticHandler, runtime_project_source


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--web-root", type=Path, required=True)
    parser.add_argument("--layout-scripts", type=Path, required=True)
    parser.add_argument("--world", type=Path, help="Frozen authored world matching this candidate")
    parser.add_argument("--report-dir", type=Path, required=True)
    parser.add_argument("--port", type=int, default=18995)
    parser.add_argument("--gateway", default="ws://127.0.0.1:18794/net")
    parser.add_argument("--server-port", type=int, default=27059)
    parser.add_argument("--dpr", type=float, default=None)
    parser.add_argument("--scale", default="reference")
    parser.add_argument("--route", choices=("skills", "backpack", "hud", "social", "panels", "equipment", "characters", "combat", "tiny", "camera", "adventure", "workshop", "recipes"), default="skills")
    parser.add_argument("--character-action", choices=("mine", "chop", "both"), default="both")
    parser.add_argument("--character-view", choices=("front", "rear"), default="rear")
    args = parser.parse_args()
    root = Path(__file__).resolve().parents[1]
    source = runtime_project_source(args.web_root, args.gateway, "oathmere-local", args.server_port)
    handler = functools.partial(StaticHandler, directory=str(args.web_root.resolve()), project_source=source)
    environment = os.environ.copy()
    environment.pop("OATHMERE_PANELS_EQUIPMENT_ONLY", None)
    environment.pop("OATHMERE_CHARACTER_ACTION", None)
    environment.pop("OATHMERE_CHARACTER_VIEW", None)
    for key in ("OATHMERE_ADVENTURE_ONLY", "OATHMERE_SKILLS_ONLY", "OATHMERE_SKILLS_UI_ONLY", "OATHMERE_BACKPACK_ONLY", "OATHMERE_BACKPACK_UI_ONLY", "OATHMERE_HUD_ONLY", "OATHMERE_SOCIAL_UI_ONLY", "OATHMERE_PANELS_UI_ONLY", "OATHMERE_CHARACTERS_ONLY", "OATHMERE_COMBAT_ONLY", "OATHMERE_TINY_UI_ONLY", "OATHMERE_CAMERA_ONLY", "OATHMERE_NETWORK_CHECKS", "OATHMERE_EXPECT_NATIVE"):
        environment.pop(key, None)
    environment.pop("OATHMERE_WORKSHOP_ONLY", None)
    environment.pop("OATHMERE_RECIPES_ONLY", None)
    route = {"skills": "OATHMERE_SKILLS_UI_ONLY", "backpack": "OATHMERE_BACKPACK_UI_ONLY", "hud": "OATHMERE_HUD_ONLY", "social": "OATHMERE_SOCIAL_UI_ONLY", "panels": "OATHMERE_PANELS_UI_ONLY", "equipment": "OATHMERE_PANELS_UI_ONLY", "characters": "OATHMERE_CHARACTERS_ONLY", "combat": "OATHMERE_COMBAT_ONLY", "tiny": "OATHMERE_TINY_UI_ONLY", "camera": "OATHMERE_CAMERA_ONLY", "adventure": "OATHMERE_ADVENTURE_ONLY", "workshop": "OATHMERE_WORKSHOP_ONLY", "recipes": "OATHMERE_RECIPES_ONLY"}[args.route]
    if args.route == "equipment":
        environment["OATHMERE_PANELS_EQUIPMENT_ONLY"] = "1"
    if args.world is not None:
        environment["OATHMERE_WORLD_FILE"] = str(args.world.resolve())
    if args.route == "characters":
        environment["OATHMERE_CHARACTER_ACTION"] = args.character_action
        environment["OATHMERE_CHARACTER_VIEW"] = args.character_view
    environment.update({route: "1", "OATHMERE_URL": f"http://127.0.0.1:{args.port}/",
                        "OATHMERE_REPORT_DIR": str(args.report_dir.resolve()),
                        "OATHMERE_LAYOUT_SCRIPTS": str(args.layout_scripts.resolve()),
                        "OATHMERE_HUD_SCALE": args.scale, "OATHMERE_DEVICE_SCALE_FACTOR": str(args.dpr if args.dpr is not None else 2 if args.route == "characters" else 1)})
    with http.server.ThreadingHTTPServer(("127.0.0.1", args.port), handler) as server:
        thread = threading.Thread(target=server.serve_forever, daemon=True)
        thread.start()
        try:
            return subprocess.run(["node", str(root / "tools/qualify_browser.mjs")], cwd=root,
                                  env=environment, timeout=600).returncode
        finally:
            server.shutdown()
            thread.join(timeout=5)


if __name__ == "__main__":
    raise SystemExit(main())
