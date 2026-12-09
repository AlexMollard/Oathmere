using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;
using AetherCore;

public sealed partial class OathmereClient
{
	public int AdventureStage,ContractsCompleted,CopperBars,CopperSwords,Bread,WardenHealth;
	public bool WardenAlive;
	public float StopActionX,StopActionY;
	public string JournalObjective="";
	private sealed class Station
	{
		public int Id;
		public string Name="",Description="";
		public Vector3 Position;
		public Entity Entity;
		public WorldLabel Label=null!;
	}
	private readonly List<Station> stations=new();
	private Actor? warden;
	private WardenCombatVisual? wardenCombat;
	public string WardenAttackPhase=>wardenCombat?.Phase ?? "idle";
	public float WardenAttackRemaining=>wardenCombat?.SecondsRemaining ?? 0;
	public float WardenAttackSeconds=>WardenAttackRemaining;
	public bool WardenLocalThreat=>Connected && actors.TryGetValue(PlayerId,out Actor? local) && wardenCombat?.Contains(local.Entity.Position)==true;
	private float WardenSurface(float x,float z)=>terrainSurface.Height(x,z)+HouseFloorHeight(new(x,0,z));
	private void UpdateWardenCombat(float deltaTime)=>wardenCombat?.Step(deltaTime,Connected && WardenAlive);
	private int wardenId;
	private Entity adventurePanel;
	private void ReadAdventure(JsonElement root)
	{
		if(root.TryGetProperty("stations",out JsonElement fixtures)) foreach(JsonElement fixture in fixtures.EnumerateArray())
		{
			Station station=new() {Id=Integer(fixture,"id"),Name=Text(fixture,"name"),Description=Text(fixture,"description"),Position=Position(fixture)};
			station.Entity=Scene.Instantiate(Text(fixture,"prefab"),station.Position);
			if(!station.Entity.IsValid) throw new InvalidOperationException("Missing station prefab: "+Text(fixture,"prefab"));
			station.Label=Label(13);stations.Add(station);
		}
		if(root.TryGetProperty("warden",out JsonElement enemy))
		{
			wardenId=Integer(enemy,"id");warden=Spawn("MireWarden",Position(enemy),Text(enemy,"name"));warden.Entity.SetActive(false);
			wardenCombat=new(canvas,WardenSurface);
		}
		// RsQuest rail: a dark wash fading to the right; the shell draws its rows on top.
		adventurePanel=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(adventurePanel,Vector4.One);
		Ui.SetImageGradient(adventurePanel,UiGradient.Linear,new(18/255f,11/255f,9/255f,.86f),new(18/255f,11/255f,9/255f,.62f),new(18/255f,11/255f,9/255f,0),.7f,90);
		LayoutAdventure();
	}
	private void LayoutAdventure()
	{
		if(!adventurePanel.IsValid) return;
		Vector4 rect=TrackerRect();
		Place(adventurePanel,Vector2.Zero,rect.X,rect.Y,rect.Z,rect.W);ObjectiveX=(rect.X+rect.Z/2)*HudScale;ObjectiveY=(rect.Y+rect.W/2)*HudScale;
	}
	private void UpdateAdventure()
	{
		JournalObjective=Connected ? AdventureUiLogic.Journal(AdventureStage,Logs,Ore,CopperBars,CopperSwords>0 || EquippedWeapon=="copper_sword",ContractsCompleted) : "A LIGHT IN THE MIRE\nReconnect to continue your adventure.";
		if(adventurePanel.IsValid)
		{
			JourneyGoal? local=TrackedLocalJourney();JourneyGoal goal=local ?? MainJourney();
			UpdateTracker(goal,local==null,local?.Title ?? "");
		}
		foreach(Station station in stations) station.Label.Track(station.Position+Vector3.UnitY*2,Connected && WorldLabelsVisible && HudLayout.ShowWorldLabel(station.Id,hoverTarget) ? station.Name+" / "+ItemIconText.Names(AdventureUiLogic.StationAction(station.Id),ItemName) : "");
		if(warden!=null) warden.Label.Track(warden.Target+Vector3.UnitY*2.5f,Connected && WorldLabelsVisible && !CombatPlateVisible(wardenId) && HudLayout.ShowWorldLabel(wardenId,hoverTarget,CurrentAction=="attack" && ShowTarget(wardenId,warden.Target)) ? EnemyHealthLabel(warden,WardenAlive,"Mire Warden") : "");
	}
	private void ReadAdventureSnapshot(JsonElement root)
	{
		AdventureStage=root.TryGetProperty("adventureStage",out JsonElement stage) ? stage.GetInt32() : QuestComplete ? 1 : 0;
		ContractsCompleted=root.TryGetProperty("contractsCompleted",out JsonElement count) ? count.GetInt32() : 0;
		CopperBars=inventory.TryGetValue("copper_bar",out int bars) ? bars : 0;
		CopperSwords=inventory.TryGetValue("copper_sword",out int swords) ? swords : 0;
		Bread=inventory.TryGetValue("bread",out int bread) ? bread : 0;
		WardenAlive=false;WardenHealth=0;
		if(warden!=null)
		{
			bool wardenPresent=false;
			foreach(JsonElement enemy in root.GetProperty("enemies").EnumerateArray()) if(Integer(enemy,"id")==wardenId)
			{
				wardenPresent=true;warden.EnemyPresent=true;
				WardenAlive=enemy.GetProperty("alive").GetBoolean();WardenHealth=warden.Hp=Integer(enemy,"hp");warden.MaxHp=Integer(enemy,"maxHp");warden.Target=Position(enemy);warden.Entity.Position=warden.Target;
				ObserveCombat(warden,Integer(root,"tick"),WardenAlive,enemy);
				wardenCombat?.Observe(Integer(root,"tick"),WardenAlive,enemy);
			}
			if(!wardenPresent)ResetEnemyCombatInterest(warden);
		}
	}
	private void ResetAdventure()
	{
		wardenCombat?.Reset();
		AdventureStage=ContractsCompleted=CopperBars=CopperSwords=Bread=WardenHealth=0;WardenAlive=false;
		if(warden!=null) {warden.Entity.SetActive(false);warden.Label.Track(Vector3.Zero,"");}
		foreach(Station station in stations) station.Label.Track(Vector3.Zero,"");
	}
	private void DestroyAdventure()
	{
		wardenCombat?.Destroy();wardenCombat=null;
		foreach(Station station in stations) {station.Label.Destroy();DestroyOwned(station.Entity);}stations.Clear();
		if(warden!=null) {warden.Label.Destroy();DestroyOwned(warden.Entity);warden=null;}
		adventurePanel=default;
	}
}
