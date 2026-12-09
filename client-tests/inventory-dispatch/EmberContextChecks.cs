using System.Numerics;
using AetherCore;

public sealed partial class OathmereClient
{
	// Ember forge right-click menu (RsHud): geometry, fonts that draw are the fonts that measure, target-name runs, Drop colour and the scroll footer
	public void CheckEmberContextMenu()
	{
		static void Check(bool ok,string why){if(!ok)throw new Exception("Ember context menu: "+why);}
		// Pure layout: the Ember render of the willow logs menu is 196 x 169, header 28, rows 35
		ContextMenuLayout item=InventoryUiLogic.ContextPanel(new(400,300),4,new(1280,720));
		Check(item.Panel==new Vector4(400,300,196,28+4*35) && item.HeaderHeight==28 && item.RowHeight==35 && item.VisibleRows==4 && item.FooterHeight==0,"item menu panel, header and row geometry");
		Check(item.Row(1)==new Vector4(400,300+28+35,196,35),"rows span the panel width");
		Check(InventoryUiLogic.ContextPanel(new(400,300),4,new(1280,720),196,2,1,0,2).HeaderHeight==28+15+4+32,"wrapped title and hint rows grow the header");
		Check(InventoryUiLogic.ContextPanel(new(400,300),4,new(1280,720),196,1,2).RowHeight==56,"two-line labels grow every row by one 21 unit line");
		Check(InventoryUiLogic.ContextWidth(1280,50,new[]{100f,60f})==196 && InventoryUiLogic.ContextWidth(1280,300,new[]{100f})==320 && InventoryUiLogic.ContextWidth(1280,50,new[]{2000f})==1264,"width is the 196 floor, the widest text plus padding, or the viewport");
		ContextMenuLayout clamped=InventoryUiLogic.ContextPanel(new(1270,715),4,new(1280,720));
		Check(clamped.Panel.X+clamped.Panel.Z<=1277 && clamped.Panel.Y+clamped.Panel.W<=717 && InventoryUiLogic.ContextPanel(new(-9,-9),4,new(1280,720)).Panel.X==3,"placement clamps to the viewport with the ring inside it");
		Check(InventoryUiLogic.ContextTargetRun("Use Willow logs -> Willow",new[]{"Use Willow logs -> Willow"},"Willow") is (19,6),"the target is the label's last occurrence, not the item name");
		ContextMenuLayout scrolled=InventoryUiLogic.ContextPanel(new(100,10),22,new(1280,720),196,1,1,3);
		Check(scrolled.FooterHeight==20 && scrolled.Scroll==3&& scrolled.VisibleRows<22 && scrolled.Panel.W==scrolled.HeaderHeight+scrolled.VisibleRows*scrolled.RowHeight+20,"overflowing menu reserves the scroll footer");
		// Target runs are UTF-8 byte ranges into the wrapped, joined label
		string label="Use Willow logs -> Oak tree";
		Check(InventoryUiLogic.ContextTargetRun(label,new[]{label},"Oak tree") is (19,8),"target run in a single line");
		Check(InventoryUiLogic.ContextTargetRun("Use Willow logs on Oak tree",new[]{"Use Willow logs on Oak","tree"},"Oak tree") is (19,8),"target split across a wrap covers the break");
		Check(InventoryUiLogic.ContextTargetRun("Parler à Élowen",new[]{"Parler à Élowen"},"Élowen") is (10,7),"non-ASCII names use byte offsets");
		Check(InventoryUiLogic.ContextTargetRun("Parler à Élowen",new[]{"Parler à","Élowen"},"Élowen") is (10,7),"non-ASCII target on a wrapped line");
		Check(InventoryUiLogic.ContextTargetRun("Use  -> Wren",new[]{"Use  -> Wren"},"Wren") is (11,4),"an item icon token counts its three UTF-8 bytes before the target");
		Check(InventoryUiLogic.ContextTargetRun("Examine","Examine".Split(' '),"Willow logs")==null && InventoryUiLogic.ContextTargetRun("Examine",new[]{"Examine"},"")==null,"labels without the target stay plain");
		Check(ContextRowColor("drop",1)==HudTheme.Error && ContextRowColor("drop",0)==HudTheme.Error,"Drop stays red, even as the default row");
		Check(ContextRowColor("cancel",3)==HudTheme.Muted && ContextRowColor("use",0)==HudTheme.TextBright && ContextRowColor("examine",2)==HudTheme.MenuText,"default, regular and Cancel row colours");
		// The actual menu
		Connected=itemHudReady=recordContextCommands=true;connection=new();canvas=Ui.CreateCanvas();BuildItemHud();
		Input.Left=Input.Right=Input.Held=Input.Released=Input.Escape=Input.K=Input.J=false;Input.ScrollDelta=Vector2.Zero;Input.PressedKeys.Clear();Ui.Editing=false;
		HudWidth=1280;HudHeight=720;Input.MousePosition=new(300,200);
		Entity probe=new(Ui.NextId++);
		float Probe(string font,float size,float spacing,string text){Ui.SetFont(probe,font);Ui.SetFontSize(probe,size);Ui.SetTextLetterSpacing(probe,spacing);return Ui.MeasureTextWidth(probe,text);}
		string longTitle="Willow logs of the northern willow grove";
		string wide="Use Willow logs on the Northern forge anvil station";
		Ui.RunColors.Clear();
		OpenContext(longTitle,new(){new(wide,"use","log",4),new("Drop one","drop","log"),new("Examine","examine","log"),new("Cancel","cancel")});
		float expectTitle=Probe(HudTheme.HeadingFont,12,12*HudTheme.LabelTracking,longTitle)+20,expectRow=Probe(HudTheme.SemiBoldFont,15,0,wide)+20;
		Check(MathF.Abs(ContextWidth-MathF.Max(expectTitle,expectRow)*HudScale)<.01f,"menu width measures the tracked heading and the SemiBold default row");
		Check(expectRow>Probe(HudTheme.BodyFont,15,0,wide)+20,"the default row measures wider than it would in Regular");
		Check(ContextHeaderHeight==28*HudScale && ContextRowHeight==35*HudScale,"exported header and row geometry match the layout");
		CloseContext();
		OpenContext("Willow logs",new(){new("Use","select","log"),new("Drop one","drop","log"),new("Examine","examine","log"),new("Cancel","cancel")});
		Check(ContextWidth==196*HudScale && ContextHeight==(28+4*35)*HudScale && ContextHeaderHeight==28*HudScale && ContextRowHeight==35*HudScale,"willow logs menu is the mockup's 196 x 168 with 28 header and 35 rows");
		Check(Ui.RunColors.Count==0,"labels without the target name carry no colour runs");
		Check(Ui.Spacings.Values.Any(value=>MathF.Abs(value-12*HudTheme.LabelTracking)<.001f),"header is tracked 0.12em at 12");
		Check(Ui.Fonts[tooltipText.Id]==HudTheme.BodyFont && Ui.Spacings[tooltipTitle.Id]==0 && Ui.FontSizes[tooltipText.Id]==14 && Ui.FontSizes[tooltipTitle.Id]==16,"measuring leaves the tooltip fonts as it found them");
		Check(contextHover.ActiveInHierarchy,"the default row is tinted at rest");
		CloseContext();
		// Target colouring on the one real label shape: "Use <item> -> <target>"
		OpenContext("Oak tree",new(){new("Use Willow logs -> Oak tree","use","log",4),new("Chop","gather"),new("Examine","world-examine","A tree."),new("Cancel","cancel")});
		Check(Ui.RunColors.Count==1 && Ui.RunColors.Values.Single().Single()==new TextColorRun(19,8,HudTheme.ItemOrange),"only the label holding the target colours it, in the item orange");
		CloseContext();
		// Keyboard selection moves the tint and the scroll footer shows with long menus
		var many=new List<MenuAction>();for(int i=0;i<22;i++)many.Add(new("Craft "+i,"work","bar",601));many.Add(new("Cancel","cancel"));
		Input.MousePosition=new(300,10);OpenContext("Anvil",many);
		Check(ContextVisibleRows<many.Count && contextRect.W==contextHeaderHeight+ContextVisibleRows*contextRowHeight+InventoryUiLogic.ContextFooterHeight,"station menu with many recipes reserves the footer");
		Input.PressedKeys.Add(Key.End);HandleItemInput();Input.PressedKeys.Clear();
		Check(ContextSelectedIndex==many.Count-1 && ContextScroll+ContextVisibleRows==many.Count,"End selects the last action and scrolls it into view");
		CloseContext();
		Console.WriteLine("Ember context menu geometry, measured fonts, target runs, Drop colour and scroll footer checks passed.");
	}
}
