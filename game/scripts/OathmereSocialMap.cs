using System;
using System.Numerics;
using AetherCore;

public sealed partial class OathmereClient
{
	private readonly Entity[] partyMapMarkers=new Entity[4];
	private bool IsSocialPartyMember(int id)
	{
		foreach(SocialMember member in social.Members)if(member.Id==(ulong)id)return true;return false;
	}
	private bool SocialPlayerHovered(int id)
	{
		if(!actors.TryGetValue(id,out Actor? actor) || id==PlayerId || !WorldLabelsVisible)return false;
		if(SocialLabelHit(id,actor,out _))return true;
		return TryInteractionRay(out Vector3 origin,out Vector3 direction) && WorldInteractionMath.TryBounds(origin,direction,actor.Entity.Position+new Vector3(-.35f,0,-.35f),actor.Entity.Position+new Vector3(.35f,2,.35f),out _);
	}
	private bool SocialLabelHit(int id,Actor actor,out float score)
	{
		score=float.PositiveInfinity;Vector2 pointer=Input.MousePosition;
		if(actor.Label.Element.ActiveInHierarchy)
		{
			Vector2 center=Camera.WorldToScreen(actor.Entity.Position+new Vector3(0,2.25f,0));float width=Math.Clamp((actor.Name.Length+(actor.Hp<actor.MaxHp ? 10 : 0))*8,36,210);
			if(ChatUiLogic.LabelHit(pointer,center,width,25))score=Vector2.DistanceSquared(pointer,center);
		}
		if(speech.TryGetValue((ulong)id,out Speech? bubble) && bubble.Remaining>0 && bubble.Label.Element.ActiveInHierarchy)
		{
			Vector2 center=Camera.WorldToScreen(actor.Entity.Position+Vector3.UnitY*2.8f);
			if(ChatUiLogic.LabelHit(pointer,center,Math.Clamp(bubble.Text.Length*7,36,270),28))score=MathF.Min(score,Vector2.DistanceSquared(pointer,center));
		}
		return float.IsFinite(score);
	}
	private void UpdatePartyMapMarkers(WorldMapView view,Vector4 viewport)
	{
		for(int i=0;i<partyMapMarkers.Length;i++)
		{
			bool show=Connected && i<social.Members.Count && social.Members[i].Online && social.Members[i].Id!=(ulong)PlayerId;
			Vector4 rect=default;if(show)show=view.Feature(social.Members[i].Position,Vector2.Zero,viewport,7,out rect);
			if(!partyMapMarkers[i].IsValid && show){partyMapMarkers[i]=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(partyMapMarkers[i],new(.4f,.88f,.98f,1));}
			if(!partyMapMarkers[i].IsValid)continue;
			partyMapMarkers[i].SetActive(show);if(show)Place(partyMapMarkers[i],Vector2.Zero,rect.X,rect.Y,rect.Z,rect.W);
		}
	}
	private bool TrySocialPlayer(out int id)
	{
		id=0;if(!TryInteractionRay(out Vector3 origin,out Vector3 direction))return false;
		float nearest=float.PositiveInfinity,labelScore=float.PositiveInfinity;int labelId=0;
		foreach(var pair in actors)
		{
			if(pair.Key==PlayerId)continue;Vector3 position=pair.Value.Entity.Position;
			if(WorldLabelsVisible && SocialLabelHit(pair.Key,pair.Value,out float score) && (score<labelScore || score==labelScore && pair.Key<labelId)){labelScore=score;labelId=pair.Key;}
			if(WorldInteractionMath.TryBounds(origin,direction,position+new Vector3(-.35f,0,-.35f),position+new Vector3(.35f,2,.35f),out float distance) && distance<nearest){nearest=distance;id=pair.Key;}
		}
		if(labelId>0)id=labelId;return id>0;
	}
	private bool TrySocialLabel(out int id)
	{
		id=0;if(!WorldLabelsVisible)return false;float nearest=float.PositiveInfinity;
		foreach(var pair in actors)if(pair.Key!=PlayerId && SocialLabelHit(pair.Key,pair.Value,out float score) && (score<nearest || score==nearest && pair.Key<id)){nearest=score;id=pair.Key;}
		return id>0;
	}
}
