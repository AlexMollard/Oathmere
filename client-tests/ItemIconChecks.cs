static class ItemIconChecks
{
	public static void Run()
	{
		static void Check(bool ok,string why) {if(!ok) throw new Exception(why);}
		Dictionary<string,string> names=new(){{"log","Logs"},{"ore","Copper ore"},{"coin","Coins"},{"bronze_axe","Bronze axe"},{"bronze_pickaxe","Bronze pickaxe"},{"copper_bar","Copper bar"},{"copper_sword","Copper sword"},{"bread","Fresh bread"}};
		string T(string item)=>ItemIconText.Token(item);
		Check(InventoryUiLogic.ItemOrder.Length<=ItemIconText.Last-ItemIconText.First+1,"every item owns a codepoint inside the reserved block");
		Check(InventoryUiLogic.ItemOrder.All(item=>T(item).Length==1 && ItemIconText.Item(T(item)[0])==item),"each item token round-trips to its item");
		Check(OathmereIcons.All.All(icon=>!ItemIconText.IsReserved(icon[0])),"item tokens never collide with the icon font");
		Check(T("unknown")=="" && ItemIconText.Item(0)=="" && ItemIconText.Item(ItemIconText.Last)=="","unknown items and unused codepoints have no token");
		Check(ItemIconText.Strip("a"+T("log")+"bc")=="abc" && ItemIconText.Strip("plain")=="plain","wire text loses every reserved codepoint");
		Check(ItemIconText.Iconize("Smelt a Copper bar from copper ore.",names)==$"Smelt a {T("copper_bar")} from {T("ore")}.","whole names match case-insensitively");
		Check(ItemIconText.Iconize("Two Copper bars and Copper swords",names)==$"Two {T("copper_bar")} and {T("copper_sword")}","+s plurals match");
		Check(ItemIconText.Iconize("Fresh breades",names)==T("bread"),"+es plurals match");
		Check(ItemIconText.Iconize("A Bronze pickaxe, not a Bronze axe.",names)==$"A {T("bronze_pickaxe")}, not a {T("bronze_axe")}.","longest name wins and neighbours stay whole");
		Check(ItemIconText.Iconize("Coppery bar, copper barn, Bronze axes",names)==$"Coppery bar, copper barn, {T("bronze_axe")}","fragments never match; plural forms do");
		Check(ItemIconText.Iconize("Bring five logs. Logs burn.",names)=="Bring five logs. Logs burn.","logs alone are never an icon in free text");
		Check(ItemIconText.Iconize("Coins: 5",names)==T("coin")+": 5","the coin name is whole and matches");
		Check(ItemIconText.Iconize("Use "+T("bronze_axe")+" on the Copper ore",names)=="Use "+T("bronze_axe")+" on the "+T("ore"),"client tokens survive iconizing");
		Check(ItemIconText.Matches("Copper bar_x copper bar",names).Count==1,"an underscore joins a word");
		Check(ItemIconText.Iconize("Received copper_bar.",names)=="Received "+T("copper_bar")+"." && ItemIconText.Iconize("Received log.",names)=="Received "+T("log")+".","the server receipt names its item id by icon, logs included");
		Check(ItemIconText.Names("Forge "+T("copper_sword")+" / 2 "+T("coin"),id=>names[id])=="Forge Copper sword / 2 Coins" && ItemIconText.Names("Talk",id=>"x")=="Talk","world labels read tokens back as names");
		Check(ItemIconText.Iconize("Received a_stone.",names)=="Received a_stone." && ItemIconText.Iconize("Received copper_bar today.",names)=="Received copper_bar today.","only a whole receipt of a known item id converts");
		using System.Text.Json.JsonDocument world=System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../game/assets/world/world.json"))));
		var items=world.RootElement.GetProperty("items").EnumerateArray().ToList();
		Check(items.Count==InventoryUiLogic.ItemOrder.Length && InventoryUiLogic.ItemOrder.Distinct().Count()==items.Count,"the client knows exactly the world's items");
		foreach(var item in items)
		{
			string id=item.GetProperty("id").GetString()!;
			Check(InventoryUiLogic.Stacks(id)==item.GetProperty("stackable").GetBoolean(),"stacking matches the world: "+id);
			Check(InventoryUiLogic.IsKnown(id) && InventoryUiLogic.EquipmentSlot(id)==(item.GetProperty("equipmentSlot").GetString() ?? "") && InventoryUiLogic.IsFood(id)==(item.TryGetProperty("heal",out var heal) && heal.GetInt32()>0),"slot and food rules match the world for "+id);
		}
	}
}
