using System;
using System.Collections.Generic;
using System.Numerics;

public readonly record struct ActivityLayout(Vector4 Panel,Vector4 Run,Vector4 Energy,Vector4 Icon,Vector4 Title,Vector4 Detail,Vector4 Progress,Vector4 Receipt,Vector4 Stop=default,Vector4 ProgressLabel=default);
public static class ActivityUiLogic
{
	public static ActivityLayout Calculate(HudLayout hud,bool expanded=true,bool brief=false)
	{
		Vector4 run=hud.RunControl;
		if(!expanded)return new(default,run,default,default,default,default,default,default);
		if(hud.Tiny){Vector4 warning=hud.Status;return new(warning,run,default,default,new(warning.X+4,warning.Y,warning.Z-8,warning.W),default,default,default);}
		float width=MathF.Min(brief || hud.Compact ? 300 : 320,hud.Bottom.Z),height=brief ? 76 : 108;
		float x=hud.Compact ? 8 : hud.Bottom.X,y=hud.Compact ? 8 : MathF.Max(8,hud.Bottom.Y-height-8);
		if(brief)
		{
			return new(new(x,y,width,height),run,default,default,new(x+12,y+6,width-24,20),new(x+12,y+30,width-24,36),default,default);
		}
		return new(new(x,y,width,height),run,default,new(x+10,y+10,32,32),new(x+52,y+6,width-64,20),new(x+52,y+28,width-64,36),new(x+12,y+84,width-24,4),new(x+12,y+90,width-24,16),default,new(x+12,y+66,width-24,16));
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
