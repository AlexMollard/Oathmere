using System;
using System.Collections.Generic;
using System.Numerics;

public readonly record struct BackpackSlot(string Item,int Count);
public readonly record struct ContextMenuLayout(Vector4 Panel,float HeaderHeight,float RowHeight,int Scroll,int VisibleRows,float FooterHeight)
{
	// Rows span the whole panel (RsHud menu items are full-width buttons); text insets by InventoryUiLogic.ContextPadX.
	public Vector4 Row(int visibleIndex)=>new(Panel.X,Panel.Y+HeaderHeight+visibleIndex*RowHeight,Panel.Z,RowHeight);
}
public readonly record struct BackpackLayout(HudLayout Hud)
{
	public Vector4 Panel=>Hud.Sidebar;
	public float Cell=>Hud.Pitch;
	public float Header=>Hud.Header;
	public float SlotSize=>Hud.SlotSize;
	public Vector4 Slot(int index)=>Hud.Slot(index);
	public Vector4 Weapon=>Hud.Equipment;
	// Ember forge backpack (RsBag) parts, relative to the docked panel the tiers already place.
	public float SlotWidth=>Hud.SlotWidth;
	public float StepX=>Hud.SlotWidth+Hud.SlotGap;
	public float TitleFont=>Hud.Small ? 13 : 14;
	public float FooterFont=>Hud.Compact ? 12 : 13;
	public float CountFont=>Hud.Compact ? 11 : 13;
	public Vector4 TitleRow=>new(Panel.X+HudLayout.BagPad,Panel.Y+(Hud.Small ? 8 : HudLayout.BagPad),Panel.Z-2*HudLayout.BagPad,24);
	public Vector4 Close=>new(TitleRow.X+TitleRow.Z-24,TitleRow.Y,24,24);
	// Rule, gap, title, gap, rule, then the close button: the title is centred between the row start and the close.
	public Vector4 Title(float textWidth)
	{
		float end=Close.X-8,width=MathF.Min(MathF.Max(0,textWidth),end-TitleRow.X);
		return new(TitleRow.X+(end-TitleRow.X-width)/2,TitleRow.Y,width,TitleRow.W);
	}
	public Vector4 LeftRule(float textWidth)
	{
		Vector4 title=Title(textWidth);return new(TitleRow.X,TitleRow.Y+TitleRow.W/2,MathF.Max(0,title.X-8-TitleRow.X),1);
	}
	public Vector4 RightRule(float textWidth)
	{
		Vector4 title=Title(textWidth);float start=title.X+title.Z+8,end=Close.X-8;
		return new(start,TitleRow.Y+TitleRow.W/2,MathF.Max(0,end-start),1);
	}
	public float GridBottom=>Slot(27).Y+Slot(27).W;
	public Vector4 Footer=>new(Panel.X+HudLayout.BagPad,GridBottom+MathF.Max(0,(Panel.Y+Panel.W-GridBottom-18)/2),Panel.Z-2*HudLayout.BagPad,18);
	public Vector4 CoinIcon=>new(Footer.X,Footer.Y+1,16,16);
	public Vector4 Coins=>new(Footer.X+20,Footer.Y,Footer.Z*.6f-20,Footer.W);
	public Vector4 Capacity=>new(Footer.X+Footer.Z*.6f,Footer.Y,Footer.Z*.4f,Footer.W);
	public Vector4 PagePrevious=>new(Footer.X,Footer.Y-2,24,22);
	public Vector4 PageNext=>new(Footer.X+Footer.Z-24,Footer.Y-2,24,22);
	public Vector4 PageText=>new(Footer.X+30,Footer.Y,Footer.Z-60,Footer.W);
	// RsBag: a 34 unit icon in a 44 unit well, and the count badge in the top-left corner.
	public Vector4 Icon(int index)
	{
		Vector4 cell=Slot(index);float size=MathF.Round(cell.W*34/44);return new(cell.X+(cell.Z-size)/2,cell.Y+(cell.W-size)/2,size,size);
	}
	public Vector4 Count(int index)
	{
		Vector4 cell=Slot(index);return new(cell.X+4,cell.Y+1,MathF.Max(0,cell.Z-8),16);
	}
}
// RsInventory's use-mode banner: the armed item and an Esc cancel, beneath the XP pill and the combat target frame.
public readonly record struct UsePillLayout(Vector4 Panel,Vector4 Icon,Vector4 Text,Vector4 Cancel)
{
	public const float Height=40,CancelWidth=104,CancelHeight=26;
	public static UsePillLayout For(HudLayout hud,float textWidth)
	{
		// Centred over the world left of the compact backpack sheet, then pushed below whatever top furniture it meets.
		float right=hud.Compact ? hud.Sidebar.X-8 : hud.Width-8,width=MathF.Min(10+28+10+MathF.Max(0,textWidth)+10+CancelWidth+8,right-8);
		Vector4 target=hud.CombatTarget;
		Vector4 panel=new(8+(right-8-width)/2,target.Y+target.W+8,width,Height);
		Vector4[] above={hud.XpPill,target,hud.Vitals,hud.Map,hud.Status,hud.Region,hud.Objective};
		for(bool moved=true;moved;)
		{
			moved=false;
			foreach(Vector4 other in above)if(other.Z>0 && other.W>0 && panel.X<other.X+other.Z && other.X<panel.X+panel.Z && panel.Y<other.Y+other.W && other.Y<panel.Y+panel.W){panel.Y=other.Y+other.W+8;moved=true;}
		}
		Vector4 cancel=new(panel.X+panel.Z-8-CancelWidth,panel.Y+(Height-CancelHeight)/2,CancelWidth,CancelHeight);
		return new(panel,new(panel.X+10,panel.Y+6,28,28),new(panel.X+48,panel.Y,MathF.Max(0,cancel.X-10-panel.X-48),Height),cancel);
	}
}
public static class InventoryUiLogic
{
	public static string EquipmentFeedback(string feedback,Func<string,string?> itemName)
	{
		string prefix=feedback.StartsWith("Equipped ",StringComparison.Ordinal) ? "Equipped " : feedback.StartsWith("Unequipped ",StringComparison.Ordinal) ? "Unequipped " : "";
		if(prefix.Length==0 || !feedback.EndsWith(".",StringComparison.Ordinal))return feedback;
		string id=feedback[prefix.Length..^1];string? name=itemName(id);
		return string.IsNullOrEmpty(name) || name==id ? feedback : prefix+name+".";
	}
	// RsHud right-click menu (docs/ui/ember-forge/mockups/RsHud.dc.html), measured from its Ember render:
	// 196 wide; header 6+15+6 text band plus a 1 border; rows 7+21+7 with Source Sans 3 15; a 3 unit ring drawn outside.
	public const float ContextMinWidth=196,ContextPadX=10,ContextTitleSize=12,ContextTitleLine=15,ContextRowSize=15,ContextRowLine=21,ContextRowPad=7,ContextHintSize=12,ContextHintLine=16,ContextHintGap=4,ContextFooterHeight=20,ContextRing=3;
	public static float ContextHeaderHeight(int titleLines,int hintRows)=>12+ContextTitleLine*Math.Max(1,titleLines)+1+(hintRows>0 ? ContextHintGap+ContextHintLine*hintRows : 0);
	public static float ContextRowHeight(int actionLines)=>2*ContextRowPad+ContextRowLine*Math.Max(1,actionLines);
	// Widest of the 196 minimum, the tracked title and every label as it draws (default row SemiBold), within the viewport.
	public static float ContextWidth(float viewportWidth,float titleWidth,IEnumerable<float> labelWidths)
	{
		float width=MathF.Max(ContextMinWidth,titleWidth+2*ContextPadX);
		foreach(float label in labelWidths)width=MathF.Max(width,label+2*ContextPadX);
		return MathF.Min(width,viewportWidth-16);
	}
	// Hint rows (3 at most) that still leave the actions on screen.
	public static int ContextHintRows(int wanted,float viewportHeight,int titleLines,int actionLines)
		=>Math.Min(wanted,Math.Min(3,Math.Max(0,(int)MathF.Floor((viewportHeight-16-(ContextHeaderHeight(titleLines,0)+ContextHintGap)-ContextRowHeight(actionLines)-ContextFooterHeight-8)/ContextHintLine))));
	// UTF-8 byte range of the last occurrence of target (the label ends with it, "Use X -> target") inside the wrapped label (string.Join("\n",lines)), for Ui.SetTextRunColors.
	public static (int Start,int Length)? ContextTargetRun(string label,IReadOnlyList<string> lines,string target)
	{
		int first=target.Length==0 ? -1 : label.LastIndexOf(target,StringComparison.Ordinal);if(first<0)return null;
		int last=first+target.Length-1,next=0,joined=0,start=-1,end=-1;
		for(int i=0;i<lines.Count;i++)
		{
			int at=label.IndexOf(lines[i],next,StringComparison.Ordinal);if(at<0)at=next;
			if(start<0 && at+lines[i].Length>first)start=joined+Math.Max(0,first-at);
			if(at<=last)end=joined+Math.Min(lines[i].Length,last-at+1);
			next=at+lines[i].Length;joined+=lines[i].Length+1;
		}
		if(start<0 || end<=start)return null;
		string text=string.Join("\n",lines);
		return (System.Text.Encoding.UTF8.GetByteCount(text[..start]),System.Text.Encoding.UTF8.GetByteCount(text[start..end]));
	}
	public static ContextMenuLayout ContextPanel(Vector2 pointer,int rows,Vector2 viewport,float width=ContextMinWidth,int titleLines=1,int actionLines=1,int scroll=0,int hintRows=0)
	{
		float header=ContextHeaderHeight(titleLines,hintRows),row=ContextRowHeight(actionLines);
		int maximum=Math.Max(1,(int)((viewport.Y-16-header)/row));bool more=rows>maximum;float footer=more ? ContextFooterHeight : 0;
		int visible=Math.Min(rows,Math.Max(1,(int)((viewport.Y-16-header-footer)/row)));
		scroll=Math.Clamp(scroll,0,Math.Max(0,rows-visible));
		// The 3 unit ring sits outside the box, so keep the box that far inside the viewport
		Vector4 inner=ClampPopup(pointer-new Vector2(ContextRing,ContextRing),new(MathF.Min(width,viewport.X-16),header+visible*row+footer),viewport-new Vector2(2*ContextRing,2*ContextRing));
		Vector4 panel=new(inner.X+ContextRing,inner.Y+ContextRing,inner.Z,inner.W);
		return new(panel,header,row,scroll,visible,footer);
	}
	public static readonly string[] ItemOrder={"bronze_axe","bronze_pickaxe","bronze_sword","log","ore","coin","copper_bar","copper_sword","bread","tempered_sword","warden_blade","ranger_hood","ranger_body","ranger_legs","ranger_boots",
		"reed_rod","rat_hide","hound_hide","leather","hound_leather","ghoul_tooth","iron_ore","oak_log",
		"raw_minnow","minnow","raw_perch","perch","copper_mace","copper_dagger","copper_axe","copper_pickaxe",
		"copper_shield","copper_helm","copper_body","copper_legs","copper_gauntlets","copper_boots","iron_bar","iron_sword",
		"iron_mace","iron_dagger","iron_axe","iron_pickaxe","iron_shield","iron_helm","iron_body","iron_legs",
		"iron_gauntlets","iron_boots","ranger_gloves","hound_hood","hound_body","hound_legs","hound_gloves","hound_boots",
		"copper_charm","iron_charm",
		"boar_hide","boar_leather","wight_bone","coal","elm_log","fish_stew","raw_pike","pike","raw_boar","roast_boar","pike_pie","bound_rod","elm_rod",
		"steel_bar","steel_sword","steel_mace","steel_dagger","steel_axe","steel_pickaxe","steel_shield","steel_helm","steel_body","steel_legs","steel_gauntlets","steel_boots",
		"boar_hood","boar_body","boar_legs","boar_gloves","boar_boots","steel_charm",
		"knife","needle","tinderbox","arrow_shaft","copper_arrowhead","iron_arrowhead","steel_arrowhead","copper_arrow","iron_arrow","steel_arrow","softwood_bow","oak_bow","elm_bow"};
	public static bool IsKnown(string item) => Array.IndexOf(ItemOrder,item)>=0;
	// Item ids end in what they are; world.json carries the same slot for every item (ItemIconChecks compares them).
	public static string EquipmentSlot(string item)
	{
		if(!IsKnown(item))return "";
		return item[(item.LastIndexOf('_')+1)..] switch
		{
			"sword" or "blade" or "mace" or "dagger" or "axe" or "pickaxe" or "rod" or "bow"=>"weapon","shield"=>"offhand",
			"hood" or "helm"=>"head","body"=>"body","gloves" or "gauntlets"=>"hands","legs"=>"legs","boots"=>"feet","charm"=>"trinket",_=>""
		};
	}
	public static bool IsWeapon(string item) => EquipmentSlot(item)=="weapon";
	public static bool IsEquipment(string item) => EquipmentSlot(item).Length>0;
	// Coins and everything an archer counts in dozens share one slot, as world.json says (ItemIconChecks compares them).
	public static bool Stacks(string item)=>item=="coin" || item=="arrow_shaft" || item.EndsWith("_arrow",StringComparison.Ordinal) || item.EndsWith("_arrowhead",StringComparison.Ordinal);
	public static bool IsFood(string item) => AdventureUiLogic.IsFood(item);
	public static int SlotCount(IReadOnlyDictionary<string,int> inventory)
	{
		long count=0;
		foreach(string item in ItemOrder) if(inventory.TryGetValue(item,out int amount) && amount>0) count+=Stacks(item) ? 1 : amount;
		return (int)Math.Min(int.MaxValue,count);
	}
	public static List<BackpackSlot> Slots(IReadOnlyDictionary<string,int> inventory,int offset=0,int limit=10000)
	{
		List<BackpackSlot> result=new();
		foreach(string item in ItemOrder)
		{
			if (!inventory.TryGetValue(item,out int count) || count<=0) continue;
			int physical=Stacks(item) ? 1 : count;
			if(offset>=physical) {offset-=physical;continue;}
			int take=Math.Min(physical-offset,limit-result.Count);offset=0;
			for(int i=0;i<take;i++) result.Add(new(item,Stacks(item) ? count : 1));
			if(result.Count>=limit) break;
		}
		return result;
	}
	public static List<BackpackSlot> DisplaySlots(IReadOnlyDictionary<string,int> inventory,string[]? placement,int page)
	{
		List<BackpackSlot> result;
		if(placement==null) result=Slots(inventory,page*28,28);
		else if(page==0)
		{
			result=new(28);foreach(string item in placement) result.Add(new(item,item.Length==0 ? 0 : Stacks(item) && inventory.TryGetValue(item,out int amount) ? amount : 1));
		}
		else
		{
			Dictionary<string,int> remaining=new();foreach(var pair in inventory) remaining[pair.Key]=pair.Value;
			foreach(string item in placement) if(item.Length>0 && remaining.TryGetValue(item,out int count)) remaining[item]=Stacks(item) ? 0 : count-1;
			result=Slots(remaining,(page-1)*28,28);
		}
		while(result.Count<28) result.Add(new("",0));return result;
	}
	public static BackpackLayout Layout(float width,float height)
	{
		HudLayout layout=HudLayout.Calculate(width,height);
		return new(layout);
	}
	public static Vector4 ClampPopup(Vector2 pointer,Vector2 popup,Vector2 viewport)
	{
		float width=MathF.Min(popup.X,viewport.X),height=MathF.Min(popup.Y,viewport.Y);
		return new(Math.Clamp(pointer.X,0,MathF.Max(0,viewport.X-width)),Math.Clamp(pointer.Y,0,MathF.Max(0,viewport.Y-height)),width,height);
	}
	public static bool WorldInputAllowed(bool menuOpen,bool consumed) => !menuOpen && !consumed;
	public static bool CloseContextOnResize(bool menuOpen,Vector2 previousSize,Vector2 currentSize) => menuOpen && previousSize!=currentSize;
	public static Vector4 ContextTextRect(Vector4 panel,int row,float header=34,float rowHeight=30)=>row<0 ? new(panel.X+12,panel.Y+6,panel.Z-24,header-10) : new(panel.X+16,panel.Y+header+4+row*rowHeight,panel.Z-32,rowHeight-6);
}
public readonly record struct ItemTextMatch(int Start,int Length,string Item);
// Item icons inside UI text. Each known item owns one private-use codepoint, clear of the OathmereIcons
// font's E000 range, that HUD labels draw as the item's icon (Ui.SetTextInlineImages); hovering one names
// the item. Structured copy writes Token(id) where it used to write the name. Server-authored free text
// goes through Iconize, which swaps whole display names only and never touches the server's data.
public static class ItemIconText
{
	public const char First='';
	// The whole block is reserved, so text from the wire can never smuggle in an icon of its own.
	public const char Last='';
	// Alex: never "logs" alone. The log item's whole display name is the bare word "Logs", so free text
	// keeps it as a word; structured copy ("[log] 0/5") still shows the icon.
	public static readonly string[] FreeTextExcluded={"log"};
	public static string Token(string item){int index=Array.IndexOf(InventoryUiLogic.ItemOrder,item);return index<0 ? "" : ((char)(First+index)).ToString();}
	public static string Item(int codepoint)=>codepoint>=First && codepoint<First+InventoryUiLogic.ItemOrder.Length ? InventoryUiLogic.ItemOrder[codepoint-First] : "";
	public static bool IsReserved(char c)=>c>=First && c<=Last;
	public static string Strip(string text)
	{
		if(text.AsSpan().IndexOfAnyInRange(First,Last)<0)return text;
		var builder=new System.Text.StringBuilder(text.Length);foreach(char c in text)if(!IsReserved(c))builder.Append(c);
		return builder.ToString();
	}
	// World labels draw no images: each token reads as its item's name there.
	public static string Names(string text,Func<string,string> name)
	{
		if(text.AsSpan().IndexOfAnyInRange(First,Last)<0)return text;
		var builder=new System.Text.StringBuilder(text.Length);foreach(char c in text)builder.Append(IsReserved(c) ? name(Item(c)) : c.ToString());
		return builder.ToString();
	}
	// Text from the wire (server messages, chat, names) passes Strip on arrival; Iconize keeps the tokens
	// that client copy already placed.
	public static string Iconize(string text,IReadOnlyDictionary<string,string> names)
	{
		// The server's station receipt names its item by id ("Received copper_bar."): a structured reference
		if(text.StartsWith("Received ",StringComparison.Ordinal) && text.EndsWith('.') && Token(text[9..^1]) is {Length:>0} received)return "Received "+received+".";
		var matches=Matches(text,names);if(matches.Count==0)return text;
		var builder=new System.Text.StringBuilder(text.Length);int at=0;
		foreach(ItemTextMatch match in matches){builder.Append(text,at,match.Start-at).Append(Token(match.Item));at=match.Start+match.Length;}
		return builder.Append(text,at,text.Length-at).ToString();
	}
	// Whole display names and their +s/+es plurals, case-insensitive, whole words, longest name first.
	public static List<ItemTextMatch> Matches(string text,IReadOnlyDictionary<string,string> names)
	{
		List<(string Form,string Item)> forms=new();
		foreach(string item in InventoryUiLogic.ItemOrder)
		{
			if(Array.IndexOf(FreeTextExcluded,item)>=0 || !names.TryGetValue(item,out string? name) || string.IsNullOrWhiteSpace(name))continue;
			forms.Add((name,item));forms.Add((name+"s",item));forms.Add((name+"es",item));
		}
		forms.Sort((a,b)=>b.Form.Length.CompareTo(a.Form.Length));
		static bool Word(char c)=>char.IsLetterOrDigit(c) || c=='_';
		List<ItemTextMatch> found=new();
		for(int i=0;i<text.Length;i++)
		{
			if(i>0 && Word(text[i-1]))continue;
			foreach((string form,string item) in forms)
			{
				int end=i+form.Length;
				if(end>text.Length || end<text.Length && Word(text[end]) || string.Compare(text,i,form,0,form.Length,StringComparison.OrdinalIgnoreCase)!=0)continue;
				found.Add(new(i,form.Length,item));i=end-1;break;
			}
		}
		return found;
	}
}
