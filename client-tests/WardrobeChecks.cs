using System;
using System.Collections.Generic;
using System.Numerics;
public static class WardrobeChecks
{
	private static bool Inside(Vector4 inner,Vector4 outer)=>inner.X>=outer.X-.01f && inner.Y>=outer.Y-.01f && inner.X+inner.Z<=outer.X+outer.Z+.01f && inner.Y+inner.W<=outer.Y+outer.W+.01f;
	private static bool Overlap(Vector4 a,Vector4 b)=>a.Z>0 && a.W>0 && b.Z>0 && b.W>0 && a.X<b.X+b.Z && b.X<a.X+a.Z && a.Y<b.Y+b.W && b.Y<a.Y+a.W;
	// RsGear board at every tier: desktop, 1440p at 125%, compact, small, the 574x323 floor and tiny.
	private static void GearBoard()
	{
		foreach(Vector2 size in new[]{new Vector2(1280,720),new Vector2(2048,1152),new Vector2(1920,1080),new Vector2(1000,700),new Vector2(1136,639),new Vector2(853.3333f,480),new Vector2(640,360),new Vector2(574,323),new Vector2(540,300)})
		{
			HudLayout hud=HudLayout.Calculate(size.X,size.Y);WardrobeLayout l=WardrobeUiLogic.Layout(size.X,size.Y);Vector4 b=l.Board;
			if(b.X<0 || b.Y<0 || b.X+b.Z>size.X || b.Y+b.W>size.Y || b.Z<280 || b.W<280)throw new Exception("Gear board bounds "+size);
			if(b.X+b.Z>hud.Sidebar.X-8+.01f)throw new Exception("Gear board covers the backpack "+size);
			if(!hud.Compact && hud.Sidebar.Y+hud.Sidebar.W-(b.Y+b.W)>.01f)throw new Exception("Desktop board bottom-aligns with the backpack "+size);
			List<Vector4> parts=new(){l.BoardClose,l.StatsColumn,l.DollColumn,l.GearAppearance,l.GearSupplies,l.TryHeading,l.TryHint,l.DollWell,l.DollRing};
			for(int i=0;i<4;i++)parts.Add(l.Stat(i));
			for(int i=0;i<WardrobeLayout.Tries;i++)parts.Add(l.Try(i));
			for(int i=0;i<AvatarRules.Slots.Length;i++){parts.Add(l.Doll(i));parts.Add(l.DollSlotLabel(i));}
			foreach(Vector4 r in parts)if(!Inside(r,b))throw new Exception("Gear part outside its board "+size+" "+r);
			if(Overlap(l.StatsColumn,l.DollColumn))throw new Exception("Stats and doll columns overlap "+size);
			for(int i=0;i<AvatarRules.Slots.Length;i++)
			{
				if(!Inside(l.Doll(i),l.DollWell) || !Inside(l.DollSlotLabel(i),l.DollWell) || l.DollCell<32)throw new Exception("Doll slot leaves its well "+size);
				for(int j=0;j<AvatarRules.Slots.Length;j++)if(i!=j && (Overlap(l.Doll(i),l.Doll(j)) || Overlap(l.DollSlotLabel(i),l.Doll(j))))throw new Exception("Doll slots overlap "+size);
			}
			for(int i=0;i<4;i++)for(int j=i+1;j<4;j++)if(Overlap(l.Stat(i),l.Stat(j)))throw new Exception("Stat tiles overlap "+size);
			for(int i=0;i<WardrobeLayout.Tries;i++)if(Overlap(l.Try(i),l.TryHeading) || Overlap(l.Try(i),l.Stat(3)) || l.Try(i).Y+l.Try(i).W>l.TryHint.Y || l.TrySize<32)throw new Exception("Try cells collide "+size);
			if(l.TryHint.W<(size.Y<320 ? 15 : 28) || l.TryHint.Y+l.TryHint.W>l.GearSupplies.Y)throw new Exception("Try hint has no room "+size);
			if(l.DollWell.Y+l.DollWell.W>l.GearAppearance.Y || l.BoardClose.X<l.Title(40).X+l.Title(40).Z)throw new Exception("Board header or doll overlap their actions "+size);
			if(size==new Vector2(1280,720) && (b.Z!=WardrobeLayout.MockupWidth || b.W!=WardrobeLayout.MockupHeight || !l.StatGrid || l.DollCell!=56 || l.TrySize!=48))throw new Exception("Desktop board must match the RsGear mockup metrics");
			if(size==new Vector2(1280,720))
			{
				// Landmarks from the rendered mockup with WHEN HIT, OUTFIT and Off-hand removed, relative to the board
				Vector4 At(Vector4 r)=>new(r.X-b.X,r.Y-b.Y,r.Z,r.W);
				var expected=new (Vector4 Got,Vector4 Want,string Name)[]{(At(l.Stat(0)),new(12,44,82,58),"damage tile"),(At(l.Stat(3)),new(100,108,82,58),"combat tile"),(At(l.TryHeading),new(12,174,170,13),"try heading"),
					(At(l.Try(0)),new(12,193,48,48),"first try"),(At(l.Try(2)),new(120,193,48,48),"third try"),(At(l.DollWell),new(194,44,216,272),"doll well"),(At(l.Doll(2)),new(274,54,56,56),"head"),
					(At(l.Doll(0)),new(206,136,56,56),"weapon"),(At(l.Doll(6)),new(342,218,56,56),"feet"),(At(l.GearAppearance),new(194,324,216,32),"Appearance"),(At(l.GearSupplies),new(12,324,170,32),"supplies")};
				foreach(var (got,want,name) in expected)if(Vector4.Distance(got,want)>2)throw new Exception($"RsGear {name} {got} should be {want}");
				if(l.TryHint.Y-b.Y!=247 || l.TryHint.W<34)throw new Exception("Try hint sits under the strip with room for two rows");
			}
			// The worn-gear card stays on screen and never covers the slot under the pointer.
			Vector2 card=new(WardrobeUiLogic.CardWidthFor(size),WardrobeUiLogic.CardHeight(4,2));
			for(int i=0;i<AvatarRules.Slots.Length;i++)
			{
				Vector4 r=WardrobeUiLogic.CardRect(b,l.Doll(i),card,size);
				if(r.X<8 || r.Y<8 || r.X+r.Z>size.X-8 || r.Y+r.W>size.Y-8 || Overlap(r,l.Doll(i)))throw new Exception("Gear card leaves the screen or covers its slot "+size+" "+i+" "+r);
				if(b.X-12-card.X>=8 && Overlap(r,b))throw new Exception("Gear card sits beside the board where there is room "+size);
			}
			if(!hud.Compact && size.X>=1280)foreach(Vector4 other in new[]{hud.Map,hud.Status,hud.Vitals,hud.XpPill,hud.CombatTarget,hud.Objective,hud.Region,hud.Bottom,hud.Ribbon})
				if(Overlap(b,other))throw new Exception("Desktop board covers HUD furniture "+size+" "+other);
		}
		// Try-from-backpack shows real bag weapons only, never the wielded one, at most three.
		var tries=WardrobeUiLogic.TryCandidates(new[]{"log","bronze_axe","","bronze_axe","tempered_sword","bronze_sword","copper_sword","ranger_hood"},"bronze_sword",InventoryUiLogic.IsWeapon);
		if(string.Join(",",tries)!="bronze_axe,tempered_sword,copper_sword")throw new Exception("Try candidates "+string.Join(",",tries));
		if(WardrobeUiLogic.TryCandidates(new[]{"log","ranger_hood"},"",InventoryUiLogic.IsWeapon).Count!=0)throw new Exception("No weapons, no try cells");
		if(!WardrobeUiLogic.Locked(2,1) || WardrobeUiLogic.Locked(2,2))throw new Exception("Combat requirement");
		var locked=WardrobeUiLogic.TryHint("Tempered sword",14,2,1,10,true,true);
		if(locked.Tone!=GearHintTone.Locked || locked.Text!="Tempered sword needs Combat 2. You're Combat 1.")throw new Exception("Locked hint "+locked.Text);
		if(WardrobeUiLogic.TryHint("Copper sword",10,1,1,6,true,true)!=("Copper sword: damage 10 (+4). Click to wield.",GearHintTone.Better))throw new Exception("Better hint");
		if(WardrobeUiLogic.TryHint("Bronze axe",4,1,1,6,true,true).Tone!=GearHintTone.Worse || WardrobeUiLogic.TryHint("Bronze sword",6,1,1,6,true,true).Tone!=GearHintTone.Same)throw new Exception("Worse/same hint");
		if(WardrobeUiLogic.TryHint("Bronze axe",4,1,1,null,true,true).Text!="Bronze axe: damage 4. Click to wield.")throw new Exception("Unarmed hint must not invent a baseline");
		if(WardrobeUiLogic.TryHint("",0,1,1,null,false,false).Text!="Weapons in your backpack appear here.")throw new Exception("Empty strip hint");
		if(WardrobeUiLogic.CardSubtitle(true,10,0)!="WIELDED - DAMAGE 10" || WardrobeUiLogic.CardSubtitle(false,0,2)!="WORN - BLOCK 2%")throw new Exception("Card subtitle");
		if(WardrobeUiLogic.CardFooter(25,.5f,1)!="Value 25 coins / Weight 0.5" || WardrobeUiLogic.CardFooter(40,1.4f,2)!="Value 40 coins / Weight 1.4\nRequires Combat 2")throw new Exception("Card footer");
		if(WardrobeUiLogic.CardHeight(2,2)!=160)throw new Exception("Card height matches the mockup's 160 for two description and two footer rows");
		if(WardrobeUiLogic.StatValue(100,false)=="100" || WardrobeUiLogic.Delta(-3)!="-3" || WardrobeUiLogic.StatValue(0,false)!="-")throw new Exception("Stat formatting");
	}
	// RsGear's Next row from world.json's weapons (id, requiredCombatLevel, attackDamage) and its bold ranges after wrapping.
	private static void NextWeapon()
	{
		var weapons=new List<(string,int,int)>{("bronze_axe",1,4),("bronze_pickaxe",1,3),("bronze_sword",1,6),("copper_sword",1,10),("tempered_sword",2,14),("warden_blade",5,18)};
		if(WardrobeUiLogic.NextWeapon(weapons,1)!="tempered_sword" || WardrobeUiLogic.NextWeapon(weapons,2)!="warden_blade" || WardrobeUiLogic.NextWeapon(weapons,5)!=null)throw new Exception("Next weapon follows the Combat requirement");
		if(WardrobeUiLogic.NextWeapon(new List<(string,int,int)>{("a",3,5),("b",3,9),("c",4,20)},1)!="b")throw new Exception("Next weapon tie takes the stronger");
		float Measure(string text)=>text.Length*7f;
		foreach(float width in new[]{1000f,200f,120f})
		{
			var rows=WardrobeUiLogic.NextRows("Tempered sword",12,width,Measure);string joined=string.Join("\n",rows.Rows);
			if(joined.Substring(rows.NameStart,rows.NameLength).Replace('\n',' ')!="Tempered sword" || joined.Substring(rows.RequiredStart,rows.RequiredLength)!="12")throw new Exception("Next row bold ranges follow the wrap "+width+": "+joined);
			if(width>=1000 ? rows.Rows.Count!=1 : rows.Rows.Count<2)throw new Exception("Next row wraps "+width);
		}
		if(WardrobeUiLogic.NextHeight(0)!=0 || WardrobeUiLogic.CardHeight(2,1,2)-WardrobeUiLogic.CardHeight(2,1)!=8+1+8+36)throw new Exception("Card grows by the Next row");
	}
	public static void Run()
	{
		NextWeapon();
		foreach(Vector2 size in new[]{new Vector2(574,323),new Vector2(640,360),new Vector2(1136,639),new Vector2(1920,1080)})
		{
			var layout=WardrobeUiLogic.Layout(size.X,size.Y);
			foreach(Vector4 r in new[]{layout.Panel,layout.GearButton,layout.Close,layout.Appearance,layout.Supplies,layout.Apply,layout.Cancel})
				if(r.X<0 || r.Y<0 || r.X+r.Z>size.X || r.Y+r.W>size.Y)throw new Exception("Wardrobe bounds "+size);
			for(int i=0;i<5;i++)if(layout.Slot(i).Y+layout.Slot(i).W>layout.Appearance.Y)throw new Exception("Gear actions overlap rows");
			if(layout.Panel.X+layout.Panel.Z>=HudLayout.Calculate(size.X,size.Y).Sidebar.X)throw new Exception("Gear covers bag");
			if(size.X>=900 && HudLayout.Calculate(size.X,size.Y).Sidebar.X-layout.Panel.X-layout.Panel.Z>12)throw new Exception("Gear must sit beside the backpack, leaving map and objective visible");
		}
		if(!InventoryUiLogic.IsEquipment("ranger_hood") || InventoryUiLogic.IsWeapon("ranger_hood"))throw new Exception("Armor classification");
		foreach(Vector2 viewport in new[]{new Vector2(574,323),new Vector2(640,360),new Vector2(1017,572),new Vector2(1280,720)})
		{
			WardrobeLayout layout=WardrobeUiLogic.Layout(viewport.X,viewport.Y);Vector2 center=WardrobeUiLogic.PreviewCenter(layout,viewport);
			if(center.X<=0 || center.X>=viewport.X || center.X>=layout.Panel.X && center.X<=layout.Panel.X+layout.Panel.Z)throw new Exception("Portrait target must be in visible free space, never behind appearance controls");
			foreach(float yaw in new[]{0f,90f,180f,270f})foreach(Vector3 actor in new[]{Vector3.Zero,new Vector3(13,.12f,-4.5f),new Vector3(100,12.5f,100)})
			{
				float distance=Math.Clamp(viewport.Y*.0064f,3.6f,4.8f),angle=yaw*MathF.PI/180;Vector3 right=new(MathF.Cos(angle),0,-MathF.Sin(angle));
				float offset=(2*center.X/viewport.X-1)*viewport.X/viewport.Y*MathF.Tan(45*MathF.PI/360)*distance;
				Vector3 camera=PerspectiveCameraMath.Position(actor+Vector3.UnitY*.95f-right*offset,yaw,24,distance);
				foreach(Vector3 point in new[]{actor,actor+Vector3.UnitY*1.8f,actor+Vector3.UnitY*.95f-right*.35f,actor+Vector3.UnitY*.95f+right*.35f})
				{
					if(!PerspectiveCameraMath.TryProject(point,viewport,camera,yaw,24,45,out Vector2 pixel) || pixel.X<4 || pixel.Y<4 || pixel.X>viewport.X-4 || pixel.Y>viewport.Y-4)throw new Exception("Whole portrait must remain visible at workshop/hill positions and all headings");
					if(pixel.X>layout.Panel.X && pixel.X<layout.Panel.X+layout.Panel.Z && pixel.Y>layout.Panel.Y && pixel.Y<layout.Panel.Y+layout.Panel.W)throw new Exception("Appearance panel cannot occlude the framed avatar");
				}
			}
		}
		if(WardrobeUiLogic.CanEquip("ranger_hood","body") || !WardrobeUiLogic.CanEquip("ranger_hood","head"))throw new Exception("Armor target validation");
		foreach(Vector2 size in new[]{new Vector2(640,360),new Vector2(1280,720)})
		{
			WardrobeLayout layout=WardrobeUiLogic.Layout(size.X,size.Y);
			for(int i=0;i<6;i++)if(layout.Choice(i).Y+layout.Choice(i).W>layout.PreviewHint.Y)throw new Exception("Appearance choices overlap preview guidance");
			if(layout.PreviewHint.Y+layout.PreviewHint.W>layout.Apply.Y)throw new Exception("Appearance guidance overlaps save actions");
		}
		GearBoard();
		Console.WriteLine("Wardrobe responsive geometry and equipment checks passed.");
	}
}
