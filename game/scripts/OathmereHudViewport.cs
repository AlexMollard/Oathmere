using System.Numerics;
using AetherCore;

public sealed partial class OathmereClient
{
	public float ScreenWidth=1280,ScreenHeight=720,HudScale=1;
	private HudViewport hudViewport=HudViewport.FromScreen(new(1280,720));
	private bool hudViewportChanged;
	private bool CompactFullModal=>CompactHud && (RecipeOpen || SkillsOpen || JournalOpen || DialogueCoversHud || GearOpen || AppearanceOpen || SuppliesOpen || SessionOpen || MapExpanded);
	private bool CompactOverlay=>CompactHud && (BackpackOpen || CompactFullModal);
	private void UpdateDockVisibility()
	{
		bool visible=!CompactOverlay;
		SetHudActive(vitalsPanel,visible);playerNameText.SetActive(visible);healthText.SetActive(visible);weaponIcon.SetActive(visible && EquippedWeapon.Length>0);
		SetHudActive(healthTrack,visible);SetHudActive(healthFill,visible);SetHudActive(weaponSocket,visible);
		bool objective=visible && !HudLayout.Calculate(HudWidth,HudHeight).Tiny && !(CompactHud && ActivityExpanded);
		SetHudActive(topPanel,objective);titleText.SetActive(objective);SetHudActive(adventurePanel,objective);SetTrackerActive(objective);statusText.SetActive(visible && !(HudLayout.Calculate(HudWidth,HudHeight).Tiny && ActivityExpanded));
		foreach(Entity tab in new[]{bagToggle,skillsToggle,journalToggle,gearToggle})SetHudActive(tab,!CompactFullModal && !MapExpanded);
		// The Gear board's own item card stays: it belongs to the modal and is placed clear of its slot
		if(CompactFullModal){hoverText.SetActive(false);SetHudActive(tooltipPanel,false);tooltipTitle.SetActive(false);tooltipText.SetActive(false);tooltipCanvas.SetActive(GearCard.Length>0);}
	}
	private void PrioritizeCompactDanger()
	{
		// A compact conversation no longer hides the HUD, but the warden's windup still closes it
		if(!(CompactFullModal || CompactHud && DialogueOpen) || !WardenLocalThreat || WardenAttackPhase!="windup")return;
		if(DialogueOpen){if(storyPending>0)SendCommand("stop");CloseDialogue();}
		SessionOpen=false;BackpackOpen=false;CloseStationRecipes();ResetWardrobe();SetMapExpanded(false);SetSkillsOpen(false);Ui.ClearFocus();
	}
	private Vector2 HudPointer=>hudViewport.ScreenToCanvas(Input.MousePosition);
	private Vector2 HudScreen(Vector2 point)=>hudViewport.CanvasToScreen(point);
	private Vector4 HudScreen(Vector4 rect)=>hudViewport.CanvasToScreen(rect);
	private void ConfigureHudCanvas(Entity target)
	{
		if(target.IsValid)Ui.SetCanvasScaling(target,UiScaleMode.ScaleWithReference,hudViewport.Size);
	}
	private void RefreshHudViewport()
	{
		if(hudViewportChanged)contextClosedForResize=false;
		hudViewportChanged=false;
		Vector2 size=Ui.GetCanvasSize(canvas)*Ui.GetCanvasScale(canvas);
		if(size.X<=0 || size.Y<=0 || !float.IsFinite(size.X) || !float.IsFinite(size.Y))return;
		HudViewport next=HudViewport.FromScreen(size,Ui.GetDisplayScale());
		if(next.SameLayout(hudViewport))return;
		hudViewportChanged=true;
		CancelInventoryGesture();
		if(ContextOpen){CloseContext();contextClosedForResize=true;}
		hudViewport=next;ScreenWidth=size.X;ScreenHeight=size.Y;HudScale=next.Scale;
		ConfigureHudCanvas(canvas);ConfigureHudCanvas(dialogueCanvas);ConfigureHudCanvas(dialogueBackdrop);ConfigureHudCanvas(tooltipCanvas);ConfigureHudCanvas(iconTipCanvas);ConfigureHudCanvas(appearanceCanvas);ConfigureHudCanvas(hiddenCanvas);
		minimapLayoutWidth=0;dialogueLayoutWidth=-1;skillHudState=null;
		LayoutHud(next.Size.X,next.Size.Y);
	}
}
