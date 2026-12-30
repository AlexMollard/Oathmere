"""Guard the production input ownership around ordinary context navigation."""
from pathlib import Path
import unittest
from test_combat_animation_dispatch import method

ROOT = Path(__file__).resolve().parents[2]


class ContextKeyboardDispatchTests(unittest.TestCase):
    def test_menu_selection_precedes_hover_and_closes_before_action(self):
        inventory = ROOT / "game/scripts/OathmereInventory.cs"
        handle = method(inventory, "private bool HandleItemInput(")
        self.assertLess(handle.index("HandleContextKeyboard()"), handle.index("UpdateContextHover();"))
        keys = method(inventory, "private bool HandleContextKeyboard(")
        self.assertIn("MenuAction action=contextActions[selected];CloseContext();RunMenuAction(action);", keys)
        opening = method(inventory, "private void OpenContext(")
        self.assertIn("Ui.ClearFocus();UpdateContextHover();", opening)

    def test_existing_chat_map_camera_context_ownership_is_preserved(self):
        update = method(ROOT / "game/scripts/OathmereClient.cs", "public override void OnUpdate(")
        # The HUD shell runs first, and while the UI is hidden no social or item handler (or social capture) runs.
        self.assertIn("socialInputConsumed=hudViewportChanged || HandleHudShellInput() || !UiHidden && (HandleLevelUpInput() || HandleSocialInput());", update)
        # Social keyboard capture still blocks item input, and item input still gates world clicks.
        self.assertIn("itemInputConsumed=socialInputConsumed || !UiHidden && (SocialKeyboardCaptured || ", update)
        self.assertIn("InventoryUiLogic.WorldInputAllowed(ContextOpen,itemInputConsumed)", update)
        social = method(ROOT / "game/scripts/OathmereSocialUi.cs", "private bool HandleSocialInput(")
        self.assertIn("ChatFocusPolicy focus=new(SocialModalOpen || ContextOpen", social)
        map_input = method(ROOT / "game/scripts/OathmereMap.cs", "private bool HandleMapInput(")
        self.assertIn("if(!ContextOpen && !Ui.IsEditing(nameBox) && Input.IsKeyPressed(Key.M))", map_input)
        camera = method(ROOT / "game/scripts/OathmereClient.cs", "private void UpdateCamera(")
        self.assertIn("if (!ContextOpen && !AppearanceOpen", camera)


if __name__ == "__main__":
    unittest.main()
