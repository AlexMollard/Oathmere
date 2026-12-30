using System.Numerics;
using System.Text.Json;

static class ActivityChecks
{
	public static void Run()
	{
		static void Check(bool ok,string why) {if(!ok) throw new Exception(why);}
		Check(ActivityUiLogic.Progress("approaching",10,20)==0 && ActivityUiLogic.Progress("idle",10,20)==0,"approach and idle never fake work progress");
		Check(ActivityUiLogic.Progress("active",10,20)==.5f && ActivityUiLogic.Progress("active",30,20)==1 && ActivityUiLogic.Progress("active",0,0)==0,"active authoritative bounded progress");
		Check(ActivityUiLogic.MovementText(true,0,false).Contains("Low energy") && ActivityUiLogic.MovementText(true,3,false).Contains("Low energy"),"run fallback remains explicit below restart energy");
		Check(ActivityUiLogic.MovementText(false,50,false)=="Walking" && ActivityUiLogic.MovementText(true,70,true)=="Running","walk/run state uses snapshot flags");
		ActivityReceiptTracker tracker=new();Dictionary<string,int> items=new(){{"log",1}};int[] xp=new int[SkillUiLogic.Count];xp[0]=10;
		Check(tracker.Observe(items,xp)=="","initial state suppresses old receipt notices");items["log"]=2;xp[0]=20;
		string receipt=tracker.Observe(items,xp);Check(receipt.Contains("+1 "+ItemIconText.Token("log")) &&receipt.Contains("+10 Woodcutting XP"),"accepted item and skill XP delta produces receipt");
		Check(tracker.Observe(items,xp)=="","duplicate snapshot cannot replay reward");tracker.Reset();Check(tracker.Observe(items,xp)=="","reconnect suppresses replayed reward");
		items["log"]=0;xp[0]=10;Check(tracker.Observe(items,xp)=="","consumption or downward correction never pretends positive reward");
		using(var packet=JsonDocument.Parse(ActivityUiLogic.RunPacket(9,true))) Check(packet.RootElement.EnumerateObject().Count()==4 && packet.RootElement.GetProperty("type").GetString()=="run" && packet.RootElement.GetProperty("enabled").GetBoolean(),"exact authoritative run command shape");
		ActivityLayout normal=ActivityUiLogic.Calculate(HudLayout.Calculate(1280,720));
		Check(normal.Panel.Z<=320 && normal.Panel.W<=108 && normal.Stop==default,"normal work card uses compact readable geometry without duplicate Stop");
		foreach(Vector2 size in new[]{new Vector2(1280,720),new Vector2(834,469),new Vector2(640,360)})
		{
			HudLayout hud=HudLayout.Calculate(size.X,size.Y);ActivityLayout brief=ActivityUiLogic.Calculate(hud,true,true);
			Check(brief.Panel.Z<=300&&brief.Panel.W==76&&brief.Detail.Z==brief.Panel.Z-24&&brief.Detail.W==36,"brief feedback reserves two readable lines without an icon gutter");
			Check(brief.Icon==default&&brief.Progress==default&&brief.ProgressLabel==default&&brief.Receipt==default&&brief.Stop==default,"brief fields have no ghost rectangles");
		}
		HudLayout tiny=HudLayout.Calculate(416,234);Check(ActivityUiLogic.Calculate(tiny,true,true)==ActivityUiLogic.Calculate(tiny,true,false),"brief mode preserves exact tiny warning geometry");
		foreach(var size in new[]{new Vector2(1136,639),new Vector2(834,469),new Vector2(574,323)})
		{
			HudLayout hud=HudLayout.Calculate(size.X,size.Y);ActivityLayout activity=ActivityUiLogic.Calculate(hud);SkillPanelLayout skills=SkillPanelLayout.Calculate(hud);
			foreach(Vector4 rect in new[]{activity.Panel,activity.Run,activity.Progress,activity.Stop}) Check(rect.X>=0 && rect.Y>=0 && rect.X+rect.Z<=size.X && rect.Y+rect.W<=size.Y,"work and vital widgets fit the canvas "+size);
			Check(activity.Run==hud.RunControl && activity.Progress.Y+activity.Progress.W<=activity.Receipt.Y,"run has its own vital region and work progress precedes receipt text");
			// The run toggle is the minimap's round run gem now (was a 70+ unit row button).
			Check(activity.Run.Z>=22 && activity.Run.Z==activity.Run.W && activity.Progress.Z>=120,"compact activity retains usable run/strip");
			for(int i=0;i<SkillUiLogic.Count;i++) {Vector4 tile=skills.SkillTile(i);Check(tile.Y>=0 && tile.Y+tile.W<=size.Y && tile.X+tile.Z<=size.X,"skill cards fit the canvas "+size);}
			for(int b=0;b<SkillPanelLayout.Bands;b++) {Vector4 band=skills.Band(b);Check(band.Y+band.W<=skills.Grid.Y && skills.Grid.Y+skills.Grid.W<=skills.Selected.Y,"level bands precede the all-level grid and its selected bar "+size);}
			for(int level=1;level<=SkillUiLogic.MaxLevel;level++) Check(SkillPanelLayout.PageForLevel(level,SkillPanelLayout.BandLevels)>=0 && SkillPanelLayout.PageForLevel(level,SkillPanelLayout.BandLevels)<skills.PageCount,"all levels reachable by finite pages");
		}
		Check(ActivityUiLogic.OrderText("work",.5f,12)=="50% / 12 left" && ActivityUiLogic.OrderText("work",.5f,1)=="50%" && ActivityUiLogic.OrderText("gather",.5f,0)=="50% / repeats","an order counts down and gathering says it goes on");
		Console.WriteLine("Activity phases, run fallback/packets, receipt suppression and icon-grid/all-level guide layout checks passed.");
	}
}
