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
		void Feature(Vector2 point,Vector2 extent,Vector4 color){Entity icon=Panel(Vector2.Zero,0,0,1,1);Ui.SetImageColor(icon,color);minimapFeatures.Add(new(){Icon=icon,Point=point,Extent=extent});}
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
				if(!mapPathClip.IsValid)
				{
					mapPathClip=hudWidgets.Own(Ui.CreateImage(canvas));Ui.SetImageColor(mapPathClip,Vector4.Zero);Ui.SetClip(mapPathClip,true);
				mapPathImage=hudWidgets.Own(Ui.CreateImage(mapPathClip));mapPathImage.SetParent(mapPathClip);Ui.SetImageColor(mapPathImage,Vector4.One);Ui.SetImageTexture(mapPathImage,"project://assets/textures/world-paths.png");
				}
				continue;
			}
			Vector2 min=new(Number(value,"minX"),Number(value,"minZ")),max=new(Number(value,"maxX"),Number(value,"maxZ"));Feature((min+max)/2,max-min,kind=="water" ? new(.15f,.33f,.38f,1) : kind=="buildings" ? new(.62f,.47f,.28f,1) : new(.44f,.38f,.26f,1));
		}
		foreach(Resource resource in resources)Feature(new(resource.Position.X,resource.Position.Z),resource.Visual.Length>0 ? new(2,2) : Vector2.Zero,resource.Kind=="tree" ? resource.Visual.Length>0 ? new(.12f,.19f,.12f,1) : new(.34f,.56f,.30f,1) : new(.76f,.52f,.32f,1));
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
		if(root.TryGetProperty("landmarks",out JsonElement landmarks))foreach(JsonElement place in landmarks.EnumerateArray())Pin(Text(place,"name"),Position(place),place.TryGetProperty("description",out JsonElement d) ? d.GetString() ?? "" : "",place.TryGetProperty("target",out JsonElement target) ? target.GetInt32() : 0);
		foreach(MapLocation location in mapLocations){location.Label=TextElement(Vector2.Zero,0,0,1,1,location.Name,location.Region ? 12 : 10,location.Region ? Gold : Cream);Ui.SetTextWrap(location.Label,false);}
		mapPlayerHalo=Panel(Vector2.Zero,0,0,8,8);Ui.SetImageColor(mapPlayerHalo,Gold);Ui.SetImageCornerRadius(mapPlayerHalo,4);minimapPlayer=Panel(Vector2.Zero,0,0,4,4);Ui.SetImageColor(minimapPlayer,Vector4.One);Ui.SetImageCornerRadius(minimapPlayer,2);
		mapDestination=Panel(Vector2.Zero,0,0,9,9);Ui.SetImageColor(mapDestination,new(.90f,.66f,.29f,1));Ui.SetImageCornerRadius(mapDestination,4);
		mapLegend=TextElement(Vector2.Zero,0,0,1,1,"",12,Cream);mapCloseButton=Button("Close",Vector2.Zero,0,0,54,24);
		string[] labels={"-","+","Fit world","Find me","Objective","Travel"};for(int i=0;i<labels.Length;i++)mapControls[i]=Button(labels[i],Vector2.Zero,0,0,1,1);UpdateMinimap();
	}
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
		if(Input.IsMousePressed(MouseButton.Left) && Contains(layout.Panel,HudPointer))
		{
			if(HudPointer.Y<viewport.Y){SetMapExpanded(true);return true;}if(Connected && view.TryWorld(HudPointer,viewport,out Vector2 world)){SendCommand("move",ground:world);marker.Position=GroundMarker(world);marker.SetActive(true);markerLife=1.8f;}return true;
		}
		if(Input.IsMousePressed(MouseButton.Right) && Contains(viewport,HudPointer) && view.TryWorld(HudPointer,viewport,out Vector2 preview)){SetMapExpanded(true);SelectMapDestination(preview);atlasView.Focus(preview,VillageMapLayout.Calculate(HudWidth,HudHeight,true).Viewport,3);return true;}
		return false;
	}
	private void SuppressMinimap()
	{
		if(minimapSuppressed)return;
		minimapSuppressed=true;SetHudActive(minimapPanel,false);minimapTitle.SetActive(false);
		foreach(Entity entity in new[]{minimapPlayer,mapPlayerHalo,mapDestination,mapPathClip,mapPathImage,mapLegend,mapCloseButton}){SetHudActive(entity,false);}
		foreach(Entity entity in mapControls)SetHudActive(entity,false);
		foreach(Entity entity in partyMapMarkers)SetHudActive(entity,false);
		foreach(MapFeature feature in minimapFeatures){feature.Visible=false;feature.Icon.SetActive(false);}
		foreach(MapLocation location in mapLocations){location.Visible=false;location.Label.SetActive(false);}
	}
	private void UpdateMinimap()
	{
		if(!minimapPanel.IsValid || atlasView==null || localMapView==null)return;
		if(!MapExpanded && CompactOverlay){SuppressMinimap();return;}
		if(minimapSuppressed){minimapLayoutWidth=0;minimapSuppressed=false;SetHudActive(minimapPanel,true);minimapTitle.SetActive(true);mapPathClip.SetActive(true);mapPathImage.SetActive(true);}
		VillageMapLayout layout=VillageMapLayout.Calculate(HudWidth,HudHeight,MapExpanded);Vector4 panel=layout.Panel,viewport=layout.Viewport;Vector2 player=MapPlayer();CurrentRegion=RegionAt(player);Ui.SetText(titleText,CurrentRegion.ToUpperInvariant());
		if(!MapExpanded)localMapView.Focus(player,viewport,MathF.Max(maxBounds.X-minBounds.X,maxBounds.Y-minBounds.Y)/80);WorldMapView view=MapExpanded ? atlasView : localMapView;MapZoom=atlasView.Zoom;MapCenterX=atlasView.Center.X;MapCenterZ=atlasView.Center.Y;
		bool changed=minimapLayoutWidth!=HudWidth || minimapLayoutHeight!=HudHeight || mapLastExpanded!=MapExpanded || mapLastCenter!=view.Center || mapLastZoom!=view.Zoom;
		if(changed)
		{
			minimapLayoutWidth=HudWidth;minimapLayoutHeight=HudHeight;mapLastExpanded=MapExpanded;mapLastCenter=view.Center;mapLastZoom=view.Zoom;Place(minimapPanel,Vector2.Zero,panel.X,panel.Y,panel.Z,panel.W);Place(minimapTitle,Vector2.Zero,panel.X+10,panel.Y+7,panel.Z-(MapExpanded ? 90 : 16),22);Ui.SetFontSize(minimapTitle,MapExpanded ? 16 : 12);
			Place(mapPathClip,Vector2.Zero,viewport.X,viewport.Y,viewport.Z,viewport.W);
			Ui.SetFont(minimapTitle,MapExpanded ? HudTheme.HeadingFont : "Roboto");Ui.SetFontSize(minimapTitle,MapExpanded ? HudHeight<400 ? 16 : 20 : 12);
			Vector2 mapLeft=view.Pixel(new(minBounds.X,maxBounds.Y),viewport),mapRight=view.Pixel(new(maxBounds.X,minBounds.Y),viewport);
			Place(mapPathImage,Vector2.Zero,mapLeft.X-viewport.X,mapLeft.Y-viewport.Y,mapRight.X-mapLeft.X,mapRight.Y-mapLeft.Y);
			foreach(var feature in minimapFeatures)
			{
				bool visible=view.Feature(feature.Point,feature.Extent,viewport,MapExpanded ? 4 : 3,out Vector4 r);
				if(feature.Visible!=visible){feature.Icon.SetActive(visible);feature.Visible=visible;}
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
		Vector4 playerRect=default;bool present=Connected && view.Feature(player,Vector2.Zero,viewport,8,out playerRect);minimapPlayer.SetActive(present);mapPlayerHalo.SetActive(present);if(present){Place(mapPlayerHalo,Vector2.Zero,playerRect.X,playerRect.Y,playerRect.Z,playerRect.W);Place(minimapPlayer,Vector2.Zero,playerRect.X+2,playerRect.Y+2,MathF.Max(1,playerRect.Z-4),MathF.Max(1,playerRect.W-4));}
		Vector4 destinationRect=default;bool destinationVisible=MapHasDestination && view.Feature(new(MapDestinationX,MapDestinationZ),Vector2.Zero,viewport,9,out destinationRect);mapDestination.SetActive(destinationVisible);if(destinationVisible)Place(mapDestination,Vector2.Zero,destinationRect.X,destinationRect.Y,destinationRect.Z,destinationRect.W);
		UpdatePartyMapMarkers(view,viewport);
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
