using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;
using AetherCore;

public sealed partial class OathmereClient
{
	public bool MapExpanded;
	public float MapCloseX,MapCloseY;
	private Entity mapCloseButton,mapLegend,mapPlayerHalo;
	private string mapLandmarks="LANDMARKS";
	private readonly List<(Entity Text,Vector2 Point)> mapLabels=new();
	private void BuildMinimap(JsonElement root)
	{
		minimapFeatures.Clear();mapLabels.Clear();mapLandmarks="LANDMARKS";minimapLayoutWidth=minimapLayoutHeight=0;
		minimapPanel=FramedPanel(Vector2.Zero,0,0,148,166);
		minimapTitle=TextElement(Vector2.Zero,0,0,130,16,"MAP [M]   N",9,Gold);
		void Feature(Vector2 point,Vector2 extent,Vector4 color)
		{
			Entity icon=hudWidgets.Own(Ui.CreateImage(canvas));Ui.SetImageColor(icon,color);Ui.SetImageCornerRadius(icon,0);
			minimapFeatures.Add((icon,point,extent));
		}
		void LabelAt(string text,Vector3 point)
		{
			int number=mapLabels.Count+1;mapLandmarks+="\n\n"+number+"  "+text.Replace("Willowmere ","",StringComparison.OrdinalIgnoreCase);
			Entity label=TextElement(Vector2.Zero,0,0,16,16,number.ToString(),11,Cream);label.SetActive(false);mapLabels.Add((label,new(point.X,point.Z)));
		}
		foreach(string kind in new[]{"water","paths","buildings"})
		{
			if(!root.TryGetProperty(kind,out JsonElement values)) continue;
			foreach(JsonElement value in values.EnumerateArray())
			{
				Vector2 min=new(Number(value,"minX"),Number(value,"minZ")),max=new(Number(value,"maxX"),Number(value,"maxZ"));
				Feature((min+max)/2,max-min,kind=="water" ? new(.14f,.30f,.34f,1) : kind=="buildings" ? new(.53f,.40f,.24f,1) : new(.38f,.33f,.21f,1));
			}
		}
		foreach(Resource resource in resources) Feature(new(resource.Position.X,resource.Position.Z),Vector2.Zero,resource.Kind=="tree" ? new(.25f,.49f,.28f,1) : new(.69f,.49f,.32f,1));
		Feature(new(guide.Target.X,guide.Target.Z),Vector2.Zero,Gold);LabelAt("Elowen",guide.Target);
		Feature(new(slime.Target.X,slime.Target.Z),Vector2.Zero,HudTheme.Error);LabelAt("Meadow",slime.Target);
		foreach(Station station in stations) {Feature(new(station.Position.X,station.Position.Z),Vector2.Zero,Gold);LabelAt(station.Name,station.Position);}
		if(warden!=null) {Feature(new(warden.Target.X,warden.Target.Z),Vector2.Zero,new(.65f,.15f,.24f,1));LabelAt("Mire Warden",warden.Target);}
		mapPlayerHalo=Panel(Vector2.Zero,0,0,8,8);Ui.SetImageColor(mapPlayerHalo,HudTheme.Accent);Ui.SetImageCornerRadius(mapPlayerHalo,4);
		minimapPlayer=Panel(Vector2.Zero,0,0,4,4);Ui.SetImageColor(minimapPlayer,Vector4.One);Ui.SetImageCornerRadius(minimapPlayer,2);
		mapLegend=TextElement(Vector2.Zero,0,0,1,1,mapLandmarks+"\n\nWhite: you\nGreen: willows\nCopper: ore\n\nClick map to travel\nM: close",11,Cream);
		mapCloseButton=Button("Close",Vector2.Zero,0,0,54,22);UpdateMinimap();
	}
	private void SetMapExpanded(bool expanded)
	{
		CancelInventoryGesture();CloseContext();MapExpanded=expanded;minimapLayoutWidth=0;UpdateMinimap();
	}
	private bool HandleMapInput()
	{
		if(!ContextOpen && !Ui.IsEditing(nameBox) && Input.IsKeyPressed(Key.M)) {SetMapExpanded(!MapExpanded);return true;}
		if(MapExpanded && Input.IsKeyPressed(Key.Escape)) {SetMapExpanded(false);return true;}
		VillageMapLayout layout=VillageMapLayout.Calculate(HudWidth,HudHeight,MapExpanded);Vector4 p=layout.Panel;
		if(Input.IsMousePressed(MouseButton.Left) && !ContextOpen && Contains(p,Input.MousePosition))
		{
			if(Input.MousePosition.Y<p.Y+20 || MapExpanded && Ui.WasActivated(mapCloseButton)) {SetMapExpanded(!MapExpanded);return true;}
			if(Connected && layout.TryWorldPoint(Input.MousePosition,minBounds,maxBounds,out Vector2 ground))
			{
				SendCommand("move",0,ground);marker.Position=new(ground.X,.08f,ground.Y);marker.SetActive(true);markerLife=1.8f;
			}
			return true;
		}
		if(MapExpanded && Ui.WasActivated(mapCloseButton)) {SetMapExpanded(false);return true;}
		return MapExpanded;
	}
	private void UpdateMinimap()
	{
		if(!minimapPanel.IsValid) return;
		VillageMapLayout layout=VillageMapLayout.Calculate(HudWidth,HudHeight,MapExpanded);Vector4 rect=layout.Panel,drawing=layout.Drawing;
		if(minimapLayoutWidth!=HudWidth || minimapLayoutHeight!=HudHeight)
		{
			minimapLayoutWidth=HudWidth;minimapLayoutHeight=HudHeight;
			Place(minimapPanel,Vector2.Zero,rect.X,rect.Y,rect.Z,rect.W);
			Place(minimapTitle,Vector2.Zero,rect.X+8,rect.Y+3,rect.Z-(MapExpanded ? 76 : 16),14);Ui.SetText(minimapTitle,MapExpanded ? "WILLOWMERE / NORTH UP" : "MAP [M]  N");
			foreach(var feature in minimapFeatures)
			{
				Vector2 point=VillagePresentation.MapPoint(feature.Point,minBounds,maxBounds,drawing);
				float w=feature.Extent.X>0 ? MathF.Max(1,feature.Extent.X/(maxBounds.X-minBounds.X)*(drawing.Z-16)) : MapExpanded ? 5 : 3;
				float h=feature.Extent.Y>0 ? MathF.Max(1,feature.Extent.Y/(maxBounds.Y-minBounds.Y)*(drawing.W-28)) : MapExpanded ? 5 : 3;
				Place(feature.Icon,Vector2.Zero,point.X-w/2,point.Y-h/2,w,h);
			}
			foreach(var label in mapLabels)
			{
				label.Text.SetActive(MapExpanded);Vector2 at=VillagePresentation.MapPoint(label.Point,minBounds,maxBounds,drawing);
				Vector4 textRect=layout.Label(at);Place(label.Text,Vector2.Zero,textRect.X,textRect.Y,textRect.Z,textRect.W);Ui.SetFontSize(label.Text,layout.Panel.W<350 ? 10 : 11);
			}
			mapLegend.SetActive(MapExpanded);Place(mapLegend,Vector2.Zero,drawing.X+drawing.Z+8,rect.Y+30,rect.Z-drawing.Z-16,rect.W-40);Ui.SetFontSize(mapLegend,rect.W<350 ? 9 : 11);
			string key=mapLandmarks+"\n\nWhite: you\nGreen: willows\nCopper: ore\n\nClick map to travel\nM: close";Ui.SetText(mapLegend,rect.W<350 ? key.Replace("\n\n","\n") : key);
			SetHudActive(mapCloseButton,MapExpanded);Place(mapCloseButton,Vector2.Zero,rect.X+rect.Z-64,rect.Y+4,54,22);MapCloseX=rect.X+rect.Z-37;MapCloseY=rect.Y+15;
		}
		bool present=Connected && actors.TryGetValue(PlayerId,out _);minimapPlayer.SetActive(present);mapPlayerHalo.SetActive(present);
		if(present)
		{
			Vector3 at=actors[PlayerId].Entity.Position;Vector2 point=VillagePresentation.MapPoint(new(at.X,at.Z),minBounds,maxBounds,drawing);
			Place(mapPlayerHalo,Vector2.Zero,point.X-4,point.Y-4,8,8);Place(minimapPlayer,Vector2.Zero,point.X-2,point.Y-2,4,4);
		}
	}
}
