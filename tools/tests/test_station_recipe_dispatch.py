"""Pin production station input and exact receipt integration boundaries."""
from pathlib import Path
import unittest
from test_combat_animation_dispatch import method

ROOT = Path(__file__).resolve().parents[2]


class StationRecipeDispatchTests(unittest.TestCase):
    def test_actual_world_input_opens_before_any_station_command(self):
        update = method(ROOT / "game/scripts/OathmereClient.cs", "public override void OnUpdate(")
        ordinary = update.index('else if(hoverCommand=="interact" && TryOpenStationRecipes(hoverTarget))')
        send = update.index('else if (hoverCommand.Length > 0) SendCommand(hoverCommand,hoverTarget);')
        self.assertLess(ordinary, send)
        self.assertLess(update.index("SocialKeyboardCaptured || HandleStationRecipeInput()"), update.index("HandleDialogueInput()"))
        self.assertLess(update.index("PollNetwork(deltaTime);"), update.index("DismissStationRecipeForState();"))

    def test_exact_receipt_is_consumed_before_generic_packet_classification(self):
        receive = method(ROOT / "game/scripts/OathmereClient.cs", "private void Receive(")
        self.assertLess(receive.index("ReadStationRecipeResult(root)"), receive.index("VillageProtocol.Classify"))
        ui = ROOT / "game/scripts/OathmereStationRecipes.cs"
        result = method(ui, "private bool ReadStationRecipeResult(")
        self.assertIn("received==recipePendingSequence", result)
        self.assertIn("RecipeOpen && RecipePending", result)
        close = method(ui, "private void CloseStationRecipes(")
        self.assertIn("recipePendingSequence=0", close)
        self.assertNotIn("SendCommand", close)

    def test_measurement_uses_current_font_before_pagination(self):
        update = method(ROOT / "game/scripts/OathmereStationRecipes.cs", "private void UpdateStationRecipeHud(")
        self.assertLess(update.index("Ui.SetFontSize(recipeBody,layout.Font)"), update.index("StationRecipeUiLogic.Pages"))


if __name__ == "__main__":
    unittest.main()
