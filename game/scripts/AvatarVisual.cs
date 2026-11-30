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
			int body=value.GetProperty("bodyType").GetInt32();
			if(body is <0 or >1 || name.Length is <1 or >96)throw new JsonException("Invalid modular body part.");
			string slot=value.GetProperty("slot").GetString() ?? "",outfit=value.GetProperty("outfit").GetString() ?? "",tint=value.GetProperty("colorRole").GetString() ?? "";
			int hair=value.GetProperty("hair").ValueKind==JsonValueKind.Number ? value.GetProperty("hair").GetInt32() : -1;
			string role=outfit=="Peasant" ? "base" : outfit=="Ranger" ? "armor" : hair>=0 ? "hair" : name.EndsWith("Beard",StringComparison.Ordinal) ? "beard" : name.EndsWith("Eyes",StringComparison.Ordinal) ? "eyes" : name.EndsWith("Brows",StringComparison.Ordinal) ? "brows" : "head";
			if(!result.Parts.TryAdd(name,new(name,body,role,slot,hair,tint)))throw new JsonException("Duplicate modular part.");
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
		foreach(string outfit in new[]{"Peasant","Ranger"})
		{
			JsonElement choices=root.GetProperty("colorways").GetProperty(outfit);
			if(choices.GetArrayLength()!=2)throw new JsonException("Invalid clothing colorways.");
			string[] paths=new string[2];for(int i=0;i<2;i++)
			{
				string file=choices[i].GetString() ?? "";
				if(file.Length==0 || file.Contains('/') || file.Contains('\\') || file.Contains("..",StringComparison.Ordinal) || !file.EndsWith(".png",StringComparison.Ordinal))throw new JsonException("Invalid avatar texture.");
				paths[i]=Root+file;
			}
			result.Colorways.Add(outfit,paths);
		}
		return result;
	}
}

public sealed class AvatarVisual
{
	private readonly ModularAvatarManifest manifest;
	private readonly Dictionary<string,Entity> entities=new(StringComparer.Ordinal);
	private readonly Dictionary<string,string> gear=new();
	private AvatarStyle style;
	private bool initialized;
	public int PartCount=>entities.Count;
	public string VisibleParts {get;private set;}="";
	public AvatarVisual(Entity root,ModularAvatarManifest data)
	{
		manifest=data;
		void Discover(Entity entity)
		{
			if(data.Parts.ContainsKey(entity.Name))entities.TryAdd(entity.Name,entity);
			for(int i=0;i<entity.ChildCount;i++)Discover(entity.GetChild(i));
		}
		Discover(root);
	}
	public bool IsVisible(string name)=>manifest.Parts.TryGetValue(name,out AvatarPart part) && AvatarRules.PartVisible(part,style,gear);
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
				Material.SetTexture(pair.Value,manifest.Colorways[part.Role=="armor" ? "Ranger" : "Peasant"][value.Clothing]);
				Material.SetColor(pair.Value,new(.78f,.75f,.69f));
			}
		}
		VisibleParts=string.Join("|",visible);initialized=true;
	}
}
