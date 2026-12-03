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
		Vector4 centre=BottomCentre(hud);
		if(centre.Z>0){width=MathF.Min(width,centre.Z);x=Math.Clamp(hud.Width/2-56,centre.X,centre.X+centre.Z-width);y=hud.Height-12-height;}
		if(brief)
		{
			return new(new(x,y,width,height),run,default,default,new(x+12,y+6,width-24,20),new(x+12,y+30,width-24,36),default,default);
		}
		return new(new(x,y,width,height),run,default,new(x+10,y+10,32,32),new(x+52,y+6,width-64,20),new(x+52,y+28,width-64,36),new(x+12,y+84,width-24,4),new(x+12,y+90,width-24,16),default,new(x+12,y+66,width-24,16));
	}
	// RsHud puts the activity card bottom centre, between chat and backpack; it falls back above chat when that gap is too narrow.
	public const float CardMinimum=280;
	public static Vector4 BottomCentre(HudLayout hud)
	{
		if(!hud.HasRibbon)return default;
		float left=hud.Bottom.X+hud.Bottom.Z+12,right=hud.Sidebar.X-12;
		return right-left>=CardMinimum ? new(left,hud.Height-12-108,right-left,108) : default;
	}
	public static float Progress(string phase,int progressTicks,int totalTicks)=>phase=="active" && totalTicks>0 ? Math.Clamp((float)progressTicks/totalTicks,0,1) : 0;
	public static string MovementText(bool enabled,int energy,bool running)=>running ? "Running" : enabled && energy<5 ? "Low energy: walk" : enabled ? "Run ready" : "Walking";
	// The run gem's caption follows the server's state: the run preference, or LOW while exhaustion forces a walk.
	public static string RunGemLabel(bool enabled,int energy,bool running)=>running ? "RUN" : enabled && energy<5 ? "LOW" : enabled ? "RUN" : "WALK";
	public static float GemFill(int value,int maximum)=>maximum<=0 ? 0 : Math.Clamp((float)value/maximum,0,1);
	public static string RunPacket(int sequence,bool enabled)=>"{\"v\":1,\"type\":\"run\",\"seq\":"+sequence+",\"enabled\":"+(enabled ? "true" : "false")+"}";
	public static string IconFor(string activity,int target)=>target==601 ? "copper_bar" : target==602 ? "copper_sword" : target==603 ? "bread" : target==604 ? "coin" : activity.Contains("tree",StringComparison.OrdinalIgnoreCase) || activity.Contains("wood",StringComparison.OrdinalIgnoreCase) || activity.Contains("chop",StringComparison.OrdinalIgnoreCase) ? "log" : activity.Contains("ore",StringComparison.OrdinalIgnoreCase) || activity.Contains("rock",StringComparison.OrdinalIgnoreCase) || activity.Contains("min",StringComparison.OrdinalIgnoreCase) ? "ore" : "bronze_sword";
	public static string Heading(string phase,string currentAction,string name="",int target=0)=>phase=="approaching" ? "APPROACHING" : phase=="idle" ? "READY" : currentAction=="gather" ? name.Contains("ore",StringComparison.OrdinalIgnoreCase) ? "MINING" : "WOODCUTTING" : currentAction is "work" or "interact" ? target==601 ? "SMELTING" : target==602 ? "SMITHING" : target==603 ? "TRADING" : target==604 ? "DELIVERING" : "CRAFTING" : currentAction=="attack" ? "COMBAT" : "WORKING";
	public static string Detail(string name,int target,string currentAction)=>currentAction=="gather" ? name+(name.Contains("ore",StringComparison.OrdinalIgnoreCase) ? " -> ore" : " -> logs") : target==601 ? "Furnace / Copper bar" : target==602 ? "Anvil / "+name.Replace("Forge ","",StringComparison.OrdinalIgnoreCase) : name;
}
// The XP pill shows the skill whose authoritative XP rose last; before any gain it has nothing real to show.
public sealed class XpPillTracker
{
	public const float GainSeconds=2.5f;
	private readonly int[] previous=new int[4];
	private bool initialized;
	public int Skill {get;private set;}=-1;
	public int Gain {get;private set;}
	public float GainRemaining {get;private set;}
	public void Observe(int[] xp)
	{
		if(initialized)for(int i=0;i<previous.Length && i<xp.Length;i++)if(xp[i]>previous[i]){Skill=i;Gain=xp[i]-previous[i];GainRemaining=GainSeconds;}
		for(int i=0;i<previous.Length && i<xp.Length;i++)previous[i]=xp[i];initialized=true;
	}
	public void Tick(float seconds){if(float.IsFinite(seconds) && seconds>0)GainRemaining=MathF.Max(0,GainRemaining-seconds);}
	public void Reset(){Array.Clear(previous);initialized=false;Skill=-1;Gain=0;GainRemaining=0;}
	// "120 / 150 XP" toward the next threshold; the level cap shows its total instead.
	public static string Progress(int xp,int level,IReadOnlyList<int> thresholds)=>level>=thresholds.Count ? xp+" XP / Mastered" : xp+" / "+thresholds[level]+" XP";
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
