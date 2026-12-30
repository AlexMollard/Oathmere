using System;
using System.Collections.Generic;
using System.Text.Json;

public readonly record struct AvatarStyle(int BodyType,int Hair,int Skin,int HairColor,int Clothing,bool Beard);
public readonly record struct AvatarPart(string Name,int BodyType,string Role,string Slot="",int Hair=-1,string Tint="",string Set="");

public static class AvatarRules
{
	public static readonly string[] Slots={"weapon","offhand","head","body","hands","legs","feet","trinket"};
	public static string EquipmentSlot(string item)=>InventoryUiLogic.EquipmentSlot(item);
	// Two wearable sets, worn by both metals and both leathers in their own colour.
	public static string ArmorSet(string item)=>item.StartsWith("copper_",StringComparison.Ordinal) || item.StartsWith("iron_",StringComparison.Ordinal) || item.StartsWith("steel_",StringComparison.Ordinal) ? "plate" : item.StartsWith("ranger_",StringComparison.Ordinal) || item.StartsWith("hound_",StringComparison.Ordinal) || item.StartsWith("boar_",StringComparison.Ordinal) ? "leather" : "";
	public static bool Valid(AvatarStyle value)=>value.BodyType is >=0 and <=1 && value.Hair is >=0 and <=5 && value.Skin is >=0 and <=3 && value.HairColor is >=0 and <=3 && value.Clothing is >=0 and <=1;
	public static AvatarStyle ReadStyle(JsonElement value)
	{
		if(value.ValueKind!=JsonValueKind.Object)throw new JsonException("Appearance must be an object.");
		HashSet<string> seen=new();
		foreach(JsonProperty field in value.EnumerateObject())
			if(field.Name is not ("bodyType" or "hair" or "skin" or "hairColor" or "clothing" or "beard") || !seen.Add(field.Name))throw new JsonException("Unexpected or duplicate appearance field.");
		if(seen.Count!=6)throw new JsonException("Appearance must contain all six fields.");
		int Number(string name,int maximum)
		{
			JsonElement field=value.GetProperty(name);
			if(field.ValueKind!=JsonValueKind.Number || !field.TryGetInt32(out int number) || number<0 || number>maximum)throw new JsonException("Invalid appearance "+name+".");
			return number;
		}
		JsonElement beard=value.GetProperty("beard");
		if(beard.ValueKind is not (JsonValueKind.True or JsonValueKind.False))throw new JsonException("Invalid beard choice.");
		return new(Number("bodyType",1),Number("hair",5),Number("skin",3),Number("hairColor",3),Number("clothing",1),beard.GetBoolean());
	}
	public static string StyleJson(AvatarStyle value)
	{
		if(!Valid(value))throw new ArgumentOutOfRangeException(nameof(value));
		return "{\"bodyType\":"+value.BodyType+",\"hair\":"+value.Hair+",\"skin\":"+value.Skin+",\"hairColor\":"+value.HairColor+",\"clothing\":"+value.Clothing+",\"beard\":"+(value.Beard ? "true" : "false")+"}";
	}
	public static bool PartVisible(AvatarPart part,AvatarStyle style,IReadOnlyDictionary<string,string> equipment)
	{
		if(part.BodyType>=0 && part.BodyType!=style.BodyType)return false;
		string head=equipment.TryGetValue("head",out string? headItem) ? ArmorSet(headItem) : "";
		string worn=equipment.TryGetValue(part.Slot,out string? item) && EquipmentSlot(item)==part.Slot ? ArmorSet(item) : "";
		return part.Role switch
		{
			"head" or "eyes" or "brows"=>true,
			"hair"=>head.Length==0 && part.Hair==style.Hair,
			"beard"=>head!="leather" && style.Beard,
			"base"=>worn!="leather" && !(worn=="plate" && part.Name.EndsWith("PeasantBody",StringComparison.Ordinal)), // Plate straps over the plain clothes; its shirt is cut to fit.
			"armor"=>worn.Length>0 && worn==part.Set,
			_=>false
		};
	}
	public static Dictionary<string,string> ReadEquipment(JsonElement value)
	{
		if(value.ValueKind!=JsonValueKind.Array || value.GetArrayLength()>Slots.Length)throw new JsonException("Invalid equipment array.");
		Dictionary<string,string> result=new();
		foreach(JsonElement entry in value.EnumerateArray())
		{
			if(entry.ValueKind!=JsonValueKind.Object || !entry.TryGetProperty("slot",out JsonElement slotValue) || !entry.TryGetProperty("item",out JsonElement itemValue) || slotValue.ValueKind!=JsonValueKind.String || itemValue.ValueKind!=JsonValueKind.String)throw new JsonException("Invalid equipment entry.");
			string slot=slotValue.GetString()!,item=itemValue.GetString()!;
			if(slot.Length==0 || EquipmentSlot(item)!=slot || !result.TryAdd(slot,item))throw new JsonException("Invalid or duplicate equipment slot.");
			HashSet<string> seen=new();foreach(JsonProperty field in entry.EnumerateObject())if(field.Name is not ("slot" or "item") || !seen.Add(field.Name))throw new JsonException("Unexpected or duplicate equipment field.");
		}
		return result;
	}
}
