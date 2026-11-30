using System;
using System.Collections.Generic;
using System.Text.Json;
using AetherCore;

public sealed partial class OathmereClient
{
	private ModularAvatarManifest? avatarManifest;
	private AvatarFootContactProfile? wardenFootContacts;
	private AvatarStyle localAppearance;
	private readonly Dictionary<string,string> localEquipment=new();
	public string VisibleAvatarParts="";
	public int AvatarPartCount,AvatarBodyType,AvatarHair,AvatarSkin,AvatarHairColor,AvatarClothing;
	public bool AvatarBeard;
	private string EquipmentAt(string slot)=>localEquipment.TryGetValue(slot,out string? item) ? item : "";
	private void ReadAvatarManifest()
	{
		avatarManifest=ModularAvatarManifest.Read(Assets.ReadText(ModularAvatarManifest.Root+"import-manifest.json"));
		string? contacts=Assets.ReadText("project://assets/models/MireWarden.contacts.json");
		if(!string.IsNullOrWhiteSpace(contacts)){using JsonDocument document=JsonDocument.Parse(contacts);wardenFootContacts=AvatarFootContactProfile.Read(document.RootElement);}
	}
	private void ReadActorAppearance(Actor actor,JsonElement player,bool local)
	{
		actor.Appearance=player.TryGetProperty("appearance",out JsonElement appearance) ? AvatarRules.ReadStyle(appearance) : default;
		actor.Equipment.Clear();
		if(player.TryGetProperty("equipment",out JsonElement equipment))foreach(var pair in AvatarRules.ReadEquipment(equipment))actor.Equipment.Add(pair.Key,pair.Value);
		if(local)
		{
			localAppearance=actor.Appearance;localEquipment.Clear();foreach(var pair in actor.Equipment)localEquipment.Add(pair.Key,pair.Value);
			EquippedWeapon=EquipmentAt("weapon");OnWardrobeSnapshot(localAppearance);
			AvatarBodyType=localAppearance.BodyType;AvatarHair=localAppearance.Hair;AvatarSkin=localAppearance.Skin;AvatarHairColor=localAppearance.HairColor;AvatarClothing=localAppearance.Clothing;AvatarBeard=localAppearance.Beard;
		}
	}
	private void ApplyActorAppearance(Actor actor,bool local)
	{
		bool preview=local && AppearanceOpen && appearancePreviewActive;
		actor.Avatar?.Apply(preview ? appearancePreview : actor.Appearance,AvatarPortraitVisibility.Equipment(preview,actor.Equipment));
		AvatarStyle style=preview ? appearancePreview : actor.Appearance;
		bool armored=!preview && actor.Equipment.TryGetValue("feet",out string? feet) && feet=="ranger_boots";
		actor.Grounding?.Configure(actor==warden ? wardenFootContacts : avatarManifest?.FootContacts[style.BodyType*2+(armored ? 1 : 0)]);
		if(local){VisibleAvatarParts=actor.Avatar?.VisibleParts ?? "Model";AvatarPartCount=actor.Avatar?.PartCount ?? 1;}
	}
}
