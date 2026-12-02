using System;
using System.Collections.Generic;
using System.Numerics;
using AetherCore;

public sealed partial class OathmereClient
{
	private readonly Dictionary<int,SocialLabelPlacement> socialLabelPlacements=new();
	private readonly List<SocialLabelRequest> socialLabelRequests=new();
	private readonly List<Vector4> socialLabelObstacles=new();
	private readonly List<ulong> expiredSpeech=new();
	private string PlayerLabelText(Actor actor)
	{
		var hp=PresentedHealth(actor);return actor.Name+(hp.Hp<hp.MaxHp ? $"  {hp.Hp}/{hp.MaxHp}" : "");
	}
	private void UpdateSocialLabels(float deltaTime)
	{
		if(!socialReady)return;
		expiredSpeech.Clear();
		foreach(var pair in speech)
		{
			pair.Value.Remaining-=float.IsFinite(deltaTime) ? MathF.Max(0,deltaTime) : 0;
			if(pair.Value.Remaining>0 && !social.IsMuted(pair.Key))continue;
			pair.Value.Label.Destroy();expiredSpeech.Add(pair.Key);
		}
		foreach(ulong id in expiredSpeech)speech.Remove(id);
		socialLabelRequests.Clear();
		if(WorldLabelsVisible)foreach(var pair in actors)
		{
			int id=pair.Key;Actor actor=pair.Value;
			bool speaking=speech.TryGetValue((ulong)id,out Speech? bubble),hovered=SocialPlayerHovered(id),party=IsSocialPartyMember(id);
			var hp=PresentedHealth(actor);
			if(!speaking && !hovered && !party && (id!=PlayerId || hp.Hp>=hp.MaxHp))continue;
			Vector2 anchor=hudViewport.ScreenToCanvas(Camera.WorldToScreen(actor.Entity.Position+Vector3.UnitY*2.25f));
			Vector2 nameSize=new(210,SocialLabelLayout.TextHeight(PlayerLabelText(actor),210,16));
			Vector2 speechSize=speaking ? new(270,MathF.Max(28,SocialLabelLayout.TextHeight(bubble!.Text,270,13))) : default;
			// Hover changes visibility, not ordering: promoting a displaced label under
			// the pointer would swap crowded names back and forth on successive frames.
			socialLabelRequests.Add(new(id,anchor,nameSize,speechSize,id==PlayerId ? 0 : party ? 1 : 2));
		}
		HudLayout hud=HudLayout.Calculate(HudWidth,HudHeight);socialLabelObstacles.Clear();
		socialLabelObstacles.Add(hud.Map);socialLabelObstacles.Add(hud.Vitals);socialLabelObstacles.Add(hud.Region);socialLabelObstacles.Add(TrackerRect());if(hud.HasRibbon)socialLabelObstacles.Add(hud.Ribbon);if(shellReady && xpPanel.ActiveInHierarchy)socialLabelObstacles.Add(hud.XpPill);if(BackpackVisible)socialLabelObstacles.Add(hud.Sidebar);
		socialLabelObstacles.Add(chatLayout.Panel);if(activityHudReady)socialLabelObstacles.Add(CurrentActivityLayout().Panel);
		if(partyToggle.IsValid && partyToggle.ActiveInHierarchy)socialLabelObstacles.Add(hudViewport.ScreenToCanvas(Ui.GetRect(partyToggle)));
		if(PartyRosterOpen)socialLabelObstacles.Add(partyRect);
		List<SocialLabelPlacement> placed=SocialLabelLayout.Place(socialLabelRequests,new(BackpackVisible ? hud.Sidebar.X-4 : HudWidth,HudHeight),socialLabelObstacles);
		socialLabelPlacements.Clear();foreach(SocialLabelPlacement group in placed)socialLabelPlacements.Add(group.Player,group);
		foreach(var pair in actors)
		{
			Vector3 anchor=pair.Value.Entity.Position+Vector3.UnitY*2.25f;
			if(socialLabelPlacements.TryGetValue(pair.Key,out SocialLabelPlacement group))
			{
				Vector2 projected=Camera.WorldToScreen(anchor);
				pair.Value.Label.Track(anchor,PlayerLabelText(pair.Value),HudScreen(Center(group.Name))-projected);
				if(speech.TryGetValue((ulong)pair.Key,out Speech? bubble))bubble.Label.Track(anchor,group.Speech.W>0 ? bubble.Text : "",HudScreen(Center(group.Speech))-projected);
			}
			else
			{
				pair.Value.Label.Track(anchor,"");
				if(speech.TryGetValue((ulong)pair.Key,out Speech? bubble))bubble.Label.Track(anchor,"");
			}
		}
		foreach(var pair in speech)if(pair.Key>int.MaxValue || !actors.ContainsKey((int)pair.Key))pair.Value.Label.Track(Vector3.Zero,"");
	}
	private static Vector2 Center(Vector4 rect)=>new(rect.X+rect.Z/2,rect.Y+rect.W/2);
}
