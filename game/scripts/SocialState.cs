using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;

public readonly record struct SocialMessage(ulong Id,ulong Tick,string Kind,string Channel,ulong Player,string Name,string Text,ulong Target);
public readonly record struct SocialMember(ulong Id,string Name,Vector2 Position,int Health,int MaxHealth,bool Online);
public readonly record struct SocialInvite(ulong Id,ulong From,string Name,ulong ExpiresTick);
public sealed class SocialState
{
	private ulong lastEvent;
	private readonly List<SocialMessage> messages=new();
	private readonly HashSet<ulong> muted=new();
	private readonly List<SocialMember> members=new();
	private readonly List<SocialInvite> invites=new();
	public IReadOnlyList<SocialMessage> Messages=>messages;
	public IReadOnlyList<SocialMember> Members=>members;
	public IReadOnlyList<SocialInvite> Invites=>invites;
	public IEnumerable<ulong> Muted=>muted;
	public int OnlineCount {get;private set;}
	public int NearbyCount {get;private set;}
	public ulong PartyId {get;private set;}
	public ulong Leader {get;private set;}
	public int Revision {get;private set;}
	public ulong HistoryVersion {get;private set;}
	public bool IsMuted(ulong player)=>muted.Contains(player);
	public bool SetMuted(ulong player,bool value)
	{
		if(player==0 || value && !muted.Contains(player) && muted.Count>=128)return false;
		bool changed=value ? muted.Add(player) : muted.Remove(player);if(changed)Revision++;return true;
	}
	public void ClearMuted(){if(muted.Count>0){muted.Clear();Revision++;}}
	public void NewConnection(){lastEvent=0;ClearParty();OnlineCount=NearbyCount=0;}
	public void ClearParty(){PartyId=Leader=0;members.Clear();invites.Clear();}
	public bool Add(SocialMessage message)
	{
		if(message.Id<=lastEvent)return false;
		lastEvent=message.Id;if(IsMuted(message.Player))return false;
		Append(message);return true;
	}
	private void Append(SocialMessage message){messages.Add(message);if(messages.Count>64)messages.RemoveAt(0);HistoryVersion++;Revision++;}
	public void AddSystem(string text)=>Append(new(0,0,"system","system",0,"",text,0));
	public void ReadSnapshot(JsonElement root,int nearby)
	{
		int online=root.TryGetProperty("onlineCount",out JsonElement count) ? SocialProtocol.Int(count) : nearby;
		if(online<nearby || online>1000000)throw new JsonException("Invalid world presence.");
		List<SocialMember> nextMembers=new();List<SocialInvite> nextInvites=new();ulong partyId=0,leader=0;
		if(root.TryGetProperty("party",out JsonElement party) && party.ValueKind!=JsonValueKind.Null)
		{
			partyId=SocialProtocol.UInt(party,"id",true);leader=SocialProtocol.UInt(party,"leader",true);
			JsonElement array=party.GetProperty("members");if(array.ValueKind!=JsonValueKind.Array || array.GetArrayLength() is <1 or >4)throw new JsonException("Invalid party size.");
			HashSet<ulong> ids=new();foreach(JsonElement member in array.EnumerateArray())
			{
				ulong id=SocialProtocol.UInt(member,"id",true);if(!ids.Add(id))throw new JsonException("Duplicate party member.");
				float x=SocialProtocol.Finite(member,"x"),z=SocialProtocol.Finite(member,"z");int hp=SocialProtocol.Int(member.GetProperty("hp")),maximum=SocialProtocol.Int(member.GetProperty("maxHp"));
				if(hp<0 || maximum!=100 || hp>maximum)throw new JsonException("Invalid party health.");
				nextMembers.Add(new(id,SocialProtocol.Text(member,"name",32),new(x,z),hp,maximum,member.GetProperty("online").GetBoolean()));
			}
			if(!ids.Contains(leader))throw new JsonException("Party leader is missing.");
		}
		if(root.TryGetProperty("partyInvites",out JsonElement pending))
		{
			if(pending.ValueKind!=JsonValueKind.Array || pending.GetArrayLength()>16)throw new JsonException("Too many party invitations.");
			HashSet<ulong> ids=new();foreach(JsonElement invite in pending.EnumerateArray())
			{
				ulong id=SocialProtocol.UInt(invite,"id",true);if(!ids.Add(id))throw new JsonException("Duplicate invitation.");
				nextInvites.Add(new(id,SocialProtocol.UInt(invite,"from",true),SocialProtocol.Text(invite,"name",32),SocialProtocol.UInt(invite,"expiresTick")));
			}
		}
			PartyId=partyId;Leader=leader;OnlineCount=online;NearbyCount=nearby;members.Clear();members.AddRange(nextMembers);invites.Clear();invites.AddRange(nextInvites);
	}
}
public static class SocialProtocol
{
	public static ulong UInt(JsonElement value,string key,bool positive=false)
	{
		if(!value.TryGetProperty(key,out JsonElement field) || field.ValueKind!=JsonValueKind.Number || !field.TryGetUInt64(out ulong result) || positive && result==0)throw new JsonException("Invalid social identity/time.");return result;
	}
	public static int Int(JsonElement value){if(value.ValueKind!=JsonValueKind.Number || !value.TryGetInt32(out int result))throw new JsonException("Invalid social integer.");return result;}
	public static float Finite(JsonElement value,string key){float number=value.GetProperty(key).GetSingle();if(!float.IsFinite(number) || MathF.Abs(number)>100000)throw new JsonException("Invalid party position.");return number;}
	public static string Text(JsonElement value,string key,int bytes)
	{
		string text=value.GetProperty(key).GetString() ?? throw new JsonException("Missing social text.");
		if(System.Text.Encoding.UTF8.GetByteCount(text)>bytes || text.Length==0)throw new JsonException("Invalid social text length.");
		foreach(char c in text)if(char.IsControl(c))throw new JsonException("Invalid social text character.");return ItemIconText.Strip(text);
	}
	public static SocialMessage ReadMessage(JsonElement root)
	{
		if(Int(root.GetProperty("v"))!=1 || root.GetProperty("type").GetString()!="social")throw new JsonException("Invalid social packet.");
		JsonElement value=root.GetProperty("event");string kind=Text(value,"kind",12),channel=Text(value,"channel",12);
		if(kind is not ("chat" or "greet") || channel is not ("nearby" or "world" or "party"))throw new JsonException("Unknown social event.");
		return new(UInt(value,"id",true),UInt(value,"tick"),kind,channel,UInt(value,"player",true),Text(value,"name",32),Text(value,"text",240),value.TryGetProperty("target",out _) ? UInt(value,"target",true) : 0);
	}
}
