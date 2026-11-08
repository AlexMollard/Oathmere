using System;
using System.Collections.Generic;
using System.Text.Json;

public readonly record struct AvatarStyle(int BodyType,int Hair,int Skin,int HairColor,int Clothing,bool Beard);
public readonly record struct AvatarPart(string Name,int BodyType,string Role,string Slot="",int Hair=-1,string Tint="");

public static class AvatarRules
{
	public static readonly string[] Slots={"weapon","head","body","legs","feet"};
	public static string EquipmentSlot(string item)=>item switch
	{
		"ranger_hood"=>"head","ranger_body"=>"body","ranger_legs"=>"legs","ranger_boots"=>"feet",
		_=>InventoryUiLogic.IsWeapon(item) ? "weapon" : ""
	};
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
		bool hood=equipment.TryGetValue("head",out string? head) && head=="ranger_hood";
		bool armor=equipment.TryGetValue(part.Slot,out string? item) && EquipmentSlot(item)==part.Slot;
		return part.Role switch
		{
			"head" or "eyes" or "brows"=>true,
			"hair"=>!hood && part.Hair==style.Hair,
			"beard"=>!hood && style.Beard,
			"base"=>!armor,
			"armor"=>armor,
			_=>false
		};
	}
	public static Dictionary<string,string> ReadEquipment(JsonElement value)
	{
		if(value.ValueKind!=JsonValueKind.Array || value.GetArrayLength()>5)throw new JsonException("Invalid equipment array.");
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
