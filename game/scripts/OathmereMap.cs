using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;
using AetherCore;

public sealed partial class OathmereClient
{
	public bool MapExpanded,MapHasDestination,MapPanning;
	public float MapCloseX,MapCloseY,MapZoom=1,MapCenterX,MapCenterZ,MapDestinationX,MapDestinationZ;
	public float MapZoomOutX,MapZoomOutY,MapZoomInX,MapZoomInY,MapFitX,MapFitY,MapLocateX,MapLocateY,MapObjectiveX,MapObjectiveY,MapTravelX,MapTravelY;
	public string MapHoverName="",MapInspection="",MapSelectionName="",MapDestinationInfo="",CurrentRegion="Willowmere";
	private Entity mapCloseButton,mapLegend,mapPlayerHalo,mapDestination,mapPathClip,mapPathImage;
	private readonly Entity[] mapControls=new Entity[6];
	private WorldMapView? atlasView,localMapView;
	private Vector2 mapPress,mapPrevious,mapLastCenter;
	private float mapLastZoom=-1;
	private bool mapPointerHeld,mapLastExpanded,minimapSuppressed;
	private string mapSelectionDescription="";
	// Ember forge ring (RsMinimap sockets): screen-pixel points and shown values for qualification routes
	public float MapNorthX,MapNorthY,MapAtlasStudX,MapAtlasStudY,MapTitleX,MapTitleY,MapDiscX,MapDiscY,MapDiscRadius,MapRingRadius,MapFacing,HealthGemFill,RunGemFill;
	public bool MapFacingVisible,MapObjectiveVisible;
	public string HealthGemText="",RunGemText="",RunGemCaption="";
	private static readonly Vector4 RingMid=new(49/255f,44/255f,42/255f,1),RingDark=new(22/255f,20/255f,19/255f,1),RingAsh=new(207/255f,194/255f,179/255f,1),RingIvory=new(231/255f,224/255f,217/255f,1);
	private static readonly (float X,float Y)[] RingLetterAt={(232,92),(144,180),(56,92)},RingRivetAt={(207.6f,28.4f),(80.4f,28.4f),(80.4f,155.6f)};
	private Entity mapRingOuter,mapRingBody,mapRingWell,mapDiscEdge,mapVignette,mapFacing,mapObjective,mapNorthButton,mapNorthStud,mapNorthText,mapAtlasButton,mapAtlasStud,mapAtlasIcon,mapPlate,mapPlateText;
	private readonly List<Entity> mapRingArt=new();
	private readonly List<(Entity Tick,int Degrees,bool Major)> mapTicks=new();
	private readonly Entity[] mapLetters=new Entity[3],mapRivets=new Entity[3];
	private sealed class MapGem
	{
		public Entity Body,Well,Track,Fill,Shine,Number,Icon,Caption;
		public float Shown=-1;
	}
	private readonly MapGem healthGem=new(),runGem=new();
	private Vector4 mapPlateRect;
	private Vector2 mapObjectivePoint;
	private Vector4 mapRingSize;
	private string mapPlateCopy="";
	private bool mapObjectiveKnown;
	private int mapRingState=-1;
	private sealed class MapFeature
	{
		public Entity Icon;
		public Vector2 Point,Extent;
		public Vector4 Rect;
		public bool Visible=true;
	}
	private sealed class MapLocation
	{
		public Entity Label;
		public Vector2 Position;
		public string Name="",Description="";
		public bool Region,Visible;
		public int Target;
		public Vector4 LabelRect,Bounds;
	}
	private readonly List<MapLocation> mapLocations=new();
	private readonly List<MapLocation> mapLabelOrder=new();
	private readonly List<Vector4> mapLabelRects=new();
	private readonly Dictionary<int,int> residentMapFeatures=new();
	private string RegionAt(Vector2 point)
	{
		foreach(MapLocation region in mapLocations)if(region.Region && Contains(region.Bounds,point))return region.Name;
		return "Willowmere";
	}
	private void BuildMinimap(JsonElement root)
	{
		minimapFeatures.Clear();mapLocations.Clear();residentMapFeatures.Clear();minimapLayoutWidth=minimapLayoutHeight=0;
		atlasView=new(minBounds,maxBounds);localMapView=new(minBounds,maxBounds);MapHasDestination=MapPanning=mapPointerHeld=false;mapLastZoom=-1;
		minimapPanel=FramedPanel(Vector2.Zero,0,0,148,166);minimapTitle=TextElement(Vector2.Zero,0,0,130,16,"MAP [M]",10,Gold);
		BuildMinimapRing();
		// One round mask for the disc and everything drawn on it; nothing inside may clip again (only the innermost radius applies).
		mapPathClip=hudWidgets.Own(Ui.CreateImage(canvas));Ui.SetImageColor(mapPathClip,Vector4.Zero);Ui.SetClip(mapPathClip,true);mapPathImage=default;
		Entity DiscChild(){Entity e=Panel(Vector2.Zero,0,0,1,1);e.SetParent(mapPathClip);return e;}
		void Feature(Vector2 point,Vector2 extent,Vector4 color){Entity icon=DiscChild();Ui.SetImageColor(icon,color);minimapFeatures.Add(new(){Icon=icon,Point=point,Extent=extent});}
		void Location(string name,Vector2 point,string description="",bool region=false,Vector4 bounds=default,int target=0)
		{
			mapLocations.Add(new(){Position=point,Name=name,Description=description,Region=region,Bounds=bounds,Target=target});
		}
		Feature((minBounds+maxBounds)/2,maxBounds-minBounds,new(.23f,.28f,.20f,1));
		if(root.TryGetProperty("regions",out JsonElement regions))foreach(JsonElement region in regions.EnumerateArray())
		{
			JsonElement b=region.GetProperty("bounds");Vector2 min=new(Number(b,"minX"),Number(b,"minZ")),max=new(Number(b,"maxX"),Number(b,"maxZ"));
			Location(Text(region,"name"),(min+max)/2,Text(region,"description"),true,new(min.X,min.Y,max.X-min.X,max.Y-min.Y));
		}
		foreach(string kind in new[]{"water","paths","buildings"})if(root.TryGetProperty(kind,out JsonElement values))foreach(JsonElement value in values.EnumerateArray())
		{
			if(kind=="paths")
			{
				if(!mapPathImage.IsValid)
				{
					mapPathImage=hudWidgets.Own(Ui.CreateImage(mapPathClip));mapPathImage.SetParent(mapPathClip);Ui.SetImageColor(mapPathImage,Vector4.One);Ui.SetImageTexture(mapPathImage,"project://assets/textures/world-paths.png");
				}
				continue;
			}
			Vector2 min=new(Number(value,"minX"),Number(value,"minZ")),max=new(Number(value,"maxX"),Number(value,"maxZ"));Feature((min+max)/2,max-min,kind=="water" ? new(.15f,.33f,.38f,1) : kind=="buildings" ? new(.62f,.47f,.28f,1) : new(.44f,.38f,.26f,1));
		}
		foreach(Resource resource in resources)Feature(new(resource.Position.X,resource.Position.Z),resource.Visual.Length>0 ? new(2,2) : Vector2.Zero,resource.Kind=="fish" ? new(.42f,.60f,.64f,1) : resource.Kind=="tree" ? resource.Visual.Length>0 ? new(.12f,.19f,.12f,1) : new(.34f,.56f,.30f,1) : new(.76f,.52f,.32f,1));
		if(root.TryGetProperty("dressing",out JsonElement dressing))foreach(JsonElement prop in dressing.EnumerateArray())
		{
			if(resourcesById.ContainsKey(Integer(prop,"id")))continue;
			Feature(new(Number(prop,"x"),Number(prop,"z")),new(2,2),Text(prop,"kind")=="tree" ? new(.12f,.19f,.12f,1) : new(.44f,.44f,.39f,1));
		}
		List<(string Name,Vector2 Point,MapLocation Location,int Feature)> pins=new();
		void Pin(string name,Vector3 point,string description="",int target=0)
		{
			Vector2 position=new(point.X,point.Z);
			foreach(var existing in pins)if(existing.Name==name && existing.Point==position && (existing.Location.Target==0 || target==0 || existing.Location.Target==target))
			{
				MapLocation location=existing.Location;
				if(location.Target==0)location.Target=target;
				if(description.Length>0)location.Description=description;
				if(residents.ContainsKey(location.Target))residentMapFeatures[location.Target]=existing.Feature;
				return;
			}
			int feature=minimapFeatures.Count;
			if(residents.ContainsKey(target))residentMapFeatures[target]=feature;
			Feature(position,Vector2.Zero,Gold);Location(name,position,description.Length>0 ? description : "A place to explore",target:target);
			pins.Add((name,position,mapLocations[^1],feature));
		}
		HashSet<int> authoredTargets=new();if(root.TryGetProperty("landmarks",out JsonElement authored))foreach(JsonElement place in authored.EnumerateArray())if(place.TryGetProperty("target",out JsonElement id))authoredTargets.Add(id.GetInt32());
		if(!authoredTargets.Contains(guideId))Pin("Elowen",guide.Target,"Guide and supplies / Willowmere",target:guideId);
		if(!authoredTargets.Contains(slimeId))Pin("Slime meadow",slime.Target,"Starter combat training",target:slimeId);
		foreach(Station station in stations)if(!authoredTargets.Contains(station.Id))Pin(station.Name,station.Position,station.Description,target:station.Id);
		if(warden!=null && !authoredTargets.Contains(wardenId))Pin("Mire Warden",warden.Target,"A dangerous foe / Bring a blade and food",target:wardenId);
		foreach(Resource resource in resources)if(resource.Kind=="fish" || resource.Yield is "iron_ore" or "coal")Pin(resource.Name,resource.Position,resource.Description,target:resource.Id);
		foreach(string kind in new[]{"rat","hound","ghoul","boar","wight"})
		{
			List<Foe> pack=foes.FindAll(foe=>foe.Kind==kind);if(pack.Count==0)continue;
			Vector3 middle=Vector3.Zero;foreach(Foe foe in pack)middle+=foe.Actor.Target/pack.Count;
			Pin(pack[0].Actor.Name+"s",middle,"Dangerous ground / Bring food",target:pack[0].Id);
		}
		if(root.TryGetProperty("landmarks",out JsonElement landmarks))foreach(JsonElement place in landmarks.EnumerateArray())Pin(Text(place,"name"),Position(place),place.TryGetProperty("description",out JsonElement d) ? d.GetString() ?? "" : "",place.TryGetProperty("target",out JsonElement target) ? target.GetInt32() : 0);
		foreach(MapLocation location in mapLocations){location.Label=TextElement(Vector2.Zero,0,0,1,1,location.Name,location.Region ? 12 : 10,location.Region ? Gold : Cream);Ui.SetTextWrap(location.Label,false);}
		mapVignette=DiscChild();Ui.SetImageShape(mapVignette,UiImageShape.Circle,Vector4.Zero);Ui.SetImageColor(mapVignette,Vector4.One);Ui.SetImageGradient(mapVignette,UiGradient.Radial,Vector4.Zero,Vector4.Zero,new(0,0,0,.6f),.7f);
		mapPlayerHalo=DiscChild();Ui.SetImageColor(mapPlayerHalo,Gold);Ui.SetImageCornerRadius(mapPlayerHalo,4);minimapPlayer=DiscChild();Ui.SetImageColor(minimapPlayer,Vector4.One);Ui.SetImageCornerRadius(minimapPlayer,2);
		mapDestination=DiscChild();Ui.SetImageColor(mapDestination,new(.90f,.66f,.29f,1));Ui.SetImageCornerRadius(mapDestination,4);
		mapObjective=DiscChild();Ui.SetImageShape(mapObjective,UiImageShape.Polygon,new(3,0,0,0));Ui.SetImageColor(mapObjective,HudTheme.Accent);Ui.SetImageStroke(mapObjective,1,HudTheme.Outer);
		mapFacing=DiscChild();Ui.SetImageShape(mapFacing,UiImageShape.Polygon,new(3,0,0,0));Ui.SetImageColor(mapFacing,Bright);Ui.SetImageStroke(mapFacing,1.2f,HudTheme.Outer);
		// A dark notch in the base turns the symmetric triangle into the mockup's chevron, so the heading reads one way.
		Entity notch=Panel(Vector2.Zero,0,0,1,1);notch.SetParent(mapFacing);Ui.SetImageShape(notch,UiImageShape.Polygon,new(3,0,0,0));Ui.SetImageColor(notch,HudTheme.Outer);
		Ui.SetAnchors(notch,new(.3f,.45f),new(.7f,.85f));Ui.SetOffsets(notch,Vector2.Zero,Vector2.Zero);
		BuildMinimapSockets();
		mapLegend=TextElement(Vector2.Zero,0,0,1,1,"",12,Cream);mapCloseButton=Button("Close",Vector2.Zero,0,0,54,24);
		string[] labels={"-","+","Fit world","Find me","Objective","Travel"};for(int i=0;i<labels.Length;i++)mapControls[i]=Button(labels[i],Vector2.Zero,0,0,1,1);UpdateMinimap();
	}
	private Entity RingCircle(Vector4 color)
	{
		Entity e=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageShape(e,UiImageShape.Circle,Vector4.Zero);Ui.SetImageColor(e,color);mapRingArt.Add(e);return e;
	}
	// Forged iron: a radial gradient from a lit centre to near-black, tinted by a white colour
	private static void StyleForged(Entity e,Vector4 light)
	{
		Ui.SetImageColor(e,Vector4.One);Ui.SetImageGradient(e,UiGradient.Radial,light,RingMid,RingDark,.55f);
	}
	// Drawn before the disc so the disc and its markers sit on the ring's dark well.
	private void BuildMinimapRing()
	{
		mapRingArt.Clear();mapTicks.Clear();mapRingState=-1;mapRingSize=default;mapPlateCopy="";
		mapRingOuter=RingCircle(HudTheme.Outer);mapRingBody=RingCircle(Vector4.One);StyleForged(mapRingBody,HudTheme.SlotEdge);mapRingWell=RingCircle(HudTheme.Outer);
		for(int degrees=0;degrees<360;degrees++)
		{
			if(!MinimapLayout.Tick(degrees,out bool major))continue;
			Entity tick=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(tick,major ? RingIvory : new(HudTheme.Muted.X,HudTheme.Muted.Y,HudTheme.Muted.Z,.8f));mapRingArt.Add(tick);mapTicks.Add((tick,degrees,major));
		}
		string[] letters={"E","S","W"};
		for(int i=0;i<3;i++){mapLetters[i]=ShellText(letters[i],8,RingAsh,HudTheme.HeadingFont);Ui.SetTextAlign(mapLetters[i],UiHAlign.Center,UiVAlign.Middle);mapRingArt.Add(mapLetters[i]);}
		for(int i=0;i<3;i++){mapRivets[i]=RingCircle(Faded);Ui.SetImageStroke(mapRivets[i],1,HudTheme.Outer);}
	}
	private void BuildGem(MapGem gem,string icon,Vector4 color,bool caption)
	{
		gem.Body=RingCircle(Vector4.One);StyleForged(gem.Body,HudTheme.SlotEdge);Ui.SetImageStroke(gem.Body,2,HudTheme.Outer);
		gem.Well=RingCircle(HudTheme.Outer);
		gem.Track=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(gem.Track,new(color.X,color.Y,color.Z,.22f));
		gem.Fill=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(gem.Fill,color);
		gem.Shine=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(gem.Shine,new(1,1,1,.3f));mapRingArt.Add(gem.Shine);
		gem.Number=ShellText("",12,Bright,HudTheme.BoldFont);Ui.SetTextAlign(gem.Number,UiHAlign.Center,UiVAlign.Middle);Ui.SetTextOutline(gem.Number,1.5f,HudTheme.Outer);
		// Icon and caption sit outside the ring over the world, so they carry the same outline as the numbers.
		gem.Icon=ShellText(icon,14,color,OathmereIcons.Family);Ui.SetTextAlign(gem.Icon,UiHAlign.Center,UiVAlign.Middle);Ui.SetTextOutline(gem.Icon,1.5f,HudTheme.Outer);
		if(caption){gem.Caption=ShellText("",9,color,HudTheme.BoldFont);Ui.SetTextAlign(gem.Caption,UiHAlign.Center,UiVAlign.Middle);Ui.SetTextOutline(gem.Caption,1.5f,HudTheme.Outer);}
		gem.Shown=-1;
	}
	// A round, chrome-less HUD button: its own round clip makes the engine's hits round too.
	private void RoundButton(Entity button)
	{
		StyleFlat(button);
		if(hudSkins.TryGetValue(button,out HudSkin? skin)){foreach(Entity layer in new[]{skin.Shadow,skin.Trim,skin.Body,skin.Highlight})Ui.SetImageCornerRadius(layer,100);Ui.SetText(skin.Label,"");}
		Ui.SetClipRadius(button,100);
	}
	private void BuildMinimapSockets()
	{
		mapDiscEdge=RingCircle(Vector4.Zero);Ui.SetImageStroke(mapDiscEdge,1,new(HudTheme.Accent.X,HudTheme.Accent.Y,HudTheme.Accent.Z,.35f));
		// The run toggle is the run gem: its button lies beneath the gem's art.
		RoundButton(runToggle);
		BuildGem(healthGem,OathmereIcons.HeartFilled,HudTheme.Error,false);BuildGem(runGem,OathmereIcons.Bolt,Faded,true);
		mapNorthButton=Button("",Vector2.Zero,0,0,1,1);RoundButton(mapNorthButton);mapAtlasButton=Button("",Vector2.Zero,0,0,1,1);RoundButton(mapAtlasButton);
		mapNorthStud=RingCircle(Vector4.One);Ui.SetImageGradient(mapNorthStud,UiGradient.Radial,HudTheme.Hover,RingDark);
		Ui.SetImageStroke(mapNorthStud,2,HudTheme.Accent);Ui.SetImageShadow(mapNorthStud,new(HudTheme.Accent.X,HudTheme.Accent.Y,HudTheme.Accent.Z,.5f),Vector2.Zero,8);
		mapNorthText=ShellText("N",12,Bright,HudTheme.HeadingFont);Ui.SetTextAlign(mapNorthText,UiHAlign.Center,UiVAlign.Middle);mapRingArt.Add(mapNorthText);
		mapAtlasStud=RingCircle(Vector4.One);Ui.SetImageGradient(mapAtlasStud,UiGradient.Radial,HudTheme.Hover,RingDark);
		Ui.SetImageStroke(mapAtlasStud,2,HudTheme.SlotEdge);Ui.SetImageShadow(mapAtlasStud,new(0,0,0,.6f),new(0,3),6);
		mapAtlasIcon=ShellText(OathmereIcons.Atlas,15,RingAsh,OathmereIcons.Family);Ui.SetTextAlign(mapAtlasIcon,UiHAlign.Center,UiVAlign.Middle);mapRingArt.Add(mapAtlasIcon);
		mapPlate=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(mapPlate,Vector4.One);Ui.SetImageGradient(mapPlate,UiGradient.Linear,HudTheme.Body,RingDark,180);
		Ui.SetImageStroke(mapPlate,1,HudTheme.Outer);Ui.SetImageShadow(mapPlate,new(1,1,1,.1f),new(0,1),0,0,true);mapRingArt.Add(mapPlate);
		mapPlateText=ShellText("",10,RingIvory,HudTheme.HeadingFont);Ui.SetTextAlign(mapPlateText,UiHAlign.Center,UiVAlign.Middle);mapRingArt.Add(mapPlateText);
	}
	private static Vector2 Middle(Vector4 r)=>new(r.X+r.Z/2,r.Y+r.W/2);
	// Turned about its centre, like the ribbon and tracker diamonds
	private static void PlaceTurned(Entity e,Vector2 center,float width,float height,float degrees)
	{
		Ui.SetAnchors(e,Vector2.Zero,Vector2.Zero);Ui.SetPivot(e,new(.5f,.5f));Ui.SetRect(e,center.X,center.Y,width,height);Ui.SetRotation(e,degrees);
	}
	private void LayoutMinimapRing(MinimapLayout ring)
	{
		float s=ring.Scale,g=ring.GemScale;Vector2 c=ring.Center;
		void Rect(Entity e,Vector4 r)=>Place(e,Vector2.Zero,r.X,r.Y,r.Z,r.W);
		void Circle(Entity e,Vector2 at,float radius)=>Place(e,Vector2.Zero,at.X-radius,at.Y-radius,radius*2,radius*2);
		Circle(mapRingOuter,c,ring.Ring);Circle(mapRingBody,c,90*s);Circle(mapRingWell,c,82*s);Rect(mapDiscEdge,ring.Viewport);
		foreach(var (tick,degrees,major) in mapTicks)
		{
			float angle=degrees*MathF.PI/180;Vector2 at=c+new Vector2(MathF.Cos(angle),MathF.Sin(angle))*87*s;
			PlaceTurned(tick,at,MathF.Max(1,(major ? 2.2f : 1.4f)*s),(major ? 6 : 4)*s,degrees+90);
		}
		for(int i=0;i<3;i++)
		{
			Vector2 at=ring.Point(RingLetterAt[i].X,RingLetterAt[i].Y);Place(mapLetters[i],Vector2.Zero,at.X-8*s,at.Y-7*s,16*s,14*s);Ui.SetFontSize(mapLetters[i],MathF.Max(6,8*s));
			Circle(mapRivets[i],ring.Point(RingRivetAt[i].X,RingRivetAt[i].Y),2.6f*s);
		}
		void Gem(MapGem gem,Vector4 r,Vector4 icon,Vector4 caption)
		{
			Rect(gem.Body,r);Rect(gem.Well,HudTheme.Shrink(r,5*g));Rect(gem.Track,HudTheme.Shrink(r,6*g));Rect(gem.Fill,HudTheme.Shrink(r,6*g));
			Ui.SetImageShape(gem.Track,UiImageShape.Ring,new(4*g,0,360,0));gem.Shown=-1;
			Vector2 m=Middle(r);Place(gem.Shine,Vector2.Zero,m.X-9.8f*g,m.Y-8.8f*g,10*g,6*g);Ui.SetImageCornerRadius(gem.Shine,3*g);
			Rect(gem.Number,r);Ui.SetFontSize(gem.Number,MathF.Max(8,12*g));
			Rect(gem.Icon,icon);Ui.SetFontSize(gem.Icon,14*s);
			if(gem.Caption.IsValid){Rect(gem.Caption,caption);Ui.SetFontSize(gem.Caption,MathF.Max(6,9*s));}
		}
		Gem(healthGem,ring.HealthGem,ring.HealthIcon,default);Gem(runGem,ring.RunGem,ring.RunIcon,ring.RunLabel);
		Rect(mapNorthButton,ring.NorthStud);Rect(mapNorthStud,ring.NorthStud);Rect(mapNorthText,ring.NorthStud);Ui.SetFontSize(mapNorthText,MathF.Max(8,12*s));
		Rect(mapAtlasButton,ring.AtlasStud);Rect(mapAtlasStud,ring.AtlasStud);Rect(mapAtlasIcon,ring.AtlasStud);Ui.SetFontSize(mapAtlasIcon,MathF.Max(9,15*s));
		Track(mapPlateText,MathF.Max(7,10*s),HudTheme.TownTracking);mapPlateCopy="";
		Vector2 Screen(Vector4 r)=>HudScreen(Middle(r));
		Vector2 p=Screen(ring.NorthStud);MapNorthX=p.X;MapNorthY=p.Y;p=Screen(ring.AtlasStud);MapAtlasStudX=p.X;MapAtlasStudY=p.Y;
		p=HudScreen(c);MapDiscX=p.X;MapDiscY=p.Y;MapDiscRadius=ring.Disc*HudScale;MapRingRadius=ring.Ring*HudScale;
	}
	private void ShowMinimapRing(bool show)
	{
		foreach(Entity e in mapRingArt)e.SetActive(show);
		SetHudActive(mapNorthButton,show);SetHudActive(mapAtlasButton,show);
		foreach(MapGem gem in new[]{healthGem,runGem}){gem.Track.SetActive(show);gem.Icon.SetActive(false);gem.Number.SetActive(false);gem.Fill.SetActive(false);if(gem.Caption.IsValid)gem.Caption.SetActive(false);gem.Shown=-1;}
		mapFacing.SetActive(false);mapObjective.SetActive(false);
		if(!show){MapFacingVisible=MapObjectiveVisible=false;HealthGemText=RunGemText=RunGemCaption="";}
	}
	// The gems show the game's own health and run energy; offline they are empty sockets, never sample numbers.
	private void UpdateMinimapGems(MinimapLayout ring)
	{
		var hp=LocalPresentedHealth();bool health=Connected && hp.MaxHp>0;
		HealthGemFill=health ? ActivityUiLogic.GemFill(hp.Hp,hp.MaxHp) : 0;RunGemFill=Connected ? ActivityUiLogic.GemFill(RunEnergy,100) : 0;
		HealthGemText=health ? hp.Hp.ToString(System.Globalization.CultureInfo.InvariantCulture) : "";
		RunGemText=Connected ? RunEnergy.ToString(System.Globalization.CultureInfo.InvariantCulture) : "";
		RunGemCaption=Connected ? ActivityUiLogic.RunGemLabel(RunEnabled,RunEnergy,Running) : "";
		Vector4 run=RunGemCaption=="LOW" ? HudTheme.Error : RunGemCaption=="RUN" ? HudTheme.Accent : Faded;
		void Fill(MapGem gem,float fill,string text,Vector4 color)
		{
			gem.Fill.SetActive(fill>0);gem.Number.SetActive(text.Length>0);gem.Icon.SetActive(ring.GemCaptions);
			if(gem.Shown!=fill && fill>0)Ui.SetImageShape(gem.Fill,UiImageShape.Ring,new(4*ring.GemScale,0,360*fill,0));
			gem.Shown=fill;Ui.SetText(gem.Number,text);Ui.SetImageColor(gem.Fill,color);Ui.SetImageColor(gem.Track,new(color.X,color.Y,color.Z,.22f));
		}
		Fill(healthGem,HealthGemFill,HealthGemText,HudTheme.Error);Fill(runGem,RunGemFill,RunGemText,run);
		Ui.SetText(runGem.Icon,RunGemCaption=="RUN" ? OathmereIcons.BoltFilled : OathmereIcons.Bolt);Ui.SetTextColor(runGem.Icon,run);
		runGem.Caption.SetActive(ring.GemCaptions && RunGemCaption.Length>0);Ui.SetText(runGem.Caption,RunGemCaption);Ui.SetTextColor(runGem.Caption,run);
		// Hover and keyboard focus light the studs and gem rims, as the mockup's brightness filter does.
		Ui.SetImageStroke(runGem.Body,2,Ui.IsFocused(runToggle) || Ui.IsHovered(runToggle) ? HudTheme.Accent : HudTheme.Outer);
		Ui.SetImageStroke(mapAtlasStud,2,Ui.IsFocused(mapAtlasButton) || Ui.IsHovered(mapAtlasButton) ? HudTheme.Accent : HudTheme.SlotEdge);
		Ui.SetTextColor(mapNorthText,Ui.IsFocused(mapNorthButton) || Ui.IsHovered(mapNorthButton) ? HudTheme.Accent : Bright);
		string copy=CurrentRegion.ToUpperInvariant();
		if(copy!=mapPlateCopy)
		{
			mapPlateCopy=copy;Ui.SetText(mapPlateText,copy);mapPlateRect=ring.Plate(Ui.MeasureTextWidth(mapPlateText,copy));
			Place(mapPlate,Vector2.Zero,mapPlateRect.X,mapPlateRect.Y,mapPlateRect.Z,mapPlateRect.W);Ui.SetImageCornerRadius(mapPlate,mapPlateRect.W/2);
			Place(mapPlateText,Vector2.Zero,mapPlateRect.X,mapPlateRect.Y,mapPlateRect.Z,mapPlateRect.W);
			Vector2 title=HudScreen(Middle(mapPlateRect));MapTitleX=title.X;MapTitleY=title.Y;
		}
	}
	private bool MinimapContainsPointer()=>minimapPanel.IsValid && !MapExpanded && !minimapSuppressed && MinimapLayout.For(HudLayout.Calculate(HudWidth,HudHeight)).Hit(HudPointer,mapPlateRect)!=MinimapHit.None;
	private Vector2 MapPlayer()=>actors.TryGetValue(PlayerId,out Actor? actor) ? new(actor.Entity.Position.X,actor.Entity.Position.Z) : (minBounds+maxBounds)/2;
	private void SetMapExpanded(bool expanded)
	{
		CancelInventoryGesture();CloseContext();if(expanded){SetSkillsOpen(false);BackpackOpen=false;ResetWardrobe();SelectedItem="";selectedItemSlot=-1;CameraDragging=false;}MapExpanded=expanded;MapPanning=mapPointerHeld=false;minimapLayoutWidth=0;UpdateMinimap();
	}
	private void SelectMapDestination(Vector2 world,MapLocation? location=null)
	{
		if(location?.Region==true)
		{
			if(location.Name=="Willowmere")world=new(.5f,-9.5f);
			else foreach(MapLocation waypoint in mapLocations)if(!waypoint.Region && waypoint.Name==location.Name+" trail"){world=waypoint.Position;break;}
		}
		MapHasDestination=true;MapDestinationX=world.X;MapDestinationZ=world.Y;MapSelectionName=location?.Name ?? RegionAt(world);MapInspection=MapSelectionName;
		mapSelectionDescription=location?.Description ?? "";
		minimapLayoutWidth=0;
	}
	private MapLocation? HoverMapLocation(Vector2 pixel)
	{
		for(int i=mapLocations.Count-1;i>=0;i--){MapLocation location=mapLocations[i];if(location.Visible && Contains(location.LabelRect,pixel))return location;}return null;
	}
	private bool HandleMapInput()
	{
		if(atlasView==null || localMapView==null)return false;
		if(!ContextOpen && !Ui.IsEditing(nameBox) && Input.IsKeyPressed(Key.M)){SetMapExpanded(!MapExpanded);return true;}if(MapExpanded && Input.IsKeyPressed(Key.Escape)){SetMapExpanded(false);return true;}if(ContextOpen)return false;
		if(!MapExpanded && CompactOverlay)return false;
		VillageMapLayout layout=VillageMapLayout.Calculate(HudWidth,HudHeight,MapExpanded);Vector4 viewport=layout.Viewport;WorldMapView view=MapExpanded ? atlasView : localMapView;MapLocation? hovered=HoverMapLocation(HudPointer);MapHoverName=hovered?.Name ?? "";
		if(MapExpanded)
		{
			if(Ui.WasActivated(mapCloseButton)){SetMapExpanded(false);return true;}Vector2 middle=new(viewport.X+viewport.Z/2,viewport.Y+viewport.W/2);
			if(Ui.WasActivated(mapControls[0]))view.ZoomAt(1/1.5f,middle,viewport);if(Ui.WasActivated(mapControls[1]))view.ZoomAt(1.5f,middle,viewport);
			if(Ui.WasActivated(mapControls[2]))view.Focus((minBounds+maxBounds)/2,viewport,1);if(Ui.WasActivated(mapControls[3]))view.Focus(MapPlayer(),viewport,MathF.Max(3,view.Zoom));
			if(Ui.WasActivated(mapControls[4]) && TryJourneyDestination(out Vector2 goal,out string title)){SelectMapDestination(goal);MapSelectionName=MapInspection=title;view.Focus(goal,viewport,3);}
			if(Ui.WasActivated(mapControls[5]))
			{
				if(Connected && MapHasDestination){Vector2 destination=new(MapDestinationX,MapDestinationZ);SendCommand("move",ground:destination);marker.Position=GroundMarker(destination);marker.SetActive(true);markerLife=1.8f;SetMapExpanded(false);}return true;
			}
			if(Contains(viewport,HudPointer) && Input.ScrollDelta.Y!=0)view.ZoomAt(MathF.Pow(1.2f,Input.ScrollDelta.Y),HudPointer,viewport);
			if(Input.IsMousePressed(MouseButton.Left) && Contains(viewport,HudPointer)){mapPointerHeld=true;MapPanning=false;mapPress=mapPrevious=HudPointer;}
			if(mapPointerHeld && Input.IsMouseDown(MouseButton.Left)){if(Vector2.DistanceSquared(mapPress,HudPointer)>36)MapPanning=true;if(MapPanning)view.Pan(HudPointer-mapPrevious,viewport);mapPrevious=HudPointer;}
			if(mapPointerHeld && Input.IsMouseReleased(MouseButton.Left)){if(!MapPanning && view.TryWorld(HudPointer,viewport,out Vector2 world))SelectMapDestination(hovered?.Position ?? world,hovered);mapPointerHeld=MapPanning=false;}
			if(Input.IsMousePressed(MouseButton.Right) && view.TryWorld(HudPointer,viewport,out Vector2 inspected)){SelectMapDestination(hovered?.Position ?? inspected,hovered);mapPointerHeld=MapPanning=false;}return true;
		}
		// The N stud only turns the client camera; the world map stud and the region plate (the map's title) open the Atlas.
		if(Ui.WasActivated(mapNorthButton)){targetYaw=PerspectiveCameraMath.NorthYaw;return true;}
		if(Ui.WasActivated(mapAtlasButton)){SetMapExpanded(true);return true;}
		MinimapHit hit=MinimapLayout.For(HudLayout.Calculate(HudWidth,HudHeight)).Hit(HudPointer,mapPlateRect);
		if(Input.IsMousePressed(MouseButton.Left))
		{
			// The run gem's own round button acts in HandleActivityInput.
			if(hit==MinimapHit.Run)return false;
			if(hit==MinimapHit.Title){SetMapExpanded(true);return true;}
			// Only the round disc walks; a click on the ring, gems or the box corners is swallowed without acting.
			if(hit==MinimapHit.Disc && Connected && view.TryWorld(HudPointer,viewport,out Vector2 world)){SendCommand("move",ground:world);marker.Position=GroundMarker(world);marker.SetActive(true);markerLife=1.8f;}
			return hit!=MinimapHit.None;
		}
		if(Input.IsMousePressed(MouseButton.Right) && hit==MinimapHit.Disc && view.TryWorld(HudPointer,viewport,out Vector2 preview)){SetMapExpanded(true);SelectMapDestination(preview);atlasView.Focus(preview,VillageMapLayout.Calculate(HudWidth,HudHeight,true).Viewport,3);return true;}
		return false;
	}
	private void SuppressMinimap()
	{
		if(minimapSuppressed)return;
		minimapSuppressed=true;SetHudActive(minimapPanel,false);minimapTitle.SetActive(false);
		foreach(Entity entity in new[]{minimapPlayer,mapPlayerHalo,mapDestination,mapPathClip,mapPathImage,mapLegend,mapCloseButton}){SetHudActive(entity,false);}
		foreach(Entity entity in mapControls)SetHudActive(entity,false);
		foreach(Entity entity in partyMapMarkers)SetHudActive(entity,false);
		ShowMinimapRing(false);mapRingState=-1;
		foreach(MapFeature feature in minimapFeatures){feature.Visible=false;feature.Icon.SetActive(false);}
		foreach(MapLocation location in mapLocations){location.Visible=false;location.Label.SetActive(false);}
	}
	private void UpdateMinimap()
	{
		if(!minimapPanel.IsValid || atlasView==null || localMapView==null)return;
		if(!MapExpanded && CompactOverlay){SuppressMinimap();return;}
		if(minimapSuppressed){minimapLayoutWidth=0;minimapSuppressed=false;mapRingState=-1;mapPathClip.SetActive(true);if(mapPathImage.IsValid)mapPathImage.SetActive(true);}
		// The Atlas keeps its framed rectangle; the collapsed map is the forged ring with a round disc.
		if(mapRingState!=(MapExpanded ? 0 : 1))
		{
			mapRingState=MapExpanded ? 0 : 1;minimapLayoutWidth=0;
			ShowMinimapRing(!MapExpanded);SetHudActive(minimapPanel,MapExpanded);minimapTitle.SetActive(MapExpanded);mapVignette.SetActive(!MapExpanded);
		}
		MinimapLayout ring=MinimapLayout.For(HudLayout.Calculate(HudWidth,HudHeight));
		// Screen size is in the key because the published QA points are in screen pixels.
		if(!MapExpanded && mapRingSize!=new Vector4(HudWidth,HudHeight,ScreenWidth,ScreenHeight)){mapRingSize=new(HudWidth,HudHeight,ScreenWidth,ScreenHeight);LayoutMinimapRing(ring);}
		VillageMapLayout layout=VillageMapLayout.Calculate(HudWidth,HudHeight,MapExpanded);Vector4 panel=layout.Panel,viewport=layout.Viewport;Vector2 player=MapPlayer();CurrentRegion=RegionAt(player);Ui.SetText(titleText,CurrentRegion.ToUpperInvariant());
		if(!MapExpanded)localMapView.Focus(player,viewport,MathF.Max(maxBounds.X-minBounds.X,maxBounds.Y-minBounds.Y)/80);WorldMapView view=MapExpanded ? atlasView : localMapView;MapZoom=atlasView.Zoom;MapCenterX=atlasView.Center.X;MapCenterZ=atlasView.Center.Y;
		bool changed=minimapLayoutWidth!=HudWidth || minimapLayoutHeight!=HudHeight || mapLastExpanded!=MapExpanded || mapLastCenter!=view.Center || mapLastZoom!=view.Zoom;
		if(changed)
		{
			minimapLayoutWidth=HudWidth;minimapLayoutHeight=HudHeight;mapLastExpanded=MapExpanded;mapLastCenter=view.Center;mapLastZoom=view.Zoom;Place(minimapPanel,Vector2.Zero,panel.X,panel.Y,panel.Z,panel.W);Place(minimapTitle,Vector2.Zero,panel.X+10,panel.Y+7,panel.Z-(MapExpanded ? 90 : 16),22);Ui.SetFontSize(minimapTitle,MapExpanded ? 16 : 12);
			Place(mapPathClip,Vector2.Zero,viewport.X,viewport.Y,viewport.Z,viewport.W);Ui.SetClipRadius(mapPathClip,MapExpanded ? 0 : viewport.Z/2);
			Place(mapVignette,Vector2.Zero,0,0,viewport.Z,viewport.W);
			Ui.SetFont(minimapTitle,MapExpanded ? HudTheme.HeadingFont : HudTheme.BodyFont);Ui.SetFontSize(minimapTitle,MapExpanded ? HudHeight<400 ? 16 : 20 : 12);
			Vector2 mapLeft=view.Pixel(new(minBounds.X,maxBounds.Y),viewport),mapRight=view.Pixel(new(maxBounds.X,minBounds.Y),viewport);
			if(mapPathImage.IsValid)Place(mapPathImage,Vector2.Zero,mapLeft.X-viewport.X,mapLeft.Y-viewport.Y,mapRight.X-mapLeft.X,mapRight.Y-mapLeft.Y);
			foreach(var feature in minimapFeatures)
			{
				bool visible=view.Feature(feature.Point,feature.Extent,viewport,MapExpanded ? 4 : 3,out Vector4 r);
				if(feature.Visible!=visible){feature.Icon.SetActive(visible);feature.Visible=visible;}
				// Disc children are placed in the disc's own coordinates.
				r=new(r.X-viewport.X,r.Y-viewport.Y,r.Z,r.W);
				if(visible && feature.Rect!=r){Place(feature.Icon,Vector2.Zero,r.X,r.Y,r.Z,r.W);feature.Rect=r;}
			}
			mapLegend.SetActive(MapExpanded);Vector4 info=layout.Information;Place(mapLegend,Vector2.Zero,info.X,info.Y,info.Z,info.W);Ui.SetFontSize(mapLegend,14);SetHudActive(mapCloseButton,MapExpanded);Place(mapCloseButton,Vector2.Zero,panel.X+panel.Z-76,panel.Y+8,64,28);MapCloseX=(panel.X+panel.Z-44)*HudScale;MapCloseY=(panel.Y+22)*HudScale;
			for(int i=0;i<6;i++){Vector4 r=layout.Control(i);SetHudActive(mapControls[i],MapExpanded);Place(mapControls[i],Vector2.Zero,r.X,r.Y,r.Z,r.W);}Vector2 Center(int i){Vector4 r=layout.Control(i);return HudScreen(new Vector2(r.X+r.Z/2,r.Y+r.W/2));}
			Vector2 c=Center(0);MapZoomOutX=c.X;MapZoomOutY=c.Y;c=Center(1);MapZoomInX=c.X;MapZoomInY=c.Y;c=Center(2);MapFitX=c.X;MapFitY=c.Y;c=Center(3);MapLocateX=c.X;MapLocateY=c.Y;c=Center(4);MapObjectiveX=c.X;MapObjectiveY=c.Y;c=Center(5);MapTravelX=c.X;MapTravelY=c.Y;
		}
		if(changed || MapExpanded)LayoutMapLabels(view,viewport,player);
		Ui.SetText(minimapTitle,MapExpanded ? "OATHMERE / WORLD ATLAS" : "MAP [M]");MapDestinationInfo=MapHasDestination ? MapSelectionName+"\n"+MathF.Round(Vector2.Distance(player,new(MapDestinationX,MapDestinationZ)))+" m away\n\nSelect Travel to walk here.\nYour route follows clear ground." : "EXPLORE OATHMERE\n\nSelect a place to learn more.\nTravel begins walking.\n\nDrag to pan\nWheel or +/- to zoom\n\nWhite  You\nGold  Destination\nBlue  Water\nGreen  Trees";Ui.SetText(mapLegend,MapDestinationInfo);
		if(MapHasDestination && mapSelectionDescription.Length>0){MapDestinationInfo=MapSelectionName+"\n"+MathF.Round(Vector2.Distance(player,new(MapDestinationX,MapDestinationZ)))+" m away\n\n"+mapSelectionDescription+"\n\nSelect Travel to walk here.";Ui.SetText(mapLegend,MapDestinationInfo);}
		StylePrimary(mapControls[5]);if(hudSkins.TryGetValue(mapControls[5],out HudSkin? travel))Ui.SetText(travel.Label,MapHasDestination ? "Travel" : "Select place");
		SetHudInteractable(mapControls[5],Connected && MapHasDestination);
		if(layout.CompactAtlas)Ui.SetText(mapLegend,MapHasDestination ? MapSelectionName+" / "+MathF.Round(Vector2.Distance(player,new(MapDestinationX,MapDestinationZ)))+" m / Travel to walk" : "Drag to pan / Wheel or +/- to zoom / Click to select");
		// Markers are disc children, in the disc's own coordinates; the Atlas keeps its white dot, the ring shows a facing arrow.
		Vector4 playerRect=default;bool present=Connected && view.Feature(player,Vector2.Zero,viewport,8,out playerRect);playerRect=new(playerRect.X-viewport.X,playerRect.Y-viewport.Y,playerRect.Z,playerRect.W);
		bool dot=present && MapExpanded;minimapPlayer.SetActive(dot);mapPlayerHalo.SetActive(dot);if(dot){Place(mapPlayerHalo,Vector2.Zero,playerRect.X,playerRect.Y,playerRect.Z,playerRect.W);Place(minimapPlayer,Vector2.Zero,playerRect.X+2,playerRect.Y+2,MathF.Max(1,playerRect.Z-4),MathF.Max(1,playerRect.W-4));}
		Vector4 destinationRect=default;bool destinationVisible=MapHasDestination && view.Feature(new(MapDestinationX,MapDestinationZ),Vector2.Zero,viewport,9,out destinationRect);mapDestination.SetActive(destinationVisible);if(destinationVisible)Place(mapDestination,Vector2.Zero,destinationRect.X-viewport.X,destinationRect.Y-viewport.Y,destinationRect.Z,destinationRect.W);
		UpdatePartyMapMarkers(view,viewport);
		if(MapExpanded)return;
		Vector2 origin=new(viewport.X,viewport.Y);
		Actor? local=Connected && actors.TryGetValue(PlayerId,out Actor? found) ? found : null;
		MapFacingVisible=local!=null && ring.InDisc(view.Pixel(player,viewport));mapFacing.SetActive(MapFacingVisible);
		if(MapFacingVisible){MapFacing=local!.Facing;float size=MathF.Max(9,14*ring.Scale);PlaceTurned(mapFacing,view.Pixel(player,viewport)-origin,size,size,MapFacing);}
		// The tracked story's place; refreshed a few times a second because the search walks every map location.
		if(Ticks%15==0 || !Connected)mapObjectiveKnown=Connected && TryJourneyDestination(out mapObjectivePoint,out _);
		Vector2 goal=view.Pixel(mapObjectivePoint,viewport);MapObjectiveVisible=mapObjectiveKnown && ring.InDisc(goal);mapObjective.SetActive(MapObjectiveVisible);
		if(MapObjectiveVisible){float size=MathF.Max(7,9*ring.Scale);Place(mapObjective,Vector2.Zero,goal.X-origin.X-size/2,goal.Y-origin.Y-size/2,size,size);}
		UpdateMinimapGems(ring);
	}
	private void LayoutMapLabels(WorldMapView view,Vector4 viewport,Vector2 player)
	{
		Span<Vector4> markers=stackalloc Vector4[6];int markerCount=0;
		if(Connected && view.Feature(player,Vector2.Zero,viewport,8,out Vector4 playerRect))markers[markerCount++]=playerRect;
		if(MapHasDestination && view.Feature(new(MapDestinationX,MapDestinationZ),Vector2.Zero,viewport,9,out Vector4 destination))markers[markerCount++]=destination;
		if(Connected)foreach(SocialMember member in social.Members)if(member.Online && member.Id!=(ulong)PlayerId && view.Feature(member.Position,Vector2.Zero,viewport,7,out Vector4 party))markers[markerCount++]=party;
		mapLabelRects.Clear();mapLabelOrder.Clear();mapLabelOrder.AddRange(mapLocations);
		if(MapExpanded)mapLabelOrder.Sort((a,b)=>Vector2.DistanceSquared(a.Position,view.Center).CompareTo(Vector2.DistanceSquared(b.Position,view.Center)));
		foreach(MapLocation location in mapLabelOrder)
		{
			location.Visible=false;
			if(MapExpanded && (location.Region ? view.Zoom<2 : view.Zoom>=2))
			{
				bool compactRegion=location.Region && HudHeight<400;float font=compactRegion ? 12 : location.Region ? 14 : 13,lineHeight=compactRegion ? 14 : 18;
				Ui.SetFontSize(location.Label,font);Ui.SetTextLineHeight(location.Label,lineHeight);
				if(Ui.MeasureTextWidth(location.Label,"")>=0)
				{
					string copy=compactRegion ? location.Name.Replace(" ","\n") : location.Name;
					var rows=ChatUiLogic.WrapMeasured(copy,MathF.Min(202,viewport.Z-8),text=>Ui.MeasureTextWidth(location.Label,text));
					float width=48;foreach(string row in rows)width=MathF.Max(width,Ui.MeasureTextWidth(location.Label,row)+8);
					location.Visible=view.TryLabel(location.Position,new(width,rows.Count*lineHeight+4),viewport,markers[..markerCount],out location.LabelRect);
					if(location.Visible)foreach(Vector4 used in mapLabelRects)if(location.LabelRect.X<used.X+used.Z+6 && location.LabelRect.X+location.LabelRect.Z+6>used.X && location.LabelRect.Y<used.Y+used.W+4 && location.LabelRect.Y+location.LabelRect.W+4>used.Y){location.Visible=false;break;}
					if(location.Visible)
					{
						mapLabelRects.Add(location.LabelRect);Vector4 r=location.LabelRect;Place(location.Label,Vector2.Zero,r.X,r.Y,r.Z,r.W);Ui.SetText(location.Label,string.Join("\n",rows));Ui.SetTextAlign(location.Label,UiHAlign.Center,UiVAlign.Middle);
					}
				}
			}
			location.Label.SetActive(location.Visible);
		}
	}
}
