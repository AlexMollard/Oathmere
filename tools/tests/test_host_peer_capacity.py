import argparse
from pathlib import Path
from types import SimpleNamespace
import unittest
from unittest.mock import patch

from tools import host_world


class HostPeerCapacityTests(unittest.TestCase):
    def parse(self, *arguments):
        parser = argparse.ArgumentParser()
        host_world.options(parser)
        return parser.parse_args(arguments)

    def test_existing_launch_defaults_to_server_default(self):
        self.assertEqual(self.parse().max_peers, 64)

    def test_legacy_argv_uses_default_through_both_real_entrypoints(self):
        legacy = ['--server-port', '27064', '--web-root', 'existing-export']
        for action, entrypoint in [('start', 'start'), ('_serve', 'supervise')]:
            with self.subTest(action=action), patch('sys.argv', ['host_world.py', action, *legacy]), \
                    patch.object(host_world, entrypoint) as launch:
                self.assertEqual(host_world.main(), 0)
                args = launch.call_args.args[0]
                self.assertEqual(args.max_peers, 64)
                self.assertEqual(args.server_port, 27064)
                if action == 'start':
                    self.assertEqual(launch.call_args.args[1], legacy)

    def test_non_integer_option_rejected(self):
        with self.assertRaises(SystemExit):
            self.parse('--max-peers', '1.5')

    def test_invalid_capacity_rejected_before_launch(self):
        for value in (0, -1, 129):
            with self.subTest(value=value), self.assertRaisesRegex(ValueError, 'Peer limit must be 1..128'):
                host_world.resolved_options(self.parse('--max-peers', str(value)))

    def test_recorded_world_command_forwards_exact_capacity(self):
        for value in (1, 2, 64, 128):
            args = SimpleNamespace(server=Path('server.exe'), world_file=Path('frozen.json'),
                data_dir=Path('private'), server_port=27064, bind='127.0.0.1', max_peers=value)
            command = host_world.world_command(args, Path('private/stop'))
            self.assertEqual(command, ['server.exe', '--world', 'frozen.json', '--data-dir', 'private',
                '--port', '27064', '--stop-file', str(Path('private/stop')), '--bind', '127.0.0.1',
                '--max-peers', str(value)])


if __name__ == '__main__':
    unittest.main()
