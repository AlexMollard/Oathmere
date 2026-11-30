"""Exercise page-launch option forwarding without starting a server or browser."""
from contextlib import redirect_stderr
from io import StringIO
from pathlib import Path
from types import SimpleNamespace
import sys
import unittest
from unittest.mock import MagicMock, patch

TOOLS = Path(__file__).resolve().parents[1]
with patch.object(sys, "path", [str(TOOLS), *sys.path]):
    import qualify_ui_page


class CharacterQualificationOptionsTests(unittest.TestCase):
    def invoke(self, options):
        args = ["qualify_ui_page.py", "--web-root", ".", "--layout-scripts", ".", "--report-dir", ".", *options]
        with patch.object(sys, "argv", args), patch.object(qualify_ui_page, "runtime_project_source", return_value="fixture"), patch.object(qualify_ui_page.http.server, "ThreadingHTTPServer", return_value=MagicMock()), patch.object(qualify_ui_page.threading, "Thread"), patch.object(qualify_ui_page.subprocess, "run", return_value=SimpleNamespace(returncode=0)) as run:
            self.assertEqual(qualify_ui_page.main(), 0)
            return run.call_args.kwargs["env"]

    def test_action_scope_and_dpr_are_forwarded_without_launch(self):
        for action in ("mine", "chop", "both"):
            environment = self.invoke(["--route", "characters", "--character-action", action])
            self.assertEqual(environment["OATHMERE_CHARACTER_ACTION"], action)
            self.assertEqual(environment["OATHMERE_CHARACTERS_ONLY"], "1")
            self.assertEqual(environment["OATHMERE_DEVICE_SCALE_FACTOR"], "2")
            self.assertEqual(environment["OATHMERE_CHARACTER_VIEW"], "rear")
        self.assertEqual(self.invoke(["--route", "characters"])["OATHMERE_CHARACTER_ACTION"], "both")
        self.assertEqual(self.invoke(["--route", "characters", "--character-view", "front"])["OATHMERE_CHARACTER_VIEW"], "front")
        for density in (1, 2):
            environment = self.invoke(["--route", "characters", "--dpr", str(density)])
            self.assertEqual(float(environment["OATHMERE_DEVICE_SCALE_FACTOR"]), density)

    def test_other_routes_do_not_inherit_character_selection(self):
        with patch.dict(qualify_ui_page.os.environ, {"OATHMERE_CHARACTER_ACTION": "mine", "OATHMERE_CHARACTER_VIEW": "front"}):
            environment = self.invoke(["--route", "skills"])
            self.assertNotIn("OATHMERE_CHARACTER_ACTION", environment)
            self.assertNotIn("OATHMERE_CHARACTER_VIEW", environment)

    def test_invalid_action_fails_before_server_or_subprocess(self):
        with patch.object(sys, "argv", ["qualify_ui_page.py", "--web-root", ".", "--layout-scripts", ".", "--report-dir", ".", "--character-action", "attack"]), patch.object(qualify_ui_page.subprocess, "run") as run, patch.object(qualify_ui_page.http.server, "ThreadingHTTPServer") as server, redirect_stderr(StringIO()):
            with self.assertRaises(SystemExit) as error:
                qualify_ui_page.main()
            self.assertEqual(error.exception.code, 2)
            run.assert_not_called()
            server.assert_not_called()


if __name__ == "__main__":
    unittest.main()
