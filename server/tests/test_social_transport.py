"""Exercise reliable social delivery against a fresh owned ENet server."""
import argparse
import json
import os
from pathlib import Path
import socket
import subprocess
import tempfile
import time
import unittest

parser = argparse.ArgumentParser()
parser.add_argument('--server', required=True)
parser.add_argument('--probe', required=True)
parser.add_argument('--world', required=True)
parser.add_argument('--recipes', action='store_true')
args, remaining = parser.parse_known_args()


class SocialTransport(unittest.TestCase):
    def test_reliable_chat_party_privacy_and_social_error(self):
        with tempfile.TemporaryDirectory(prefix='oathmere social transport ') as temporary:
            root = Path(temporary)
            with socket.socket(socket.AF_INET, socket.SOCK_DGRAM) as endpoint:
                endpoint.bind(('127.0.0.1', 0))
                port = endpoint.getsockname()[1]
            stop = root / 'stop'
            world_file = args.world
            if args.recipes:
                # Geometry-only test arena: all inventory is still earned via
                # ordinary gather commands against the real authoritative world.
                world = json.loads(Path(args.world).read_text())
                world.update(buildings=[], water=[], scenery=[], residents=[], spawn={'x': .5, 'z': .5})
                world.pop('localStories', None)
                world['guide'].update(x=.5, z=.5)
                world['slime'].update(x=20.5, z=20.5)
                world['warden'].update(x=25.5, z=25.5)
                for station in world['stations']: station.update(x=.5, z=.5)
                world['resources'] = [dict(id=1, kind='tree', x=.5, z=1.5, capacity=1, respawnSeconds=30),
                                      dict(id=2, kind='ore', x=1.5, z=.5, capacity=2, respawnSeconds=30)]
                world_file = str(root / 'recipe-world.json')
                Path(world_file).write_text(json.dumps(world))
            with (root / 'server.log').open('wb') as log:
                server = subprocess.Popen([args.server, '--world', world_file, '--data-dir', str(root / 'data'),
                                           '--port', str(port), '--stop-file', str(stop), '--run-seconds', '15'],
                                          stdin=subprocess.DEVNULL, stdout=log, stderr=subprocess.STDOUT,
                                          creationflags=subprocess.CREATE_NO_WINDOW if os.name == 'nt' else 0)
                try:
                    deadline = time.monotonic() + 8
                    while b'Oathmere listening on ' not in (root / 'server.log').read_bytes():
                        self.assertIsNone(server.poll(), 'Owned social server exited during startup')
                        self.assertLess(time.monotonic(), deadline, 'Owned social server readiness timeout')
                        time.sleep(.05)
                    probe = subprocess.run([args.probe, '--host', '127.0.0.1', '--port', str(port), '--clients', '2', '--seconds', '8' if args.recipes else '5', '--recipes' if args.recipes else '--social'],
                                           capture_output=True, text=True, timeout=12)
                    self.assertEqual(probe.returncode, 0, probe.stdout + probe.stderr)
                    report = json.loads(probe.stdout)
                    if args.recipes: print(json.dumps({'ordinaryRecipeTransport': report}, separators=(',', ':')))
                    self.assertTrue(report['passed'])
                    self.assertEqual(report['gameplayStage'], 7 if args.recipes else 6)
                    self.assertEqual(report['peakVisible'], 2)
                    self.assertGreater(report['snapshots'], 100)
                    self.assertFalse(report['firstPlayerQuest'])
                finally:
                    stop.touch()
                    try:
                        server.wait(timeout=8)
                    except subprocess.TimeoutExpired:
                        server.kill()
                        server.wait(timeout=3)
                self.assertEqual(server.returncode, 0)


if __name__ == '__main__':
    unittest.main(argv=[__file__, *remaining])
