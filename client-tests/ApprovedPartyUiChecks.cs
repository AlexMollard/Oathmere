using System.Numerics;

static class ApprovedPartyUiChecks
{
	static void Check(bool value,string message){if(!value)throw new Exception("Approved party UI: "+message);}
	static bool Overlap(Vector4 a,Vector4 b)=>a.X<b.X+b.Z && b.X<a.X+a.Z && a.Y<b.Y+b.W && b.Y<a.Y+a.W;
	public static void Run()
	{
		foreach(Vector2 size in new[]{new Vector2(574,323),new Vector2(640,360),new Vector2(834,469),new Vector2(1280,720),new Vector2(1720,720)})foreach(bool expanded in new[]{false,true})
		{
			HudLayout hud=HudLayout.Calculate(size.X,size.Y);ChatLayout chat=ChatUiLogic.Layout(size.X,size.Y,expanded);
			PartyPanelLayout party=PartyPanelLayout.Calculate(hud,chat);ActivityLayout activity=ActivityUiLogic.Calculate(hud);
			PartyPanelLayout empty=PartyPanelLayout.Calculate(hud,chat,empty:true);
			Check(empty.Button==party.Button && empty.Panel.X==party.Panel.X && empty.Panel.Z==party.Panel.Z && empty.Panel.W==64,"empty help changes only panel height and its normal vertical anchor");
			Check(hud.Compact ? empty.Panel.Y==party.Panel.Y : empty.Panel.Y+empty.Panel.W==chat.Panel.Y-8,"two-line help stays under compact map or eight pixels above normal chat");
			Check(!Overlap(empty.Panel,chat.Panel) && !Overlap(empty.Panel,hud.Map),"short empty help leaves chat and minimap exposed");
			Check(!Overlap(party.Panel,activity.Panel),"open party roster never covers work, low-health or slam warning");
			Check(!Overlap(party.Panel,chat.Panel) && !Overlap(party.Panel,hud.Map),"roster remains beside chat and below compact minimap");
			Check(party.Panel.X>=8 && party.Panel.Y>=8 && party.Panel.X+party.Panel.Z<=size.X-8 && party.Panel.Y+party.Panel.W<=size.Y-8,"roster fits supported normal, compact and fractional-DPI canvases");
			for(int i=0;i<4;i++)Check(!Overlap(party.Button,chat.Channel(i)),"party button never covers a chat audience tab");
			// Ember forge: desktop Party is the ribbon button; without a ribbon Party n/4 and Menu share the row above the dock tabs (was the chat header).
			if(hud.HasRibbon)Check(party.Button==default,"desktop Party lives on the ribbon");
			else Check(!Overlap(party.Button,hud.SessionToggle) && party.Button.Z>=84,"full Party4/4 label has dedicated width before Menu");
			if(hud.Compact)for(int i=0;i<4;i++)Check(!Overlap(party.Panel,hud.Tab(i)),"compact party roster leaves dock actions accessible");
		}
		Console.WriteLine("Party roster warning priority, compact column, header audience controls and readable button bounds passed.");
	}
}
