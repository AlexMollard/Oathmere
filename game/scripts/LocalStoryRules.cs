using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;

public sealed record LocalStoryStep(string Id,int Resident,string Text,IReadOnlyDictionary<string,int> Items);
public sealed record LocalStoryDefinition(string Id,string Title,int Giver,string Intro,int Coins,int Xp,string Skill,IReadOnlyList<LocalStoryStep> Steps);

public static class LocalStoryRules
{
	private static string Text(JsonElement value,string key,int maximum,bool empty=false)
	{
		string text=value.GetProperty(key).GetString() ?? throw new JsonException("Missing story text");
		if(text.Length>maximum || !empty && text.Length==0)throw new JsonException("Invalid story text length");
		return text;
	}
	private static string Id(string value,bool empty=false)
	{
		if(value.Length>32 || !empty && value.Length==0)throw new JsonException("Invalid story identity");
		foreach(char c in value)if(c is not (>= 'a' and <= 'z' or >= '0' and <= '9' or '_' or '-'))throw new JsonException("Invalid story identity");
		return value;
	}
	private static int Positive(JsonElement value,string key)
	{
		int result=value.GetProperty(key).GetInt32();if(result<=0)throw new JsonException("Invalid story target");return result;
	}
	private static void Fields(JsonElement value,params string[] allowed)
	{
		HashSet<string> seen=new();foreach(var field in value.EnumerateObject())if(Array.IndexOf(allowed,field.Name)<0 || !seen.Add(field.Name))throw new JsonException("Unexpected story fields");
	}
	public static List<LocalStoryDefinition> ReadDefinitions(JsonElement world)
	{
		List<LocalStoryDefinition> result=new();if(!world.TryGetProperty("localStories",out var stories))return result;
		if(stories.ValueKind!=JsonValueKind.Array || stories.GetArrayLength()>8)throw new JsonException("Too many local stories");
		HashSet<string> ids=new();
		foreach(var story in stories.EnumerateArray())
		{
			string id=Id(Text(story,"id",32));if(!ids.Add(id))throw new JsonException("Duplicate local story");
			List<LocalStoryStep> steps=new();HashSet<string> stepIds=new();var authored=story.GetProperty("steps");
			if(authored.ValueKind!=JsonValueKind.Array || authored.GetArrayLength() is <1 or >8)throw new JsonException("Invalid story steps");
			foreach(var step in authored.EnumerateArray())
			{
				string stepId=Id(Text(step,"id",32));if(stepId=="complete" || !stepIds.Add(stepId))throw new JsonException("Invalid story step identity");
				Dictionary<string,int> items=new();foreach(var item in step.GetProperty("items").EnumerateObject())
				{
					int count=item.Value.GetInt32();if(!InventoryUiLogic.IsKnown(item.Name) || count is <1 or >1000000 || !items.TryAdd(item.Name,count))throw new JsonException("Invalid story supplies");
				}
				steps.Add(new(stepId,Positive(step,"resident"),Text(step,"text",512),items));
			}
			int coins=story.GetProperty("rewardCoins").GetInt32(),xp=story.GetProperty("rewardXp").GetInt32();
			string skill=Text(story,"rewardSkill",32,true);if(coins is <0 or >1000000 || xp is <0 or >1000000 || skill is not ("" or "woodcutting" or "mining" or "smithing" or "combat"))throw new JsonException("Invalid story rewards");
			result.Add(new(id,Text(story,"title",96),Positive(story,"giver"),Text(story,"intro",512),coins,xp,skill,steps));
		}
		return result;
	}
	public static LocalStoryStep? Step(LocalStoryDefinition story,string state)
	{
		if(state.Length==0 || state=="complete")return null;
		foreach(var step in story.Steps)if(step.Id==state)return step;
		throw new JsonException("Unknown local story step");
	}
	public static int Target(LocalStoryDefinition story,string state)=>state.Length==0 ? story.Giver : state=="complete" ? 0 : Step(story,state)!.Resident;
	public static string Command(int sequence,string story,string step)
	{
		if(sequence<=0 || step=="complete")throw new JsonException("Invalid story command");Id(story);Id(step,true);
		return "{\"v\":1,\"type\":\"story\",\"seq\":"+sequence+",\"story\":\""+story+"\",\"step\":\""+step+"\"}";
	}
	public static void ValidateSnapshot(JsonElement root)
	{
		if(root.TryGetProperty("residents",out var residents))
		{
			if(residents.ValueKind!=JsonValueKind.Array || residents.GetArrayLength()>64)throw new JsonException("Invalid resident snapshot");
			HashSet<int> ids=new();foreach(var resident in residents.EnumerateArray())
			{
				Fields(resident,"id","x","z","action","kind");if(!ids.Add(Positive(resident,"id")))throw new JsonException("Duplicate resident snapshot");
				if(Text(resident,"action",16) is not ("idle" or "walking" or "work" or "gather"))throw new JsonException("Invalid resident activity");
				if(resident.TryGetProperty("kind",out var kind) && kind.GetString() is not ("" or "tree" or "ore" or "smith"))throw new JsonException("Invalid resident work kind");
				foreach(string key in new[]{"x","z"}){double value=resident.GetProperty(key).GetDouble();if(!double.IsFinite(value) || Math.Abs(value)>100000)throw new JsonException("Invalid resident position");}
			}
		}
		if(root.TryGetProperty("localStories",out var states))
		{
			if(states.ValueKind!=JsonValueKind.Array || states.GetArrayLength()>8)throw new JsonException("Invalid private stories");
			HashSet<string> ids=new();foreach(var state in states.EnumerateArray())
			{
				Fields(state,"id","step");if(!ids.Add(Id(Text(state,"id",32))))throw new JsonException("Duplicate private story");Id(Text(state,"step",32));
			}
		}
		if(root.TryGetProperty("conversation",out var conversation) && conversation.ValueKind!=JsonValueKind.Null)
		{
			Fields(conversation,"target","revision","text");Positive(conversation,"target");
			if(!conversation.GetProperty("revision").TryGetUInt64(out _))throw new JsonException("Invalid conversation revision");Text(conversation,"text",2048);
		}
	}
}

public readonly record struct StoryDialogueLayout(Vector4 Panel,Vector4 Body,Vector4 Action,Vector4 About,Vector4 Close,
	Vector4 Title,Vector4 Role,Vector4 Story,Vector4 Previous,Vector4 Page,Vector4 Next)
{
	public static float BodyFont(float height)=>height<400 ? 12 : 14;
	private static List<int> LineEnds(string text,float width,float font)
	{
		List<int> ends=new();int start=0;
		while(start<text.Length)
		{
			int at=start,lastSpace=-1;float used=0;
			while(at<text.Length)
			{
				char c=text[at];int count=char.IsHighSurrogate(c) && at+1<text.Length && char.IsLowSurrogate(text[at+1]) ? 2 : 1;
				if(c=='\n'){at++;break;}
				// Start with the shared .56em estimate, reserving more for wide glyphs.
				float advance=font*(c>127 || "mwMW@#%&".Contains(c) ? 1.05f : char.IsUpper(c) ? .8f : .56f);
				if(used+advance>width && at>start){if(lastSpace>start)at=lastSpace;break;}
				used+=advance;at+=count;if(c==' ')lastSpace=at;
			}
			ends.Add(at);start=at;
		}
		if(ends.Count==0)ends.Add(0);return ends;
	}
	public static IReadOnlyList<string> Pages(string text,float width,float font,float bodyHeight)
	{
		var ends=LineEnds(text,width,font);int rows=Math.Max(1,(int)MathF.Floor((bodyHeight-4)/(font*1.5f)));
		List<string> pages=new();int start=0;
		for(int line=0;line<ends.Count;line+=rows)
		{
			int end=ends[Math.Min(line+rows,ends.Count)-1];pages.Add(text[start..end]);start=end;
		}
		return pages;
	}
	public static StoryDialogueLayout Calculate(float width,float height,string text="",string storyTitle="")
	{
		bool small=height<400;float inset=small ? 12 : 16,w=MathF.Min(520,width-24),inner=w-2*inset,font=BodyFont(height),line=font*1.5f;
		float titleHeight=small ? 20 : 24,roleHeight=small ? 15 : 16,storyFont=small ? 12 : 13;
		float storyHeight=storyTitle.Length==0 ? 0 : LineEnds(storyTitle,inner,storyFont).Count*storyFont*1.5f;
		float head=inset+titleHeight+2+roleHeight+(storyHeight>0 ? 6+storyHeight : 0)+6;
		float row=small ? 28 : 32,secondary=small ? 26 : 28,footer=8+row+6+secondary+inset;
		float maximum=MathF.Min(height-24,small ? 288 : 360);
		int lines=LineEnds(text,inner,font).Count,capacity=Math.Max(1,(int)MathF.Floor((maximum-head-footer-4)/line));
		bool paged=lines>capacity;float pager=paged ? 30 : 0;
		if(paged)capacity=Math.Max(1,(int)MathF.Floor((maximum-head-footer-pager-4)/line));
		float bodyHeight=Math.Min(lines,capacity)*line+4,h=head+bodyHeight+pager+footer,x=(width-w)/2,y=height-h-12;
		float bodyY=y+head,actionY=bodyY+bodyHeight+pager+8,aboutY=actionY+row+6;
		return new(new(x,y,w,h),new(x+inset,bodyY,inner,bodyHeight),new(x+inset,actionY,inner,row),
			new(x+inset,aboutY,(inner-8)/2,secondary),new(x+w/2+4,aboutY,(inner-8)/2,secondary),
			new(x+inset,y+inset,inner,titleHeight),new(x+inset,y+inset+titleHeight+2,inner,roleHeight),
			new(x+inset,bodyY-6-storyHeight,inner,storyHeight),new(x+inset,bodyY+bodyHeight+6,80,24),
			new(x+inset+88,bodyY+bodyHeight+6,inner-176,24),new(x+w-inset-80,bodyY+bodyHeight+6,80,24));
	}
}
