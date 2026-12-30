using System;
using System.Collections.Generic;
using System.Text.Json;
using AetherCore;

public sealed partial class OathmereClient
{
	private ModularAvatarManifest? avatarManifest;
	private AvatarFootContactProfile? wardenFootContacts,ghoulFootContacts;
	private AvatarStyle localAppearance;
	private readonly Dictionary<string,string> localEquipment=new();
	public string VisibleAvatarParts="";
	public int AvatarPartCount,AvatarBodyType,AvatarHair,AvatarSkin,AvatarHairColor,AvatarClothing;
	public bool AvatarBeard;
	// The tool in hand: the worn weapon when it matches, else the best one carried, else a plain one.
	private string HeldItem(Actor actor,string tool,bool local)
	{
		if(actor.Equipment.TryGetValue("weapon",out string? weapon) && CharacterAnimationState.Held(weapon)==tool)return weapon;
		string best=tool switch{"ToolHammer"=>"iron_hammer","ToolRod"=>"reed_rod",_=>"bronze_tool"};
		if(local)foreach(string item in InventoryUiLogic.ItemOrder)if(inventory.TryGetValue(item,out int count) && count>0 && InventoryUiLogic.IsWeapon(item) && CharacterAnimationState.Held(item)==tool)best=item;
		return best;
	}
	private string EquipmentAt(string slot)=>localEquipment.TryGetValue(slot,out string? item) ? item : "";
	private void ReadAvatarManifest()
	{
		avatarManifest=ModularAvatarManifest.Read(Assets.ReadText(ModularAvatarManifest.Root+"import-manifest.json"));
		wardenFootContacts=ReadFootContacts("project://assets/models/MireWarden.contacts.json");
		ghoulFootContacts=ReadFootContacts("project://assets/models/QuarryGhoul.contacts.json");
	}
	private static AvatarFootContactProfile? ReadFootContacts(string path)
	{
		string? contacts=Assets.ReadText(path);if(string.IsNullOrWhiteSpace(contacts))return null;
		using JsonDocument document=JsonDocument.Parse(contacts);return AvatarFootContactProfile.Read(document.RootElement);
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
		bool armored=!preview && actor.Equipment.TryGetValue("feet",out string? feet) && AvatarRules.ArmorSet(feet)=="leather";
		actor.Grounding?.Configure(actor==warden ? wardenFootContacts : !actor.Player && actor.Avatar==null && avatarManifest!=null ? ghoulFootContacts : avatarManifest?.FootContacts[style.BodyType*2+(armored ? 1 : 0)]);
		if(local){VisibleAvatarParts=actor.Avatar?.VisibleParts ?? "Model";AvatarPartCount=actor.Avatar?.PartCount ?? 1;}
	}
}
