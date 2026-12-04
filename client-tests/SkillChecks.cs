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
		static bool Inside(Vector4 outer,Vector4 inner)=>inner.X>=outer.X-.01f && inner.Y>=outer.Y-.01f && inner.X+inner.Z<=outer.X+outer.Z+.01f && inner.Y+inner.W<=outer.Y+outer.W+.01f;
		static bool Apart(Vector4 a,Vector4 b)=>a.X+a.Z<=b.X || b.X+b.Z<=a.X || a.Y+a.W<=b.Y || b.Y+b.W<=a.Y;
		// RsSkills at the mockup's own 1280x720: each panel is its CSS box plus the skin's 4 unit outline
		SkillPanelLayout desk=SkillPanelLayout.Calculate(HudLayout.Calculate(1280,720));
		// The boards drop by dy (under 12 units) below the mockup's anchor, only to clear the HUD status line.
		float dy=desk.List.Y-234;
		Check(dy>=0 && dy<12 && desk.List.Y>=HudLayout.Calculate(1280,720).DockedTop-.01f && desk.Detail==new Vector4(514,86+dy,440,620) && desk.List==new Vector4(962,234+dy,248,472) && desk.K==1 && !desk.Inline && desk.Spotlight,"desktop panels sit on the mockup's boxes");
		Check(desk.Ring==new Vector4(534,104+dy,86,86) && desk.BandStrip==new Vector4(534,200+dy,400,68) && desk.Spot==new Vector4(534,278+dy,400,70) && desk.Selected==new Vector4(534,624+dy,400,64),"detail landmarks match the mockup");
		Check(desk.SkillTile(0)==new Vector4(978,299+dy,(216-8)/3f,46) && desk.TitleRow==new Vector4(978,250+dy,216,24) && desk.FooterRule.Y==663+dy && MathF.Abs(desk.GridTile-44.125f)<.01f,"list landmarks match the mockup");
		foreach(var viewport in new[]{new Vector2(320,320),new Vector2(416,234),new Vector2(574,323),new Vector2(640,360),new Vector2(853.3333f,480),new Vector2(640,1000),new Vector2(1280,720),new Vector2(1280,889)})
		{
			HudLayout layout=HudLayout.Calculate(viewport.X,viewport.Y);SkillPanelLayout l=SkillPanelLayout.Calculate(layout);Vector4 screen=new(0,0,viewport.X,viewport.Y);
			Check(Inside(screen,l.Detail) && (l.Inline || Inside(screen,l.List) && Apart(l.List,l.Detail) && Apart(l.List,layout.Ribbon)),"skills panels fit the viewport apart from each other and the ribbon "+viewport);
			Check(l.Inline || l.K>=SkillPanelLayout.MinK,"two panels only while they stay readable "+viewport);
			for(int i=0;i<4;i++)Check(Inside(l.Inline ? l.Box : l.ListBox,l.SkillTile(i)) && (l.Inline || Apart(l.SkillTile(i),l.FooterRule)),"skill tiles sit in their panel "+viewport);
			for(int b=0;b<SkillPanelLayout.Bands;b++)Check(Inside(l.BandStrip,l.Band(b)),"bands fit their strip "+viewport);
			for(int j=0;j<SkillPanelLayout.BandLevels;j++)Check(Inside(l.Grid,l.Tile(j)) && l.Tile(j).Z>=20,"all ten level tiles fit the grid "+viewport);
			Check(Inside(l.Box,l.Selected) && Inside(l.Box,l.Hero) && l.Close.X>=l.Name.X && l.Font(10)>=SkillPanelLayout.MinFont,"detail rows fit "+viewport);
			Check(!l.Spotlight || Inside(l.Box,l.Spot) && Apart(l.Spot,l.Grid),"spotlight fits "+viewport);
		}
		SkillUiLogic world=new();
		using(JsonDocument data=JsonDocument.Parse(File.ReadAllText(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../game/assets/world/world.json"))))) world.ReadWorld(data.RootElement);
		SkillDefinition combat=world.Skills[3],wood=world.Skills[0];
		Check(combat.Unlocks.Count==11 && SkillUiLogic.BandUnlocks(combat,0)==7 && SkillUiLogic.BandUnlocks(combat,1)==4 && SkillUiLogic.BandUnlocks(wood,1)==0,"all eleven combat unlocks fall in the two bands");
		Check(SkillUiLogic.StateOf(3,4)==SkillLevelState.Unlocked && SkillUiLogic.StateOf(4,4)==SkillLevelState.Current && SkillUiLogic.StateOf(5,4)==SkillLevelState.Locked,"tile states keep the guide's Current, Unlocked and Locked");
		Check(SkillUiLogic.DefaultPick(wood,3,0)==5 && SkillUiLogic.DefaultPick(wood,3,1)==11 && SkillUiLogic.DefaultPick(wood,12,1)==11,"a band opens on the next unlock, else its first level");
		SkillSpotlight next=world.Spotlight(wood,150);
		Check(next.Level==5 && next.Name=="Two logs per charge" && next.ToGo=="350 XP" && next.Progress==0,"spotlight names the next real unlock and the XP still needed");
		Check(world.Spotlight(wood,world.Thresholds[9]).Name=="Level 20 mastery" && world.Spotlight(wood,9500).ToGo=="Mastered","past the last unlock the spotlight keeps the mastery line");
		Check(SkillUiLogic.Status(SkillLevelState.Locked,world.XpTo(12,150))=="3,150 XP" && SkillUiLogic.MaxTotal==80,"locked status and total level cap use game data");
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
