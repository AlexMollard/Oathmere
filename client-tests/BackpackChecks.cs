using System.Numerics;
using System.Text.Json;

static class BackpackChecks
{
	public static void Run()
	{
		static void Check(bool ok,string why) {if(!ok) throw new Exception(why);}
		foreach(var size in new[]{new Vector2(1136,639),new Vector2(834,469),new Vector2(574,323)})
		{
			BackpackLayout layout=InventoryUiLogic.Layout(size.X,size.Y);Vector4 icon=layout.Icon(0);
			Check(icon.Z==icon.W && icon.Z>=20,"Ember wells keep square, readable icons at "+size);
			Check(layout.Panel.Y+layout.Panel.W<=size.Y-8,"redesigned sidebar fits canvas "+size);
		}
		static bool Inside(Vector4 inner,Vector4 outer)=>inner.X>=outer.X-.001f && inner.Y>=outer.Y-.001f && inner.X+inner.Z<=outer.X+outer.Z+.001f && inner.Y+inner.W<=outer.Y+outer.W+.001f;
		static bool Overlap(Vector4 a,Vector4 b)=>a.Z>0 && a.W>0 && b.Z>0 && b.W>0 && a.X<b.X+b.Z && b.X<a.X+a.Z && a.Y<b.Y+b.W && b.Y<a.Y+a.W;
		// Normal 1920x1080 and compact 1280x720 reach the HUD as 1280x720 and 1024x576; then small, tiny and 1440p at 125%.
		foreach(var size in new[]{new Vector2(1280,720),new Vector2(1024,576),new Vector2(1280,660),new Vector2(1136,639),new Vector2(640,360),new Vector2(574,323),new Vector2(480,270),new Vector2(2048,1152)})
		{
			BackpackLayout bag=InventoryUiLogic.Layout(size.X,size.Y);HudLayout hud=bag.Hud;Vector4 panel=bag.Panel;
			for(int i=0;i<28;i++)
			{
				Vector4 well=bag.Slot(i);
				Check(Inside(well,panel) && well.W==hud.SlotSize && well.Z>=well.W && well.Z<=MathF.Round(well.W*51/44),"RsBag well keeps its 51:44 shape inside the panel "+size);
				Check(Inside(bag.Icon(i),well) && Inside(bag.Count(i),well),"icon and top-left count badge stay inside their well "+size);
				for(int j=0;j<i;j++)Check(!Overlap(well,bag.Slot(j)),"wells are disjoint hit targets "+size);
			}
			Check(MathF.Abs(bag.Slot(1).X-bag.Slot(0).X-bag.StepX)<.001f && MathF.Abs(bag.Slot(4).Y-bag.Slot(0).Y-bag.Cell)<.001f,"published slot steps match the grid "+size);
			Check(MathF.Abs(bag.Slot(0).X-panel.X-(panel.X+panel.Z-bag.Slot(3).X-bag.Slot(3).Z))<.001f,"grid is centred in the panel "+size);
			Check(Inside(bag.TitleRow,panel) && bag.TitleRow.Y+bag.TitleRow.W<=bag.Slot(0).Y,"title row sits above the grid "+size);
			Check(bag.HasClose==hud.Compact && (!bag.HasClose || Inside(bag.Close,bag.TitleRow)),"only the compact sheet has a close button, inside the title row "+size);
			foreach(float text in new[]{0f,90f,400f})
			{
				Vector4 title=bag.Title(text),left=bag.LeftRule(text),right=bag.RightRule(text);
				Check(Inside(title,bag.TitleRow) && !Overlap(title,left) && !Overlap(title,right) && (!bag.HasClose || title.X+title.Z<=bag.Close.X),"title and its rules share the row without crossing the close "+size);
			}
			Check(Inside(bag.Footer,panel) && bag.Footer.Y>=bag.GridBottom,"footer follows the grid inside the panel "+size);
			Check(Inside(bag.CoinIcon,bag.Footer) && Inside(bag.Coins,bag.Footer) && Inside(bag.Capacity,bag.Footer) && !Overlap(bag.Coins,bag.Capacity) && !Overlap(bag.CoinIcon,bag.Coins),"coins left and capacity right "+size);
			Check(Inside(bag.PagePrevious,panel) && Inside(bag.PageNext,panel) && !Overlap(bag.PagePrevious,bag.PageText) && !Overlap(bag.PageNext,bag.PageText),"pager keeps its controls in the footer "+size);
			if(hud.HasRibbon)Check(!Overlap(panel,hud.Ribbon) && !Overlap(panel,hud.Map) && !Overlap(panel,hud.Status) && !Overlap(panel,hud.Bottom),"docked backpack clears ribbon, ring, status and chat "+size);
			if(hud.Compact)Check(panel.Y+panel.W<=hud.Tab(0).Y && !Overlap(panel,hud.Tab(0)),"compact sheet ends above its tab row "+size);
			foreach(float text in new[]{120f,260f})
			{
				UsePillLayout pill=UsePillLayout.For(hud,text);
				Check(Inside(pill.Panel,new(0,0,hud.Width,hud.Height)) && Inside(pill.Icon,pill.Panel) && Inside(pill.Text,pill.Panel) && Inside(pill.Cancel,pill.Panel) && !Overlap(pill.Text,pill.Cancel),"use pill keeps its parts inside "+size);
				foreach(Vector4 other in new[]{hud.XpPill,hud.CombatTarget,hud.Vitals,hud.Map,hud.Status,hud.Objective,hud.Region,hud.Bottom,panel})Check(!Overlap(pill.Panel,other),"use pill clears XP pill, target frame, vitals, ring, status, tracker, chat and backpack "+size+" "+other);
			}
		}
		InventoryGesture gesture=new();gesture.Begin(2,"coin",false,Vector2.Zero);
		gesture.Move(new(5.99f,0),true,false);Check(gesture.Active && !gesture.Dragging,"drag threshold excludes sub6px");
		gesture.Move(new(6,0),false,false);Check(!gesture.Dragging,"missing press/held edge never simulates release/movement");
		gesture.Move(new(6,0),true,false);Check(gesture.Dragging,"threshold starts at exactly6px while held");
		Check(gesture.SourceMatches("coin") && !gesture.SourceMatches("log"),"authoritative source identity recheck");gesture.Cancel();Check(!gesture.Active && !gesture.Dragging && gesture.Source==-1,"cancel clears gesture state");
		gesture.Begin(-1,"bronze_sword",true,Vector2.Zero);gesture.Move(new(10,0),false,true);Check(gesture.Dragging && gesture.FromEquipment,"movement on released edge also suppresses click");
		Dictionary<string,int> inventory=new(){{"bronze_axe",1},{"coin",2147483547},{"log",int.MaxValue-100}};
		string[] placement=Enumerable.Repeat("",28).ToArray();placement[8]="bronze_axe";placement[27]="coin";
		List<BackpackSlot> first=InventoryUiLogic.DisplaySlots(inventory,placement,0);
		Check(first.Count==28 && first[0].Item=="" && first[8].Item=="bronze_axe" && first[27].Count==2147483547,"authoritative holes and aggregate coin count preserved");
		List<BackpackSlot> overflow=InventoryUiLogic.DisplaySlots(inventory,placement,1);
		Check(overflow.Count==28 && overflow.All(slot=>slot.Item=="log"),"large legacy inventory allocates only page-sized overflow without represented duplicates");
		var fallback=InventoryUiLogic.DisplaySlots(new Dictionary<string,int>{{"log",1}},null,0);Check(fallback.Count==28 && fallback[0].Item=="log" && fallback[1].Item=="","old snapshots keep sorted fallback padded with empty targets");
		var duplicateInventory=new Dictionary<string,int>{{"log",30},{"coin",99}};string[] duplicatePlacement=Enumerable.Repeat("log",28).ToArray();
		var duplicateOverflow=InventoryUiLogic.DisplaySlots(duplicateInventory,duplicatePlacement,1);Check(duplicateOverflow[0].Item=="log" && duplicateOverflow[1].Item=="log" && duplicateOverflow[2].Item=="coin" && duplicateOverflow[3].Item=="","overflow subtracts each represented physical copy once");
		const string state="{\"v\":1,\"type\":\"state\",\"tick\":1,\"you\":1,\"players\":[{\"id\":1,\"name\":\"a\",\"x\":0,\"z\":0,\"hp\":100,\"maxHp\":100,\"action\":\"idle\",\"xp\":0,\"inventory\":[]}],\"resources\":[],\"enemies\":[],\"message\":\"\",\"questComplete\":false}";
		static void Valid(string packet) {using var doc=JsonDocument.Parse(packet);VillageProtocol.Validate(doc.RootElement,1);}
		static void Reject(string packet) {try {Valid(packet);} catch(JsonException) {return;} throw new Exception("accepted invalid bagSlots");}
		string SlotField(IEnumerable<string> slots)=>"\"bagSlots\":"+JsonSerializer.Serialize(slots);
		string With(string fields)=>state.Replace("\"tick\":1",fields+",\"tick\":1");
		Valid(state);Valid(With(SlotField(placement)));
		foreach(int count in new[]{0,27,29,100}) Reject(With(SlotField(Enumerable.Repeat("",count))));
		foreach(string value in new[]{"null","{}","\"x\"","17"}) Reject(With("\"bagSlots\":"+value));
		foreach(string value in new[]{"null","17","true","{}","\"unknown\""}) Reject(With(SlotField(placement).Replace("\"bronze_axe\"",value)));
		Reject(state.Replace("\"xp\":0",SlotField(placement)+",\"xp\":0"));
		Reject(state.Replace("\"inventory\":[]}]","\"inventory\":[]},{\"id\":2,\"name\":\"remote\",\"x\":0,\"z\":0,\"hp\":10,\"maxHp\":10,\"action\":\"idle\","+SlotField(placement)+"}]"));
		Console.WriteLine("Backpack pure gesture threshold, bounded holes/coins/legacy overflow, optional shape and root-only privacy checks passed.");
	}
}
