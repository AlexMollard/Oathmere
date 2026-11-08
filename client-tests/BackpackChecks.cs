using System.Numerics;
using System.Text.Json;

static class BackpackChecks
{
	public static void Run()
	{
		static void Check(bool ok,string why) {if(!ok) throw new Exception(why);}
		foreach(var size in new[]{new Vector2(1136,639),new Vector2(834,469),new Vector2(574,323)})
		{
			BackpackLayout layout=InventoryUiLogic.Layout(size.X,size.Y);Vector4 slot=layout.Slot(0);
			Check(slot.Z==slot.W && slot.Z-4>=22,"redesign uses square slots with readable icons at "+size);
			Check(layout.Panel.Y+layout.Panel.W<=size.Y-8,"redesigned sidebar fits canvas "+size);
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
