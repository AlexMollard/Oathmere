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

public readonly record struct StoryDialogueLayout(Vector4 Panel,Vector4 Body,Vector4 Action,Vector4 About,Vector4 Close)
{
	public static StoryDialogueLayout Calculate(float width,float height)
	{
		float w=MathF.Min(560,width-24),h=MathF.Min(height-24,height<400 ? 252 : 292),x=(width-w)/2,y=height-h-12;
		float row=height<400 ? 28 : 32;
		return new(new(x,y,w,h),new(x+18,y+48,w-36,h-48-2*row-30),
			new(x+18,y+h-2*row-22,w-36,row),new(x+18,y+h-row-12,(w-44)/2,row),new(x+w/2+4,y+h-row-12,(w-44)/2,row));
	}
}
