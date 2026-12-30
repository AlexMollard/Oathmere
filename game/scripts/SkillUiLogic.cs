using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;

// One thing a level opens: its picture is an item id, and Detail says what it needs.
public readonly record struct SkillUnlock(int Level,string Label,string Item,string Detail);
public sealed class SkillDefinition
{
	public string Id="",Name="",Perk="";
	public readonly List<SkillUnlock> Unlocks=new();
}
public sealed record SkillLevelUp(int Skill,int Level,IReadOnlyList<SkillUnlock> Unlocks,SkillUnlock Next);
public enum SkillLevelState {Unlocked,Current,Locked}
public readonly record struct SkillSpotlight(int Level,string Name,string Item,float Progress,string ToGo);
public sealed class SkillUiLogic
{
	public static readonly string[] Ids={"woodcutting","mining","fishing","cooking","smithing","leatherworking","fletching","firemaking","combat"};
	public static string SkillName(string skill)=>char.ToUpperInvariant(skill[0])+skill[1..];
	// Written out in full: the browser packer only ships pictures it can find by name.
	private static readonly string[] Icons={"project://assets/ui/skills/woodcutting.png","project://assets/ui/skills/mining.png","project://assets/ui/skills/fishing.png","project://assets/ui/skills/cooking.png","project://assets/ui/skills/smithing.png","project://assets/ui/skills/leatherworking.png","project://assets/ui/skills/fletching.png","project://assets/ui/skills/firemaking.png","project://assets/ui/skills/combat.png"};
	public static string Icon(int skill)=>Icons[skill];
	public const int Woodcutting=0,Mining=1,Fishing=2,Cooking=3,Smithing=4,Leatherworking=5,Fletching=6,Firemaking=7,Combat=8,Count=9,MaxLevel=50,MaxXp=25*(MaxLevel-1)*MaxLevel;
	public int[] Thresholds {get;private set;}=DefaultThresholds();
	public readonly SkillDefinition[] Skills=new SkillDefinition[Count];
	private readonly int[] previous=new int[Count];
	private bool initialized;
	public SkillUiLogic(){for(int i=0;i<Count;i++)Skills[i]=new(){Id=Ids[i],Name=SkillName(Ids[i])};}
	private static int[] DefaultThresholds() {int[] values=new int[MaxLevel];for(int i=0;i<MaxLevel;i++) values[i]=25*i*(i+1);return values;}
	public void ReadWorld(JsonElement root)
	{
		if(!root.TryGetProperty("progression",out JsonElement progression)) return;
		JsonElement thresholds=progression.GetProperty("xpThresholds");
		if(progression.GetProperty("maxLevel").GetInt32()!=MaxLevel || thresholds.GetArrayLength()!=MaxLevel) throw new JsonException("Invalid skill thresholds.");
		int[] values=new int[MaxLevel];int n=0;foreach(JsonElement value in thresholds.EnumerateArray()) {values[n]=value.GetInt32();if(values[n]!=25*n*(n+1)) throw new JsonException("Invalid skill threshold.");n++;}Thresholds=values;
		HashSet<string> seen=new();
		foreach(JsonElement skill in progression.GetProperty("skills").EnumerateArray())
		{
			string id=skill.GetProperty("id").GetString()!;int index=Array.IndexOf(Ids,id);
			if(index<0 || !seen.Add(id)) throw new JsonException("Invalid skill definition.");
			SkillDefinition definition=Skills[index];definition.Name=skill.GetProperty("name").GetString()!;definition.Perk=skill.GetProperty("perk").GetString()!;definition.Unlocks.Clear();
			foreach(JsonElement unlock in skill.GetProperty("unlocks").EnumerateArray()) definition.Unlocks.Add(new(unlock.GetProperty("level").GetInt32(),unlock.GetProperty("label").GetString()!,unlock.GetProperty("item").GetString()!,unlock.GetProperty("detail").GetString()!));
			// Authored order holds within a level; List.Sort is not stable.
			List<SkillUnlock> sorted=new(System.Linq.Enumerable.OrderBy(definition.Unlocks,u=>u.Level));definition.Unlocks.Clear();definition.Unlocks.AddRange(sorted);
		}
		if(seen.Count!=Count) throw new JsonException("Missing skill definition.");
	}
	public int Level(int xp) {int level=1;while(level<Thresholds.Length && xp>=Thresholds[level]) level++;return level;}
	public float Progress(int xp) {int level=Level(xp);return level==MaxLevel ? 1 : Math.Clamp((float)(xp-Thresholds[level-1])/(Thresholds[level]-Thresholds[level-1]),0,1);}
	public string Detail(int index,int xp)
	{
		int level=Level(xp);string current="Starter abilities",next="All listed unlocks earned";
		foreach(var unlock in Skills[index].Unlocks) {if(unlock.Level<=level) current=unlock.Label;else {next=$"L{unlock.Level}: {unlock.Label}";break;}}
		return $"{Skills[index].Name} / Level {level}\n{xp} XP / "+(level==MaxLevel ? "Maxed" : $"{Thresholds[level]-xp} to level {level+1}")+"\nCurrent: "+current+"\nNext: "+next;
	}
	public List<SkillLevelUp> Observe(int[] xp)
	{
		List<SkillLevelUp> gained=new();
		for(int i=0;i<Count;i++)
		{
			int level=Level(xp[i]),before=Level(previous[i]);
			if(initialized && level>before)gained.Add(new(i,level,Skills[i].Unlocks.FindAll(u=>u.Level>before && u.Level<=level),Skills[i].Unlocks.Find(u=>u.Level>level)));
			previous[i]=xp[i];
		}
		initialized=true;return gained;
	}
	public static string LevelUpText(string skill,SkillLevelUp gained)
	{
		string names="";for(int i=0;i<gained.Unlocks.Count && i<3;i++)names+=(i>0 ? ", " : "")+gained.Unlocks[i].Label;
		return $"Your {skill} level is now {gained.Level}."+(names.Length>0 ? " Unlocked: "+names+(gained.Unlocks.Count>3 ? $" and {gained.Unlocks.Count-3} more" : "")+"." : "");
	}
	public void Reset() {initialized=false;Array.Clear(previous);}
	public const int MaxTotal=Count*MaxLevel;
	public static SkillLevelState StateOf(int level,int current)=>level==current ? SkillLevelState.Current : level<current ? SkillLevelState.Unlocked : SkillLevelState.Locked;
	public static int NextUnlockLevel(SkillDefinition skill,int level)=>skill.Unlocks.Find(u=>u.Level>level).Level;
	public static List<SkillUnlock> BandUnlocks(SkillDefinition skill,int band)=>skill.Unlocks.FindAll(u=>(u.Level-1)/SkillPanelLayout.BandLevels==band);
	// The unlock a band opens on, as an index into its list: the next one to earn, else its first.
	public static int DefaultPick(IReadOnlyList<SkillUnlock> band,int level)
	{
		for(int i=0;i<band.Count;i++)if(band[i].Level>level)return i;
		return 0;
	}
	public int XpTo(int level,int xp)=>Math.Max(0,Thresholds[Math.Clamp(level,1,MaxLevel)-1]-xp);
	public static string Number(int value)=>value.ToString("N0",System.Globalization.CultureInfo.InvariantCulture);
	// The next unlock with its progress from the current level's start; past the last unlock it is mastery of the last level.
	public SkillSpotlight Spotlight(SkillDefinition skill,int xp)
	{
		int level=Level(xp);
		if(level==MaxLevel)return new(MaxLevel,"Mastered","",1,"Mastered");
		int next=NextUnlockLevel(skill,level),goal=next>0 ? next : MaxLevel;
		float progress=Math.Clamp((float)(xp-Thresholds[level-1])/(Thresholds[goal-1]-Thresholds[level-1]),0,1);
		List<SkillUnlock> opens=skill.Unlocks.FindAll(u=>u.Level==next);
		return new(goal,next>0 ? opens[0].Label+(opens.Count>1 ? $" and {opens.Count-1} more" : "") : $"Level {MaxLevel} mastery",next>0 ? opens[0].Item : "",progress,Number(XpTo(goal,xp))+" XP");
	}
	public static string Status(SkillLevelState state,int xpToGo)=>state switch {SkillLevelState.Current=>"Current",SkillLevelState.Unlocked=>"Unlocked",_=>Number(xpToGo)+" XP"};
	public static bool ToggleAllowed(bool pressed,bool textCapture)=>pressed && !textCapture;
	public static string WorkPacket(int sequence,int target,string recipe,int count=1)=>"{\"v\":1,\"type\":\"work\",\"seq\":"+sequence+",\"target\":"+target+",\"recipe\":\""+JsonEncodedText.Encode(recipe).ToString()+"\""+(count>1 ? ",\"count\":"+count : "")+"}";
}
