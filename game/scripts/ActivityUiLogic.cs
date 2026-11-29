using System;
using System.Collections.Generic;
using System.Numerics;

public readonly record struct ActivityLayout(Vector4 Panel,Vector4 Run,Vector4 Energy,Vector4 Icon,Vector4 Title,Vector4 Detail,Vector4 Progress,Vector4 Receipt);
public static class ActivityUiLogic
{
	public static ActivityLayout Calculate(HudLayout hud,bool expanded=true)
	{
		if(!expanded)
		{
			Vector4 b=hud.Bottom;float chipWidth=hud.Compact ? 144 : 168,chipX=b.X+b.Z-chipWidth,chipY=b.Y-56;
			return new(new(chipX,chipY,chipWidth,48),new(chipX+8,chipY+8,76,30),new(chipX+92,chipY+15,chipWidth-100,20),default,default,default,default,default);
		}
		Vector4 bottom=hud.Bottom;bool compact=hud.Compact;
		float width=bottom.Z,height=compact ? 64 : 72,y=MathF.Max(8,bottom.Y-height-8);
		float inset=compact ? 8 : 12,runWidth=compact ? 74 : 88,icon=compact ? 20 : 24;
		float textX=bottom.X+inset+icon+8,right=bottom.X+width-inset-runWidth,textWidth=MathF.Max(24,right-textX-12);
		Vector4 panel=new(bottom.X,y,width,height);
		return new(panel,new(right,y+8,runWidth,compact ? 25 : 28),new(right,y+(compact ? 37 : 42),runWidth,22),
			new(bottom.X+inset,y+9,icon,icon),new(textX,y+6,textWidth,compact ? 17 : 21),
			new(textX,y+(compact ? 23 : 29),textWidth,compact ? 18 : 21),
			new(bottom.X+inset,y+height-4,width-inset*2,3),new(bottom.X+inset,y+(compact ? 43 : 51),MathF.Max(24,right-bottom.X-inset-12),compact ? 16 : 18));
	}
	public static float Progress(string phase,int progressTicks,int totalTicks)=>phase=="active" && totalTicks>0 ? Math.Clamp((float)progressTicks/totalTicks,0,1) : 0;
	public static string MovementText(bool enabled,int energy,bool running)=>running ? "Running" : enabled && energy<5 ? "Low energy: walk" : enabled ? "Run ready" : "Walking";
	public static string RunPacket(int sequence,bool enabled)=>"{\"v\":1,\"type\":\"run\",\"seq\":"+sequence+",\"enabled\":"+(enabled ? "true" : "false")+"}";
	public static string IconFor(string activity,int target)=>target==601 ? "copper_bar" : target==602 ? "copper_sword" : target==603 ? "bread" : target==604 ? "coin" : activity.Contains("tree",StringComparison.OrdinalIgnoreCase) || activity.Contains("wood",StringComparison.OrdinalIgnoreCase) || activity.Contains("chop",StringComparison.OrdinalIgnoreCase) ? "log" : activity.Contains("ore",StringComparison.OrdinalIgnoreCase) || activity.Contains("rock",StringComparison.OrdinalIgnoreCase) || activity.Contains("min",StringComparison.OrdinalIgnoreCase) ? "ore" : "bronze_sword";
	public static string Heading(string phase,string currentAction,string name="",int target=0)=>phase=="approaching" ? "APPROACHING" : phase=="idle" ? "READY" : currentAction=="gather" ? name.Contains("ore",StringComparison.OrdinalIgnoreCase) ? "MINING" : "WOODCUTTING" : currentAction is "work" or "interact" ? target==601 ? "SMELTING" : target==602 ? "SMITHING" : target==603 ? "TRADING" : target==604 ? "DELIVERING" : "CRAFTING" : currentAction=="attack" ? "COMBAT" : "WORKING";
	public static string Detail(string name,int target,string currentAction)=>currentAction=="gather" ? name+(name.Contains("ore",StringComparison.OrdinalIgnoreCase) ? " -> ore" : " -> logs") : target==601 ? "Furnace / Copper bar" : target==602 ? "Anvil / "+name.Replace("Forge ","",StringComparison.OrdinalIgnoreCase) : name;
}
public sealed class ActivityReceiptTracker
{
	private readonly Dictionary<string,int> previousItems=new();
	private readonly int[] previousXp=new int[4];
	private bool initialized;
	public string Observe(IReadOnlyDictionary<string,int> inventory,int[] xp)
	{
		List<string> receipts=new();
		if(initialized)
		{
			foreach(string item in InventoryUiLogic.ItemOrder) {int count=inventory.TryGetValue(item,out int value) ? value : 0,previous=previousItems.TryGetValue(item,out int before) ? before : 0;if(count>previous) receipts.Add("+"+(count-previous)+" "+item.Replace('_',' '));}
			string[] names={"Woodcutting","Mining","Smithing","Combat"};for(int i=0;i<4;i++) if(xp[i]>previousXp[i]) receipts.Add("+"+(xp[i]-previousXp[i])+" "+names[i]+" XP");
		}
		previousItems.Clear();foreach(string item in InventoryUiLogic.ItemOrder) previousItems[item]=inventory.TryGetValue(item,out int count) ? count : 0;
		for(int i=0;i<4;i++) previousXp[i]=xp[i];initialized=true;
		return string.Join(" / ",receipts);
	}
	public void Reset() {initialized=false;previousItems.Clear();Array.Clear(previousXp);}
}
