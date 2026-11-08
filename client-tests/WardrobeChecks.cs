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
		}
		if(!InventoryUiLogic.IsEquipment("ranger_hood") || InventoryUiLogic.IsWeapon("ranger_hood"))throw new Exception("Armor classification");
		if(WardrobeUiLogic.CanEquip("ranger_hood","body") || !WardrobeUiLogic.CanEquip("ranger_hood","head"))throw new Exception("Armor target validation");
		Console.WriteLine("Wardrobe responsive geometry and equipment checks passed.");
	}
}
