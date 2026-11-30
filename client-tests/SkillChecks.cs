using System.Numerics;
using System.Text.Json;

static class SkillChecks
{
	public static void Run()
	{
		static void Check(bool ok,string message) {if(!ok) throw new Exception(message);}
		SkillUiLogic logic=new();
		foreach(var pair in new[]{(0,1),(49,1),(50,2),(149,2),(150,3),(9499,19),(9500,20)}) Check(logic.Level(pair.Item1)==pair.Item2,"skill level boundary "+pair.Item1);
		Check(logic.Progress(0)==0 && logic.Progress(25)==.5f && logic.Progress(50)==0 && logic.Progress(9500)==1,"threshold-relative bars and full max bar");
		Check(logic.Detail(2,49).Contains("1 to level 2") && logic.Detail(2,49).Contains("L2: Tempered sword"),"next useful unlock and remaining XP");
		Check(logic.Detail(2,50).Contains("Current: Tempered sword") && logic.Detail(2,50).Contains("L3: Artisan orders"),"current and next unlock advance");
		Check(logic.Detail(0,9500).Contains("Maxed") && !logic.Detail(0,9500).Contains("to level 21"),"cap has no invalid next level");
		Check(logic.Observe(new[]{50,0,0,0})=="","initial join does not replay levels");
		string jump=logic.Observe(new[]{500,150,0,9500});
		Check(jump.Contains("Woodcutting 5") && jump.Contains("Two per charge") && jump.Contains("Mining 3") && jump.Contains("Combat 20"),"multiple skills and multiple-level jumps report final level and crossed unlocks");
		Check(logic.Observe(new[]{500,150,0,9500})=="","repeated snapshot never replays notification");
		logic.Reset();Check(logic.Observe(new[]{9500,9500,9500,9500})=="","reconnect never replays old levels");
		Check(!SkillUiLogic.ToggleAllowed(true,true) && SkillUiLogic.ToggleAllowed(true,false),"text input suppresses K");
		foreach(string item in new[]{"tempered_sword","warden_blade"}) Check(InventoryUiLogic.IsKnown(item) && InventoryUiLogic.IsWeapon(item) && CharacterAnimationState.Tool(CharacterPose.Attack,item,true)=="ToolSword","tier inventory/equipment/tool "+item);
		Check(InventoryUiLogic.SlotCount(new Dictionary<string,int>{{"tempered_sword",2},{"warden_blade",1}})==3,"tiers use nonstacking slots");
		foreach(var viewport in new[]{new Vector2(320,320),new Vector2(640,360),new Vector2(1280,720)})
		{
			HudLayout layout=HudLayout.Calculate(viewport.X,viewport.Y);Vector4 panel=layout.Detail,details=layout.SkillDetails;
			Check(panel.Y+panel.W<=viewport.Y && panel.X+panel.Z<=viewport.X,"skills panel fits viewport "+viewport);
			Check(details.Y+details.W<=panel.Y+panel.W && details.W>=80,"selected details fit compact panel "+viewport);
			SkillPanelLayout controls=SkillPanelLayout.Calculate(layout);for(int i=0;i<4;i++) {Vector4 row=controls.Tile(i);Check(row.Y>=layout.Content.Y && row.Y+row.W<=controls.Heading.Y,"selection grid precedes selected skill details "+viewport);}
		}
		const string state="{\"v\":1,\"type\":\"state\",\"tick\":1,\"you\":1,\"players\":[{\"id\":1,\"name\":\"a\",\"x\":0,\"z\":0,\"hp\":100,\"maxHp\":100,\"action\":\"idle\",\"xp\":2147483547,\"inventory\":[]}],\"resources\":[],\"enemies\":[],\"message\":\"\",\"questComplete\":false}";
		const string skills="\"skills\":{\"woodcutting\":0,\"mining\":50,\"smithing\":150,\"combat\":9500}";
		static void Valid(string packet) {using var doc=JsonDocument.Parse(packet);VillageProtocol.Validate(doc.RootElement,1);}
		static void Reject(string packet) {try {Valid(packet);} catch(JsonException) {return;} throw new Exception("accepted malformed skill snapshot: "+packet);}
		string With(string fields)=>state.Replace("\"tick\":1",fields+",\"tick\":1");
		Valid(state);Valid(With(skills+",\"legacyXp\":2147483547"));
		Reject(With(skills));Reject(With("\"legacyXp\":0"));
		foreach(string value in new[]{"-1","9501","1.5","\"3\"","null","{}"}) Reject(With(skills.Replace("\"mining\":50","\"mining\":"+value)+",\"legacyXp\":0"));
		Reject(With(skills.Replace("\"combat\":9500","\"unknown\":0")+",\"legacyXp\":0"));
		Reject(With(skills.Replace("\"combat\":9500", "\"mining\":0")+",\"legacyXp\":0"));
		Reject(With(skills.Replace(",\"combat\":9500","")+",\"legacyXp\":0"));
		foreach(string value in new[]{"-1","2147483548","1.2","\"0\"","null"}) Reject(With(skills+",\"legacyXp\":"+value));
		Reject(With(skills+",\"legacyXp\":1").Replace("\"xp\":2147483547","\"xp\":0"));
		foreach(string field in new[]{skills,"\"legacyXp\":0"})
		{
			Reject(state.Replace("\"xp\":2147483547",field+",\"xp\":2147483547"));
			const string remote="{\"id\":2,\"name\":\"remote\",\"x\":0,\"z\":0,\"hp\":10,\"maxHp\":10,\"action\":\"idle\",";
			Reject(state.Replace("\"inventory\":[]}]","\"inventory\":[]},"+remote+field+"}]"));
		}
		Console.WriteLine("Skill thresholds, bars, cap, unlocks, notifications, layout, tier visuals and paired bounded/private protocol passed.");
	}
}
