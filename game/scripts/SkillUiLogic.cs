using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;

public sealed class SkillDefinition
{
	public string Id="",Name="";
	public readonly List<(int Level,string Label)> Unlocks=new();
}
public enum SkillLevelState {Unlocked,Current,Locked}
public readonly record struct SkillSpotlight(int Level,string Name,float Progress,string ToGo);
public sealed class SkillUiLogic
{
	public static readonly string[] Ids={"woodcutting","mining","smithing","combat"};
	public int[] Thresholds {get;private set;}=DefaultThresholds();
	public readonly SkillDefinition[] Skills=new SkillDefinition[4];
	private readonly int[] previous=new int[4];
	private bool initialized;
	public SkillUiLogic()
	{
		string[] names={"Woodcutting","Mining","Smithing","Combat"};
		for(int i=0;i<4;i++) Skills[i]=new(){Id=Ids[i],Name=names[i]};
		foreach(int i in new[]{0,1}) {Skills[i].Unlocks.Add((1,"Gather one per charge"));Skills[i].Unlocks.Add((2,"Faster gathering"));Skills[i].Unlocks.Add((5,"Two per charge"));Skills[i].Unlocks.Add((10,"Fastest gathering"));}
		Skills[2].Unlocks.AddRange(new[]{(1,"Copper swords"),(2,"Tempered sword"),(3,"Artisan orders"),(5,"Warden blade")});
		Skills[3].Unlocks.AddRange(new[]{(1,"Copper sword"),(2,"Tempered sword / +1 melee"),(5,"Warden blade")});
	}
	private static int[] DefaultThresholds() {int[] values=new int[20];for(int i=0;i<20;i++) values[i]=25*i*(i+1);return values;}
	public void ReadWorld(JsonElement root)
	{
		if(!root.TryGetProperty("progression",out JsonElement progression)) return;
		JsonElement thresholds=progression.GetProperty("xpThresholds");
		if(progression.GetProperty("maxLevel").GetInt32()!=20 || thresholds.GetArrayLength()!=20) throw new JsonException("Invalid skill thresholds.");
		int[] values=new int[20];int n=0;foreach(JsonElement value in thresholds.EnumerateArray()) {values[n]=value.GetInt32();if(values[n]!=25*n*(n+1)) throw new JsonException("Invalid skill threshold.");n++;}Thresholds=values;
		HashSet<string> seen=new();
		foreach(JsonElement skill in progression.GetProperty("skills").EnumerateArray())
		{
			string id=skill.GetProperty("id").GetString()!;int index=Array.IndexOf(Ids,id);
			if(index<0 || !seen.Add(id)) throw new JsonException("Invalid skill definition.");
			SkillDefinition definition=Skills[index];definition.Name=skill.GetProperty("name").GetString()!;definition.Unlocks.Clear();
			foreach(JsonElement unlock in skill.GetProperty("unlocks").EnumerateArray()) definition.Unlocks.Add((unlock.GetProperty("level").GetInt32(),unlock.GetProperty("label").GetString()!));
			definition.Unlocks.Sort((a,b)=>a.Level.CompareTo(b.Level));
		}
		if(seen.Count!=4) throw new JsonException("Missing skill definition.");
	}
	public int Level(int xp) {int level=1;while(level<Thresholds.Length && xp>=Thresholds[level]) level++;return level;}
	public float Progress(int xp) {int level=Level(xp);return level==20 ? 1 : Math.Clamp((float)(xp-Thresholds[level-1])/(Thresholds[level]-Thresholds[level-1]),0,1);}
	public string Detail(int index,int xp)
	{
		int level=Level(xp);string current="Starter abilities",next="All listed unlocks earned";
		foreach(var unlock in Skills[index].Unlocks) {if(unlock.Level<=level) current=unlock.Label;else {next=$"L{unlock.Level}: {unlock.Label}";break;}}
		return $"{Skills[index].Name} / Level {level}\n{xp} XP / "+(level==20 ? "Maxed" : $"{Thresholds[level]-xp} to level {level+1}")+"\nCurrent: "+current+"\nNext: "+next;
	}
	public string Observe(int[] xp)
	{
		List<string> notices=new();
		for(int i=0;i<4;i++)
		{
			int level=Level(xp[i]);
			if(initialized && level>Level(previous[i]))
			{
				string latest="";int count=0;
				foreach(var unlock in Skills[i].Unlocks) if(unlock.Level>Level(previous[i]) && unlock.Level<=level) {latest=unlock.Label;count++;}
				notices.Add($"{Skills[i].Name} {level}"+(count>0 ? " / "+latest+(count>1 ? $" (+{count} unlocks)" : "") : ""));
			}
			previous[i]=xp[i];
		}
		initialized=true;return string.Join(" | ",notices);
	}
	public void Reset() {initialized=false;Array.Clear(previous);}
	public const int MaxTotal=4*20;
	public static SkillLevelState StateOf(int level,int current)=>level==current ? SkillLevelState.Current : level<current ? SkillLevelState.Unlocked : SkillLevelState.Locked;
	public static bool HasUnlock(SkillDefinition skill,int level)=>skill.Unlocks.Exists(u=>u.Level==level);
	public static int NextUnlockLevel(SkillDefinition skill,int level)=>skill.Unlocks.Find(u=>u.Level>level).Level;
	public static int BandUnlocks(SkillDefinition skill,int band)=>skill.Unlocks.FindAll(u=>(u.Level-1)/SkillPanelLayout.BandLevels==band).Count;
	// The level a band opens on: the next unlock when it falls in the band (the mockup's pick), else the band's first level.
	public static int DefaultPick(SkillDefinition skill,int level,int band)
	{
		int next=NextUnlockLevel(skill,level);
		return next>0 && (next-1)/SkillPanelLayout.BandLevels==band ? next : band*SkillPanelLayout.BandLevels+1;
	}
	public int XpTo(int level,int xp)=>Math.Max(0,Thresholds[Math.Clamp(level,1,20)-1]-xp);
	public static string Number(int value)=>value.ToString("N0",System.Globalization.CultureInfo.InvariantCulture);
	// The next unlock with its progress from the current level's start; past the last unlock it is level 20 mastery.
	public SkillSpotlight Spotlight(SkillDefinition skill,int xp)
	{
		int level=Level(xp);
		if(level==20)return new(20,"Mastered / all abilities unlocked",1,"Mastered");
		int next=NextUnlockLevel(skill,level),goal=next>0 ? next : 20;
		float progress=Math.Clamp((float)(xp-Thresholds[level-1])/(Thresholds[goal-1]-Thresholds[level-1]),0,1);
		return new(goal,next>0 ? SkillPanelLayout.LevelLabel(skill,next) : "Level 20 mastery",progress,Number(XpTo(goal,xp))+" XP");
	}
	public static string Status(SkillLevelState state,int xpToGo)=>state switch {SkillLevelState.Current=>"Current",SkillLevelState.Unlocked=>"Unlocked",_=>Number(xpToGo)+" XP"};
	public static bool ToggleAllowed(bool pressed,bool textCapture)=>pressed && !textCapture;
	public static string WorkPacket(int sequence,int target,string recipe)=>"{\"v\":1,\"type\":\"work\",\"seq\":"+sequence+",\"target\":"+target+",\"recipe\":\""+JsonEncodedText.Encode(recipe).ToString()+"\"}";
}
