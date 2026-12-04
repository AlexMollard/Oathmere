using System.Numerics;

static class ApprovedPartyUiChecks
{
	static void Check(bool value,string message){if(!value)throw new Exception("Approved party UI: "+message);}
	static bool Overlap(Vector4 a,Vector4 b)=>a.Z>0 && b.Z>0 && a.X<b.X+b.Z && b.X<a.X+a.Z && a.Y<b.Y+b.W && b.Y<a.Y+a.W;
	// A pessimistic stand-in for Source Sans 3 Bold; the real advances are proven in client-tests/social-ui.
	static float Measure(string text,float font)=>text.Length*font*.55f;
	static PartyRoster Roster(int members,int invites)
	{
		string[] names=new string[members];for(int i=0;i<members;i++)names[i]=i==0 ? "Traveller (you)" : "Wren "+i;
		return new(names,invites,members>0);
	}
	public static void Run()
	{
		foreach(Vector2 size in new[]{new Vector2(416,234),new Vector2(574,323),new Vector2(640,360),new Vector2(834,469),new Vector2(1280,720),new Vector2(1720,720),new Vector2(1920,1080)})foreach(bool expanded in new[]{false,true})
		{
			HudLayout hud=HudLayout.Calculate(size.X,size.Y);ChatLayout chat=ChatUiLogic.Layout(size.X,size.Y,expanded);
			PartyPanelLayout legacy=PartyPanelLayout.Calculate(hud,chat),legacyEmpty=PartyPanelLayout.Calculate(hud,chat,empty:true);
			Check(legacy.Button==legacyEmpty.Button && legacyEmpty.Panel.W<=legacy.Panel.W && legacy.Board.Members==4,"empty and full rosters share the button and the empty one is never taller");
			Vector4 card=ActivityUiLogic.Calculate(hud,true,false,true).Panel;
			foreach((int members,int invites) in new[]{(0,0),(0,1),(0,2),(1,0),(2,0),(4,0),(4,1)})
			{
				string state=$"{members} members, {invites} invites at {size} expanded {expanded}";
				PartyPanelLayout party=PartyPanelLayout.Calculate(hud,chat,Roster(members,invites),Measure);PartyBoardLayout board=party.Board;Vector4 panel=party.Panel;
				Check(party.Button==legacy.Button,"the Party button never moves with the roster "+state);
				// A cramped compact HUD (no room under the status line) lets the board rise over the minimap; nothing else is ever covered.
				bool cramped=!hud.HasRibbon && panel.Y<hud.Map.Y+hud.Map.W+8;
				Check(!Overlap(panel,chat.Panel) && !Overlap(panel,party.Button) && !Overlap(panel,hud.SessionToggle),"the board never covers chat or the Party/Menu buttons "+state+" panel "+panel);
				Check(cramped || !Overlap(panel,hud.Map) && !Overlap(panel,card),"the board never covers the minimap or the activity card unless the compact HUD is cramped "+state+" panel "+panel);
				for(int i=0;i<4;i++)Check(!Overlap(panel,chat.Channel(i)) && !Overlap(panel,hud.Tab(i)),"the board leaves chat tabs and dock tabs clickable "+state);
				Check(panel.X>=0 && panel.Y>=0 && panel.X+panel.Z<=size.X && panel.Y+panel.W<=size.Y,"the board fits the canvas "+state+" panel "+panel);
				Check(size.Y<=360 || expanded && !hud.HasRibbon || !Overlap(panel,hud.Status),"the board never covers the status line above 360 logical px of height or beside the expanded compact chat "+state+" panel "+panel+" status "+hud.Status);
				if(hud.HasRibbon)Check(!Overlap(panel,hud.Sidebar) && !Overlap(panel,hud.Ribbon) && panel.Y>=hud.DockedTop-.01f && panel.Y+panel.W<=hud.Sidebar.Y+hud.Sidebar.W+.01f,"desktop board clears the status line, backpack and ribbon on the backpack baseline "+state+" panel "+panel);
				else Check(cramped || panel.Y>=hud.Map.Y+hud.Map.W+8,"compact board hangs under the map "+state);
				// Every row the roster needs is inside the board, with the footer on the bottom edge
				Vector4 box=board.Box;
				// Below the approved 574x323 floor (the unsupported tiny HUD) the board only has to stay clear and on screen.
				// The 574x323 floor holds one to three members; a full party plus an invite needs 360 or more.
				if(size.Y<323 || size.Y<360 && members>=4 || size.Y<469 && members>=4 && invites>0)continue;
				for(int i=0;i<members;i++)Check(board.Card(i).Y+board.Card(i).W<=box.Y+box.W+.01f,"member card "+i+" inside the board "+state);
				if(board.InParty)Check(board.Chat.Y>=board.Card(members-1).Y+board.Card(members-1).W && board.Leave.Y+board.Leave.W<=box.Y+box.W+.01f && !Overlap(board.Chat,board.Leave),"footer clears the cards and its two buttons stay apart "+state);
				if(invites>0)Check(board.InviteCard.Y+board.InviteCard.W<=(members>0 ? board.Card(0).Y : board.Slots>0 ? board.Slot(0).Y : box.Y+box.W)+.01f && !Overlap(board.InviteButton(0,invites>1 ? 3 : 2),board.InviteButton(1,invites>1 ? 3 : 2)),"invite card sits above the roster with separate Accept and Decline "+state);
				if(members==0 && size.Y>=323)Check(board.Slots==1,"the solo hint slot is on screen "+state+" panel "+panel+" map "+hud.Map+" status "+hud.Status+" toggle "+hud.SessionToggle+" chat "+chat.Panel);
				if(members>0 && members<4 && invites==0 && size.Y>=720)Check(board.Slots==4-members,"every empty slot is on screen "+state);
			}
		}
		Console.WriteLine("Party board geometry, docking clearance, footer and invite rows passed across normal, compact and fractional canvases.");
	}
}
