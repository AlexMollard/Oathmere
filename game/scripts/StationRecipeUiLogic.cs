using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;

public sealed record StationRecipe(string Id,string Name,string Skill,int Target,int Level,int Stage,string Command,string Output,int OutputCount,int Xp,float Seconds,IReadOnlyDictionary<string,int> Inputs,string Tool="",int FireSeconds=0)
{
	public bool Involves(string item)=>Tool==item || Inputs.ContainsKey(item);
	// A fire leaves nothing in the bag, so the logs stand for it.
	public string Picture {get {if(Output.Length>0)return Output;foreach(string item in Inputs.Keys)return item;return "";}}
}

public static class StationRecipeUiLogic
{
	public static IReadOnlyList<StationRecipe> Read(JsonElement root)
	{
		try{return ReadValidated(root);}
		catch(Exception error)when(error is KeyNotFoundException or InvalidOperationException or FormatException or OverflowException){throw new JsonException("Invalid station recipe catalog.",error);}
	}
	private static IReadOnlyList<StationRecipe> ReadValidated(JsonElement root)
	{
		List<StationRecipe> result=new();HashSet<string> ids=new(StringComparer.Ordinal);
		if(!root.TryGetProperty("recipes",out JsonElement recipes))return result;
		if(recipes.ValueKind!=JsonValueKind.Array || recipes.GetArrayLength()>256)throw new JsonException("Invalid station recipe catalog.");
		foreach(JsonElement value in recipes.EnumerateArray())
		{
			string Text(string key){string text=value.GetProperty(key).GetString() ?? "";if(text.Length is 0 or >96)throw new JsonException("Invalid recipe text.");return text;}
			int Count(string key,int min,int max){if(!value.GetProperty(key).TryGetInt32(out int count) || count<min || count>max)throw new JsonException("Invalid recipe count.");return count;}
			string id=Text("id"),command=Text("command"),skill=Text("requiredSkill");
			if(!ids.Add(id) || command is not ("interact" or "work") || Array.IndexOf(SkillUiLogic.Ids,skill)<0)throw new JsonException("Invalid recipe identity.");
			float seconds=value.GetProperty("seconds").GetSingle();if(!float.IsFinite(seconds) || seconds<=0 || seconds>60)throw new JsonException("Invalid recipe duration.");
			Dictionary<string,int> inputs=new(StringComparer.Ordinal);JsonElement materials=value.GetProperty("inputs");
			if(materials.ValueKind!=JsonValueKind.Object)throw new JsonException("Invalid recipe inputs.");
			foreach(JsonProperty input in materials.EnumerateObject())if(input.Name.Length is 0 or >64 || !input.Value.TryGetInt32(out int count) || count<=0 || count>1000000 || !inputs.TryAdd(input.Name,count))throw new JsonException("Invalid recipe input.");
			if(inputs.Count is 0 or >16)throw new JsonException("Invalid recipe material count.");
			int target=Count("target",0,int.MaxValue),fire=value.TryGetProperty("fireSeconds",out _) ? Count("fireSeconds",1,600) : 0,quantity=0;string item="",tool=target==0 ? Text("tool") : "";
			if(fire==0)
			{
				JsonElement output=value.GetProperty("output");item=output.GetProperty("item").GetString() ?? "";
				if(item.Length is 0 or >64 || !output.GetProperty("count").TryGetInt32(out quantity) || quantity<=0 || quantity>1000000)throw new JsonException("Invalid recipe output.");
			}
			else if(target!=0)throw new JsonException("Invalid fire recipe.");
			result.Add(new(id,Text("name"),skill,target,Count("requiredLevel",1,SkillUiLogic.MaxLevel),Count("requiredAdventureStage",0,4),command,item,quantity,Count("xp",0,1000000),seconds,inputs,tool,fire));
		}
		return result;
	}
	public static string Blocked(StationRecipe recipe,IReadOnlyDictionary<string,int> inventory,int level,int stage,Func<string,string>? itemName=null)
	{
		if(level<recipe.Level)return "Requires "+SkillUiLogic.SkillName(recipe.Skill)+" "+recipe.Level;
		if(stage<recipe.Stage)return "Requires village story stage "+recipe.Stage;
		if(recipe.Tool.Length>0 && (!inventory.TryGetValue(recipe.Tool,out int tools) || tools<1))return "You need "+(itemName?.Invoke(recipe.Tool) ?? recipe.Tool)+" in your bag";
		foreach(var input in recipe.Inputs)if(!inventory.TryGetValue(input.Key,out int count) || count<input.Value)return "Need more "+(itemName?.Invoke(input.Key) ?? input.Key.Replace('_',' '));
		return "";
	}
	// The most the bag's materials allow, up to the largest order the server takes.
	public static int Makeable(StationRecipe recipe,IReadOnlyDictionary<string,int> inventory)
	{
		int most=1000;foreach(var input in recipe.Inputs)most=Math.Min(most,inventory.TryGetValue(input.Key,out int owned) ? owned/input.Value : 0);return most;
	}
	public static IReadOnlyList<string> Lines(StationRecipe recipe,IReadOnlyDictionary<string,int> inventory,int level,int stage,Func<string,string> itemName)
	{
		List<string> lines=new(){recipe.FireSeconds>0 ? "A cooking fire for "+recipe.FireSeconds+" seconds" : itemName(recipe.Output)+" x"+recipe.OutputCount,recipe.Seconds.ToString("0.##",CultureInfo.InvariantCulture)+(recipe.Seconds==1 ? " second / " : " seconds / ")+recipe.Xp+" "+SkillUiLogic.SkillName(recipe.Skill)+" XP",SkillUiLogic.SkillName(recipe.Skill)+" "+level+" / Required "+recipe.Level};
		if(recipe.Stage>0)lines.Add("Story stage "+stage+" / Required "+recipe.Stage);
		if(recipe.Tool.Length>0)lines.Add("Uses "+itemName(recipe.Tool));
		foreach(var input in recipe.Inputs){inventory.TryGetValue(input.Key,out int owned);lines.Add(itemName(input.Key)+" "+owned+" / "+input.Value);}
		string blocked=Blocked(recipe,inventory,level,stage,itemName);lines.Add(blocked.Length==0 ? "Ready to craft" : blocked);return lines;
	}
	public static IReadOnlyList<string> Pages(IReadOnlyList<string> lines,int rows,float width,Func<string,float> measure)
	{
		List<string> wrapped=new();if(width<=0)return new[]{""};
		foreach(string line in lines)
		{
			string current="";foreach(string word in line.Split(' ',StringSplitOptions.RemoveEmptyEntries))
			{
				string next=current.Length==0 ? word : current+" "+word;
				if(current.Length>0 && measure(next)>width){wrapped.Add(current);current="";}
				string remaining=word;
				while(measure(remaining)>width && remaining.Length>1){int take=remaining.Length-1;while(take>1 && measure(remaining[..take])>width)take--;if(take>0 && char.IsHighSurrogate(remaining[take-1]))take--;if(take==0)take=1;wrapped.Add(remaining[..take]);remaining=remaining[take..];}
				current=current.Length==0 ? remaining : current+" "+remaining;
			}
			wrapped.Add(current);
		}
		rows=Math.Max(1,rows);List<string> pages=new();for(int i=0;i<wrapped.Count;i+=rows)pages.Add(string.Join("\n",wrapped.GetRange(i,Math.Min(rows,wrapped.Count-i))));if(pages.Count==0)pages.Add("");return pages;
	}
}
