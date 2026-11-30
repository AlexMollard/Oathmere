using System;
using System.Numerics;
public static class WardrobeChecks
{
	public static void Run()
	{
		foreach(Vector2 size in new[]{new Vector2(574,323),new Vector2(640,360),new Vector2(1136,639),new Vector2(1920,1080)})
		{
			var layout=WardrobeUiLogic.Layout(size.X,size.Y);
			foreach(Vector4 r in new[]{layout.Panel,layout.GearButton,layout.Close,layout.Appearance,layout.Supplies,layout.Apply,layout.Cancel})
				if(r.X<0 || r.Y<0 || r.X+r.Z>size.X || r.Y+r.W>size.Y)throw new Exception("Wardrobe bounds "+size);
			for(int i=0;i<5;i++)if(layout.Slot(i).Y+layout.Slot(i).W>layout.Appearance.Y)throw new Exception("Gear actions overlap rows");
			if(layout.Panel.X+layout.Panel.Z>=HudLayout.Calculate(size.X,size.Y).Sidebar.X)throw new Exception("Gear covers bag");
			if(size.X>=900 && HudLayout.Calculate(size.X,size.Y).Sidebar.X-layout.Panel.X-layout.Panel.Z>12)throw new Exception("Gear must sit beside the backpack, leaving map and objective visible");
		}
		if(!InventoryUiLogic.IsEquipment("ranger_hood") || InventoryUiLogic.IsWeapon("ranger_hood"))throw new Exception("Armor classification");
		foreach(Vector2 viewport in new[]{new Vector2(574,323),new Vector2(640,360),new Vector2(1017,572),new Vector2(1280,720)})
		{
			WardrobeLayout layout=WardrobeUiLogic.Layout(viewport.X,viewport.Y);Vector2 center=WardrobeUiLogic.PreviewCenter(layout,viewport);
			if(center.X<=0 || center.X>=viewport.X || center.X>=layout.Panel.X && center.X<=layout.Panel.X+layout.Panel.Z)throw new Exception("Portrait target must be in visible free space, never behind appearance controls");
			foreach(float yaw in new[]{0f,90f,180f,270f})foreach(Vector3 actor in new[]{Vector3.Zero,new Vector3(13,.12f,-4.5f),new Vector3(100,12.5f,100)})
			{
				float distance=Math.Clamp(viewport.Y*.0064f,3.6f,4.8f),angle=yaw*MathF.PI/180;Vector3 right=new(MathF.Cos(angle),0,-MathF.Sin(angle));
				float offset=(2*center.X/viewport.X-1)*viewport.X/viewport.Y*MathF.Tan(45*MathF.PI/360)*distance;
				Vector3 camera=PerspectiveCameraMath.Position(actor+Vector3.UnitY*.95f-right*offset,yaw,24,distance);
				foreach(Vector3 point in new[]{actor,actor+Vector3.UnitY*1.8f,actor+Vector3.UnitY*.95f-right*.35f,actor+Vector3.UnitY*.95f+right*.35f})
				{
					if(!PerspectiveCameraMath.TryProject(point,viewport,camera,yaw,24,45,out Vector2 pixel) || pixel.X<4 || pixel.Y<4 || pixel.X>viewport.X-4 || pixel.Y>viewport.Y-4)throw new Exception("Whole portrait must remain visible at workshop/hill positions and all headings");
					if(pixel.X>layout.Panel.X && pixel.X<layout.Panel.X+layout.Panel.Z && pixel.Y>layout.Panel.Y && pixel.Y<layout.Panel.Y+layout.Panel.W)throw new Exception("Appearance panel cannot occlude the framed avatar");
				}
			}
		}
		if(WardrobeUiLogic.CanEquip("ranger_hood","body") || !WardrobeUiLogic.CanEquip("ranger_hood","head"))throw new Exception("Armor target validation");
		foreach(Vector2 size in new[]{new Vector2(640,360),new Vector2(1280,720)})
		{
			WardrobeLayout layout=WardrobeUiLogic.Layout(size.X,size.Y);
			for(int i=0;i<6;i++)if(layout.Choice(i).Y+layout.Choice(i).W>layout.PreviewHint.Y)throw new Exception("Appearance choices overlap preview guidance");
			if(layout.PreviewHint.Y+layout.PreviewHint.W>layout.Apply.Y)throw new Exception("Appearance guidance overlaps save actions");
		}
		Console.WriteLine("Wardrobe responsive geometry and equipment checks passed.");
	}
}
