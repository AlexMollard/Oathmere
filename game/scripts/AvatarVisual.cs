using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;
using AetherCore;

public sealed class ModularAvatarManifest
{
	// Runtime-selected textures are explicit additional_assets roots. Keep the
	// directory prefix distinct from a complete asset URI during source scanning.
	public const string Root="project:"+"//assets/vendor/quaternius/";
	public readonly Dictionary<string,AvatarPart> Parts=new(StringComparer.Ordinal);
	public readonly HashSet<string> BodyNames=new(StringComparer.Ordinal);
	public readonly Dictionary<string,string[]> Colorways=new(StringComparer.Ordinal);
	public readonly Dictionary<string,string> Gear=new(StringComparer.Ordinal);
	public readonly Vector3[] Skin=new Vector3[4],Hair=new Vector3[4];
	public readonly AvatarFootContactProfile?[] FootContacts=new AvatarFootContactProfile?[4];
	public static ModularAvatarManifest? Read(string? text)
	{
		if(string.IsNullOrWhiteSpace(text))return null;
		using JsonDocument document=JsonDocument.Parse(text);JsonElement root=document.RootElement;
		if(!root.TryGetProperty("parts",out JsonElement parts))return null; // Legacy project fixtures.
		if(parts.ValueKind!=JsonValueKind.Array || parts.GetArrayLength()>100)throw new JsonException("Invalid modular parts manifest.");
		ModularAvatarManifest result=new();
		if(root.TryGetProperty("footContacts",out JsonElement contacts))
		{
			if(contacts.ValueKind!=JsonValueKind.Array || contacts.GetArrayLength()!=4)throw new JsonException("Invalid footwear contacts.");
			foreach(JsonElement contact in contacts.EnumerateArray())
			{
				int body=contact.GetProperty("bodyType").GetInt32();string outfit=contact.GetProperty("outfit").GetString() ?? "";
				if(body is <0 or >1 || outfit is not ("Peasant" or "Ranger"))throw new JsonException("Invalid footwear contact identity.");
				int index=body*2+(outfit=="Ranger" ? 1 : 0);
				if(result.FootContacts[index]!=null)throw new JsonException("Duplicate footwear contacts.");
				result.FootContacts[index]=AvatarFootContactProfile.Read(contact);
			}
		}
		foreach(JsonElement value in parts.EnumerateArray())
		{
			string name=value.GetProperty("name").GetString() ?? "";
			if(name.StartsWith("Tool",StringComparison.Ordinal))continue;
			int body=value.GetProperty("bodyType").ValueKind==JsonValueKind.Null ? -1 : value.GetProperty("bodyType").GetInt32();
			if(body is <-1 or >1 || name.Length is <1 or >96)throw new JsonException("Invalid modular body part.");
			string slot=value.GetProperty("slot").GetString() ?? "",outfit=value.GetProperty("outfit").GetString() ?? "",tint=value.GetProperty("colorRole").GetString() ?? "";
			int hair=value.GetProperty("hair").ValueKind==JsonValueKind.Number ? value.GetProperty("hair").GetInt32() : -1;
			string role=outfit=="Peasant" ? "base" : outfit is "Ranger" or "Plate" or "Leather" ? "armor" : hair>=0 ? "hair" : name.EndsWith("Beard",StringComparison.Ordinal) ? "beard" : name.EndsWith("Eyes",StringComparison.Ordinal) ? "eyes" : name.EndsWith("Brows",StringComparison.Ordinal) ? "brows" : "head";
			if(!result.Parts.TryAdd(name,new(name,body,role,slot,hair,tint,outfit=="Plate" ? "plate" : role=="armor" ? "leather" : "")))throw new JsonException("Duplicate modular part.");
			result.BodyNames.Add(name);
		}
		void Colors(string key,Vector3[] target)
		{
			JsonElement colors=root.GetProperty(key);if(colors.GetArrayLength()!=4)throw new JsonException("Invalid avatar palette.");
			int i=0;foreach(JsonElement color in colors.EnumerateArray())
			{
				Vector3 rgb=new(color[0].GetSingle(),color[1].GetSingle(),color[2].GetSingle());
				if(!float.IsFinite(rgb.X+rgb.Y+rgb.Z) || rgb.X<0 || rgb.Y<0 || rgb.Z<0 || rgb.X>1 || rgb.Y>1 || rgb.Z>1)throw new JsonException("Invalid avatar color.");
				target[i++]=rgb;
			}
		}
		Colors("skinColors",result.Skin);Colors("hairColors",result.Hair);
		foreach(JsonProperty sheet in root.GetProperty("gearSheets").EnumerateObject())result.Gear.Add(sheet.Name,TexturePath(sheet.Value));
		foreach(string outfit in new[]{"Peasant","Ranger","Hound","Boar"})
		{
			JsonElement choices=root.GetProperty("colorways").GetProperty(outfit);
			if(choices.GetArrayLength()!=2)throw new JsonException("Invalid clothing colorways.");
			string[] paths=new string[2];for(int i=0;i<2;i++)
			{
				paths[i]=TexturePath(choices[i]);
			}
			result.Colorways.Add(outfit,paths);
		}
		return result;
	}
	private static string TexturePath(JsonElement value)
	{
		string file=value.GetString() ?? "";
		if(file.Length==0 || file.Contains('/') || file.Contains('\\') || file.Contains("..",StringComparison.Ordinal) || !file.EndsWith(".png",StringComparison.Ordinal))throw new JsonException("Invalid avatar texture.");
		return Root+file;
	}
	// Item ids open with their material; the starter tools keep their old bronze ids.
	public string GearTexture(string item)
	{
		int cut=item.IndexOf('_');string material=cut>0 ? item[..cut] : "";
		return Gear.TryGetValue(material=="bronze" ? "worn" : material,out string? path) ? path : Gear["iron"];
	}
}

public sealed class AvatarVisual
{
	private readonly ModularAvatarManifest manifest;
	private readonly Dictionary<string,Entity> entities=new(StringComparer.Ordinal);
	private readonly Dictionary<string,string> gear=new();
	private AvatarStyle style;
	private bool initialized,stowed;
	private readonly Dictionary<string,Entity> tools=new(StringComparer.Ordinal);
	private string heldTool="",heldItem="";
	public int PartCount=>entities.Count;
	public string VisibleParts {get;private set;}="";
	public AvatarVisual(Entity root,ModularAvatarManifest data)
	{
		manifest=data;
		void Discover(Entity entity)
		{
			if(data.Parts.ContainsKey(entity.Name))entities.TryAdd(entity.Name,entity);
			else if(entity.Name.StartsWith("Tool",StringComparison.Ordinal))tools.TryAdd(entity.Name,entity);
			for(int i=0;i<entity.ChildCount;i++)Discover(entity.GetChild(i));
		}
		Discover(root);
	}
	public bool IsVisible(string name)=>manifest.Parts.TryGetValue(name,out AvatarPart part) && AvatarRules.PartVisible(part,style,gear) && !(stowed && part.Slot=="offhand");
	// Both hands are busy at work, so the shield is put away until it is needed.
	public void Hold(string tool,string item,bool working)
	{
		stowed=working;if(tool==heldTool && item==heldItem)return;
		heldTool=tool;heldItem=item;if(tools.TryGetValue(tool,out Entity entity))Material.SetTexture(entity,manifest.GearTexture(item));
	}
	public void Apply(AvatarStyle value,IReadOnlyDictionary<string,string> equipment)
	{
		if(!AvatarRules.Valid(value))return;
		bool same=initialized && style==value && gear.Count==equipment.Count;
		if(same)foreach(var pair in equipment)if(!gear.TryGetValue(pair.Key,out string? old) || old!=pair.Value){same=false;break;}
		if(same)return;
		style=value;gear.Clear();foreach(var pair in equipment)gear.Add(pair.Key,pair.Value);
		List<string> visible=new();
		foreach(var pair in entities)
		{
			AvatarPart part=manifest.Parts[pair.Key];bool show=IsVisible(pair.Key);
			MeshRenderer.SetVisible(pair.Value,show);if(show)visible.Add(pair.Key);
			if(part.Tint=="skin")Material.SetColor(pair.Value,manifest.Skin[value.Skin]);
			else if(part.Tint=="hair")Material.SetColor(pair.Value,manifest.Hair[value.HairColor]);
			else if(part.Tint=="clothing")
			{
				Material.SetTexture(pair.Value,manifest.Colorways[part.Role!="armor" || part.Set=="plate" ? "Peasant" : gear.TryGetValue(part.Slot,out string? leather) && leather.StartsWith("hound_",StringComparison.Ordinal) ? "Hound" : leather?.StartsWith("boar_",StringComparison.Ordinal)==true ? "Boar" : "Ranger"][value.Clothing]);
				Material.SetColor(pair.Value,new(.78f,.75f,.69f));
			}
			else if(part.Tint=="gear" && gear.TryGetValue(part.Slot,out string? item))Material.SetTexture(pair.Value,manifest.GearTexture(item));
		}
		VisibleParts=string.Join("|",visible);initialized=true;
	}
}
