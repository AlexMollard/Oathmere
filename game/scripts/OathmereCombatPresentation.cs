using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;
using AetherCore;

public sealed partial class OathmereClient
{
	public string CombatPhase="idle",RecoveryFeedback="";
	public ulong CombatTarget,CombatSequence;
	public float CombatAuthoredTime=-1;
	public int CombatHitsShown,CombatMissesShown,EnemyCorpsesVisible;
	private readonly VillageNotice recoveryNotice=new();
	private readonly Dictionary<int,CombatPlate> combatPlates=new();
	private readonly List<CombatBadge> combatBadges=new();
	private readonly List<SocialLabelRequest> combatLabelRequests=new();
	private readonly List<Vector4> combatLabelObstacles=new();
	private sealed class CombatPlate
	{
		public required Actor Actor;
		public Entity Body,Text,Track,Fill;
		public Vector4 Bounds;
		public bool Visible;
	}
	private sealed class CombatBadge
	{
		public Entity Body,Text;
		public Vector3 Position;
		public double StartTick,EndTick;
		public bool Active;
		public string Value="";
		public ulong Target;
	}
	private Actor? CombatActor(ulong id)
	{
		if(id==(ulong)slimeId)return slime;
		if(id==(ulong)wardenId)return warden;
		if(TryFoe(id,out Foe? foe))return foe.Actor;
		return id<=int.MaxValue && actors.TryGetValue((int)id,out Actor? actor) ? actor : null;
	}
	private void ObserveCombat(Actor actor,int tick,bool alive,JsonElement source)
	{
		if(tick<=actor.CombatTick)return;
		if(!source.TryGetProperty("melee",out _))
		{
			actor.Motion.ObserveSnapshot(tick,actor.Hp,actor.Action);
			return;
		}
		if(!actor.Combat.Observe(tick,actor.Hp,actor.MaxHp,alive,actor.Action,source))
			throw new JsonException("Invalid public combat state.");
		actor.CombatObserved=true;actor.CombatTick=tick;
		if(actor.Player && actor.Combat.RecoverySnapshotTick==tick)
		{
			// This exact packet starts the new life even when the teleport is short.
			actor.Positions.Reset();actor.Positions.Observe(tick,actor.Target);
		}
	}
	private double CombatPresentationTick(Actor actor)
	{
		return actor.Player && actor.CombatObserved ? actor.CombatFrame.Tick : presentationTime.Tick;
	}
	private void ClearRecoveredBadges(Actor actor,ulong recovery)
	{
		foreach(CombatBadge badge in combatBadges)if(badge.Active && badge.StartTick<=recovery && CombatActor(badge.Target)==actor)
		{
			badge.Active=false;badge.Body.SetActive(false);badge.Text.SetActive(false);
		}
	}
	private void SampleCombat(Actor actor)
	{
		if(!actor.CombatObserved)return;
		double tick=actor.Player ? actor.Combat.PlayerPresentationTick(presentationTime.Tick) : presentationTime.Tick;
		actor.CombatFrame=actor.Combat.Sample(tick);
		ulong recovery=actor.Combat.LastRecoveryAt(tick);
		if(recovery>actor.RecoveryEpoch)
		{
			actor.RecoveryEpoch=recovery;actor.Motion.Reset();actor.Animation?.Reset();actor.Grounding?.Reset();
			ClearRecoveredBadges(actor,recovery);
		}
		actor.Motion.ObserveSnapshot((int)Math.Floor(actor.CombatFrame.Tick),actor.CombatFrame.Hp,actor.CombatFrame.Action);
	}
	private bool EnemyCombatVisible(Actor actor,bool authoritativeAlive)
	{
		if(!Connected||!actor.EnemyPresent)return false;
		if(!actor.CombatObserved)return authoritativeAlive;
		CombatPoseSample frame=actor.CombatFrame;
		if(frame.Alive)return true;
		if(frame.DeathTick==0)return false;
		float duration=actor.Animation?.Duration ?? 0;
		double hold=actor.Animation==null ? 1.45 : Math.Clamp(duration+.25f,1.5f,5);
		return presentationTime.Tick>=frame.DeathTick && presentationTime.Tick-frame.DeathTick<hold*20;
	}
	private void ResetEnemyCombatInterest(Actor actor)
	{
		actor.Entity.SetActive(false);
		if(!actor.EnemyPresent&&!actor.CombatObserved&&actor.CombatTick<0)return;
		actor.EnemyPresent=false;actor.Combat.Reset();actor.Motion.Reset();
		actor.CombatObserved=false;actor.CombatTick=-1;actor.CombatFrame=default;actor.Action="idle";
		actor.Animation?.Reset();actor.Grounding?.Reset();actor.Label.Track(Vector3.Zero,"");
		if(actor==slime){slimeGrounding.Reset();slimeCombatVisual?.Reset();SlimeCombatPhase="idle";}
		if(actor==warden)wardenCombat?.Reset();
	}
	private bool CombatPlateVisible(int id)=>combatPlates.TryGetValue(id,out CombatPlate? plate) && plate.Visible;
	private bool TryCombatPlateTarget(out int id)
	{
		Vector2 pointer=hudViewport.ScreenToCanvas(Input.MousePosition);
		foreach(var pair in combatPlates)if(pair.Value.Visible && SocialLabelLayout.Hit(pair.Value.Bounds,pointer)){id=pair.Key;return true;}
		id=0;return false;
	}
	private CombatPlate EnsureCombatPlate(int id,Actor actor)
	{
		if(combatPlates.TryGetValue(id,out CombatPlate? plate))return plate;
		plate=new(){Actor=actor,Body=Panel(Vector2.Zero,0,0,156,35),Text=TextElement(Vector2.Zero,0,0,156,22,"",12,Cream),Track=Panel(Vector2.Zero,0,0,144,5),Fill=Panel(Vector2.Zero,0,0,144,5)};
		Ui.SetImageColor(plate.Body,new(.075f,.09f,.08f,.93f));Ui.SetImageCornerRadius(plate.Body,4);
		Ui.SetImageColor(plate.Track,new(.025f,.035f,.03f,1));Ui.SetImageColor(plate.Fill,new(.56f,.64f,.35f,1));
		Ui.SetTextAlign(plate.Text,UiHAlign.Center,UiVAlign.Middle);Ui.SetTextWrap(plate.Text,false);
		combatPlates.Add(id,plate);return plate;
	}
	private void ShowImpact(MeleeImpact impact)
	{
		Actor? victim=CombatActor(impact.Target);
		if(victim==null || !victim.Entity.IsValid)return;
		if(victim.Player && impact.Tick<=victim.CombatFrame.LastDeathTick)return;
		CombatBadge? badge=null;
		foreach(CombatBadge candidate in combatBadges)if(!candidate.Active || presentationTime.Tick>=candidate.EndTick){badge=candidate;break;}
		if(badge==null && combatBadges.Count<12)
		{
			badge=new(){Body=Panel(Vector2.Zero,0,0,42,30),Text=TextElement(Vector2.Zero,0,0,42,30,"",20,Cream)};
			Ui.SetImageCornerRadius(badge.Body,6);Ui.SetTextAlign(badge.Text,UiHAlign.Center,UiVAlign.Middle);Ui.SetTextWrap(badge.Text,false);combatBadges.Add(badge);
		}
		if(badge==null)
		{
			badge=combatBadges[0];foreach(CombatBadge candidate in combatBadges)if(candidate.EndTick<badge.EndTick)badge=candidate;
		}
		badge.Active=true;badge.StartTick=impact.Tick;badge.EndTick=impact.Tick+24;badge.Target=impact.Target;
		badge.Position=victim.Entity.Position+Vector3.UnitY*(!victim.Player && victim.Animation==null ? .9f : 1.45f);
		badge.Value=impact.Outcome=="hit" ? impact.Damage.ToString(System.Globalization.CultureInfo.InvariantCulture) : "Miss";
		Ui.SetText(badge.Text,badge.Value);Ui.SetFontSize(badge.Text,impact.Outcome=="hit" ? 20 : 13);
		Ui.SetImageColor(badge.Body,impact.Outcome=="hit" ? new(.48f,.105f,.075f,.96f) : new(.13f,.20f,.24f,.94f));
		if(impact.Outcome=="hit")CombatHitsShown++;else CombatMissesShown++;
	}
	private void DrainCombat(Actor actor,bool local)
	{
		if(!actor.CombatObserved)return;
		while(actor.Combat.TryTakeImpact(presentationTime.Tick,out MeleeImpact impact))ShowImpact(impact);
		while(actor.Combat.TryTakeRecovery(CombatPresentationTick(actor),out _))if(local)recoveryNotice.Show("Recovered in Willowmere / belongings kept");
	}
	private void UpdateCombatPresentation(float deltaTime)
	{
		recoveryNotice.Tick(deltaTime);
		foreach(var pair in actors)DrainCombat(pair.Value,pair.Key==PlayerId);
		if(slime!=null)DrainCombat(slime,false);if(warden!=null)DrainCombat(warden,false);foreach(Foe foe in foes)DrainCombat(foe.Actor,false);
		RecoveryFeedback=recoveryNotice.TextFor("");
		EnemyCorpsesVisible=0;
		if(slime!=null && !(slime.CombatObserved ? slime.CombatFrame.Alive : slimeAlive) && slime.Entity.ActiveInHierarchy)EnemyCorpsesVisible++;
		if(warden!=null && !(warden.CombatObserved ? warden.CombatFrame.Alive : WardenAlive) && warden.Entity.ActiveInHierarchy)EnemyCorpsesVisible++;
		foreach(Foe foe in foes)if(!(foe.Actor.CombatObserved ? foe.Actor.CombatFrame.Alive : foe.Alive) && foe.Actor.Entity.ActiveInHierarchy)EnemyCorpsesVisible++;
		combatLabelRequests.Clear();combatLabelObstacles.Clear();
		combatLabelObstacles.AddRange(socialLabelObstacles);
		foreach(SocialLabelPlacement placement in socialLabelPlacements.Values)combatLabelObstacles.Add(placement.Bounds);
		bool visible=Connected && WorldLabelsVisible;
		void Plate(int id,Actor? actor,bool alive)
		{
			if(actor==null)return;
			CombatPlate plate=EnsureCombatPlate(id,actor);plate.Visible=false;
			if(!visible || !actor.Entity.ActiveInHierarchy)return;
			int hp=actor.CombatObserved ? actor.CombatFrame.Hp : actor.Hp,max=actor.CombatObserved ? actor.CombatFrame.MaxHp : actor.MaxHp;
			bool shownAlive=actor.CombatObserved ? actor.CombatFrame.Alive : alive;
			bool targeted=CurrentAction=="attack" && ActionTarget==id;
			if(shownAlive && !targeted && hoverTarget!=id && !(actor.CombatObserved && actor.CombatFrame.Melee.Target==(ulong)PlayerId && actor.CombatFrame.Melee.IsActiveAt(presentationTime.Tick)))return;
			Vector2 screen=Camera.WorldToScreen(actor.Entity.Position+Vector3.UnitY*(actor.Animation==null ? 1.5f : 2.7f));
			if(screen.X<0 || screen.Y<0)return;
			HudLayout hud=HudLayout.Calculate(HudWidth,HudHeight);Vector4 frame=hud.CombatTarget;
			combatLabelRequests.Add(new(id,Center(frame),new(frame.Z,frame.W),default,targeted ? -1 : 0));
			Ui.SetText(plate.Text,hud.Tiny ? actor.Name+"\n"+(shownAlive ? hp+"/"+max : "Defeated") : shownAlive ? actor.Name+"  "+hp+"/"+max : actor.Name+" / Defeated");
			Ui.SetTextLineHeight(plate.Text,hud.Tiny ? 12 : 18);
			Ui.SetTextColor(plate.Text,shownAlive ? targeted ? Gold : Cream : HudTheme.Muted);
		}
		Plate(slimeId,slime,slimeAlive);Plate(wardenId,warden,WardenAlive);
		foreach(Foe foe in foes)Plate(foe.Id,foe.Actor,foe.Alive);
		for(int index=0;index<combatBadges.Count;index++)
		{
			CombatBadge badge=combatBadges[index];badge.Active=badge.Active && presentationTime.Tick<badge.EndTick;
			badge.Body.SetActive(false);badge.Text.SetActive(false);
			if(!visible || !badge.Active)continue;
			Vector2 screen=Camera.WorldToScreen(badge.Position);
			if(screen.X<0 || screen.Y<0)continue;
			Vector2 anchor=hudViewport.ScreenToCanvas(screen);anchor.Y-=(float)Math.Clamp((presentationTime.Tick-badge.StartTick)/20,0,1.2)*22;
			combatLabelRequests.Add(new(int.MinValue+index,anchor,new(badge.Value=="Miss" ? 52 : MathF.Max(42,Ui.MeasureTextWidth(badge.Text,badge.Value)+14),30),default,1));
		}
		foreach(CombatPlate plate in combatPlates.Values){plate.Body.SetActive(false);plate.Text.SetActive(false);plate.Track.SetActive(false);plate.Fill.SetActive(false);}
		foreach(SocialLabelPlacement placement in SocialLabelLayout.Place(combatLabelRequests,new(HudWidth,HudHeight),combatLabelObstacles))
		{
			Vector4 rect=placement.Name;
			if(combatPlates.TryGetValue(placement.Player,out CombatPlate? plate))
			{
				plate.Visible=true;plate.Bounds=rect;Actor actor=plate.Actor;int hp=actor.CombatObserved ? actor.CombatFrame.Hp : actor.Hp,max=actor.CombatObserved ? actor.CombatFrame.MaxHp : actor.MaxHp;
				Place(plate.Body,Vector2.Zero,rect.X,rect.Y,rect.Z,rect.W);Place(plate.Text,Vector2.Zero,rect.X+4,rect.Y+1,rect.Z-8,HudLayout.Calculate(HudWidth,HudHeight).Tiny ? 24 : 22);
				Place(plate.Track,Vector2.Zero,rect.X+6,rect.Y+26,rect.Z-12,5);Place(plate.Fill,Vector2.Zero,rect.X+6,rect.Y+26,(rect.Z-12)*HudLayout.HealthFill(hp,max),5);
				plate.Body.SetActive(true);plate.Text.SetActive(true);plate.Track.SetActive(true);plate.Fill.SetActive(hp>0);
			}
			else
			{
				CombatBadge badge=combatBadges[placement.Player-int.MinValue];Place(badge.Body,Vector2.Zero,rect.X,rect.Y,rect.Z,rect.W);Place(badge.Text,Vector2.Zero,rect.X,rect.Y,rect.Z,rect.W);badge.Body.SetActive(true);badge.Text.SetActive(true);
			}
		}
	}
	private void ResetCombatPresentation()
	{
		slimeCombatVisual?.Reset();SlimeCombatPhase="idle";
		recoveryNotice.Clear();RecoveryFeedback="";CombatPhase="idle";CombatTarget=CombatSequence=0;CombatAuthoredTime=-1;CombatHitsShown=CombatMissesShown=EnemyCorpsesVisible=0;
		foreach(CombatBadge badge in combatBadges){badge.Active=false;badge.Body.SetActive(false);badge.Text.SetActive(false);}
		foreach(CombatPlate plate in combatPlates.Values){plate.Visible=false;plate.Body.SetActive(false);plate.Text.SetActive(false);plate.Track.SetActive(false);plate.Fill.SetActive(false);}
		void Clear(Actor? actor){if(actor!=null){actor.Combat.Reset();actor.Motion.Reset();actor.CombatObserved=false;actor.CombatTick=-1;}}
		Clear(slime);Clear(warden);foreach(Foe foe in foes){Clear(foe.Actor);foe.SlimeVisual?.Reset();}
	}
}
