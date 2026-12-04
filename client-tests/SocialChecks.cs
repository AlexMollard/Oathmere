using System.Numerics;
using System.Text.Json;

static class SocialChecks
{
	static void Check(bool value,string message){if(!value)throw new Exception("Social: "+message);}
	public static void Run()
	{
		// The Party unread pill widens only the Party tab, which stays clear of More and the chevron at every tier and mode
		foreach(Vector2 size in new[]{new Vector2(1920,1080),new Vector2(1280,720),new Vector2(900,600),new Vector2(640,360),new Vector2(559,319),new Vector2(480,270),new Vector2(416,234)})
			foreach(bool expanded in new[]{false,true})foreach(bool reading in new[]{false,true})foreach(bool collapsed in new[]{false,true})
			{
				bool desktop=ChatUiLogic.Layout(size.X,size.Y,expanded,reading,collapsed).Desktop;
				ChatLayout l=ChatUiLogic.Layout(size.X,size.Y,expanded,reading,collapsed,ChatLayout.BadgeSpace(ChatLayout.BadgeWidth(14),desktop));Vector4 party=l.Channel(2);
				ChatLayout plain=ChatUiLogic.Layout(size.X,size.Y,expanded,reading,collapsed);Vector4 pill=l.BadgePill(ChatLayout.BadgeWidth(14),8);
				Check(l.BadgeCorner==(l.PartyBadge==0) && party.Z==(desktop ? 60 : 30)+l.PartyBadge && party.X+party.Z<=l.Chevron.X+.01f && pill.X+pill.Z<=party.X+party.Z+.01f && pill.X>=party.X,$"Party badge stays inside Party, left of the chevron {size} {expanded}/{reading}/{collapsed} party {party} chevron {l.Chevron}");
				Check(l.Expand.Z<=0 || l.Expand.Y!=party.Y || party.X+party.Z<=l.Expand.X+.01f,$"Party badge stays left of More {size} {expanded}/{reading}/{collapsed}");
				Check(l.Expand==plain.Expand && l.Chevron==plain.Chevron && l.Input==plain.Input && l.Log==plain.Log && l.Channel(1)==plain.Channel(1),$"Party badge moves nothing but Party {size} {expanded}/{reading}/{collapsed}");
				Check(desktop==l.Desktop && (size.X<500 || !l.BadgeCorner),$"Only the tiny board falls back to the corner pill {size}");
			}
		DisplayNameState identity=new();Check(DisplayNameState.Preferred(null)=="Traveller" && DisplayNameState.Preferred(" Mara ")=="Mara" && DisplayNameState.Preferred(new string('x',33))=="Traveller","preferred name restores through existing nickname validation");
		foreach(string unsafeName in new[]{"   ","bad\u0085","bad\u202e","\ud800"})Check(!VillageProtocol.TryNickname(unsafeName,out _,out _),"unsafe display-prefix names are rejected before sending");
		Check(VillageProtocol.TryNickname("Élin",out _,out _),"valid Unicode display name remains available");
		Check(identity.Observe(7,"Mara","Traveller",false).ReplaceDraft,"first authoritative identity replaces default field");
		Check(!identity.Observe(7,"Mara","Draft",false).Changed,"ordinary snapshots do not clobber a draft");
		var renamed=identity.Observe(7,"Elin","Next",true);Check(renamed.Changed && !renamed.ReplaceDraft && identity.Name=="Elin","accepted names update canonical identity while active editing is preserved");
		Check(!identity.Observe(7,"Rowan","Next",false,true).ReplaceDraft,"accepted rename cannot overwrite a newer draft on its Enter submission frame");
		Check(!identity.Observe(7,"Bryn","Next",false,false,true).ReplaceDraft,"accepted rename cannot overwrite mouse Apply draft");
		Check(!identity.Observe(7,"Mara","Next",false).ReplaceDraft,"accepted rename cannot overwrite a dirty draft after blur");
		Check(identity.Observe(7,"Next","Next",false).ReplaceDraft,"matching acknowledgement synchronizes accepted draft");
		identity.ResetConnection();Check(identity.Observe(7,"Elin","Old draft",false).ReplaceDraft,"full reconnect restores canonical name without changing stable ID");
		Check(identity.Observe(8,"New traveller","Old draft",false).ReplaceDraft,"different authenticated identity restores its canonical name");
		var expectedChannels=new[]{("Near","nearby"),("World","world"),("Party","party"),("All","nearby")};
		for(int i=0;i<expectedChannels.Length;i++)
		{
			var channel=ChatUiLogic.Channel(i);Check(channel.Label==expectedChannels[i].Item1 && channel.Wire==expectedChannels[i].Item2,"visible channel label maps to intended wire audience");
		}
		Check(ChatUiLogic.Channel(2).Wire=="party" && ChatUiLogic.Channel(2).Filter=="party","Party selection never leaks to Nearby or World");
		Check(ChatUiLogic.TryMessage(" hello ",out string text,out _) && text=="hello","trim ordinary chat");
		Check(!ChatUiLogic.TryMessage(" \t",out _,out _) && !ChatUiLogic.TryMessage("hello\nworld",out _,out _),"empty/control rejected");
		Check(ChatUiLogic.TryMessage(new string('x',240),out _,out _) && !ChatUiLogic.TryMessage(new string('x',241),out _,out _),"byte boundary enforced");
		Check(!ChatUiLogic.TryMessage(new string('é',121),out _,out _) && !ChatUiLogic.TryMessage("\ud800",out _,out _),"UTF8 limit and incomplete scalar rejected");
		Check(ChatUiLogic.Clip("a😀bcdef",5)=="a...","truncation preserves complete Unicode scalars");
		Check(ChatUiLogic.OpenOnEnter(true,false,false) && !ChatUiLogic.OpenOnEnter(true,true,false) && !ChatUiLogic.OpenOnEnter(true,false,true),"Enter respects other text editors and modal flow");
		Check(ChatUiLogic.CaptureKeys(true,false,false,false) && ChatUiLogic.CaptureKeys(false,true,false,false) && ChatUiLogic.CaptureKeys(false,false,true,false) && ChatUiLogic.CaptureKeys(false,false,false,true),"edit/open/submit/cancel capture the entire same-frame game-key route");
		Check(!ChatUiLogic.CaptureKeys(false,false,false,false),"normal world input remains available");
		foreach(bool editing in new[]{false,true})foreach((bool menu,bool stop) in new[]{(true,false),(false,true)})
		{
			bool header=ChatUiLogic.HeaderPassThrough(menu,stop);bool consumed=!header && ChatUiLogic.CaptureKeys(editing,false,false,false);
			bool rootShortCircuits=consumed || ChatUiLogic.KeyboardCaptured(header,false,editing);
			Check(header && !rootShortCircuits,"Menu and Stop reach the existing session handler even while textbox editing survives ClearFocus until the next UI tick");
		}
		ChatFocusPolicy focusedButton=new(false,false,true);Check(focusedButton.PointerControlsAllowed && !focusedButton.EnterToChatAllowed,"Bag/Run focus must not swallow the next clicked chat tab or party button");
		ChatFocusPolicy modal=new(true,false,false);Check(!modal.PointerControlsAllowed && !modal.EnterToChatAllowed,"existing modal still owns pointer and Enter");
		Check(ChatUiLogic.LabelHit(new(110,100),new(100,100),80,25) && !ChatUiLogic.LabelHit(new(145,100),new(100,100),80,25) && !ChatUiLogic.LabelHit(Vector2.Zero,new(-1,-1),200,25),"visible nameplate hit is bounded and rejects behind-camera sentinel");
		SocialState state=new();
		for(ulong i=1;i<=80;i++)Check(state.Add(new(i,i,"chat","nearby",7,"Mara","hello",0)),"ordered event accepted");
		Check(state.Messages.Count==64 && state.Messages[0].Id==17 && !state.Add(new(80,80,"chat","nearby",7,"spoof","duplicate",0)),"bounded history and reliable duplicate protection");
		state.SetMuted(7,true);Check(!state.Add(new(81,81,"chat","nearby",7,"Mara","muted",0)),"stable ID mute ignores message");
		state.SetMuted(7,false);Check(!state.Add(new(81,81,"chat","nearby",7,"Mara","duplicate",0)),"muted event still advances dedup");
		for(ulong id=1;id<=128;id++)Check(state.SetMuted(id,true),"mute capacity accepts first128");
		Check(!state.SetMuted(129,true) && !state.IsMuted(129),"full mute list reports refusal honestly");state.ClearMuted();
		state.NewConnection();Check(state.Add(new(1,1,"chat","world",8,"Hale","new server",0)) && state.Messages.Count==64,"server restart event IDs may reset without replaying history");
		using var packet=JsonDocument.Parse("{\"v\":1,\"type\":\"social\",\"event\":{\"id\":18446744073709551615,\"tick\":20,\"kind\":\"greet\",\"channel\":\"nearby\",\"player\":7,\"name\":\"Mara\",\"text\":\"greets you.\",\"target\":8}}");
		Check(SocialProtocol.ReadMessage(packet.RootElement).Id==ulong.MaxValue,"64-bit event identity survives JSON");
		using var snapshot=JsonDocument.Parse("{\"onlineCount\":500,\"party\":{\"id\":18446744073709551615,\"leader\":7,\"members\":[{\"id\":7,\"name\":\"Mara\",\"x\":1,\"z\":2,\"hp\":80,\"maxHp\":100,\"online\":true},{\"id\":8,\"name\":\"Hale\",\"x\":9,\"z\":2,\"hp\":100,\"maxHp\":100,\"online\":false}]},\"partyInvites\":[{\"id\":18446744073709551614,\"from\":9,\"name\":\"Elin\",\"expiresTick\":800}]}");
		state.ReadSnapshot(snapshot.RootElement,2);
		Check(state.OnlineCount==500 && state.NearbyCount==2 && state.PartyId==ulong.MaxValue && state.Members.Count==2 && !state.Members[1].Online && state.Invites[0].Id==ulong.MaxValue-1,"world presence differs from interest and grace preserves offline party member");
		using var clear=JsonDocument.Parse("{\"onlineCount\":1,\"party\":null,\"partyInvites\":[]}");state.ReadSnapshot(clear.RootElement,1);Check(state.Members.Count==0 && state.Invites.Count==0 && state.PartyId==0,"leave/restart clears ephemeral party UI");
		foreach(string invalid in new[]{"{\"onlineCount\":0,\"party\":null,\"partyInvites\":[]}","{\"onlineCount\":2,\"party\":{\"id\":1,\"leader\":9,\"members\":[{\"id\":7,\"name\":\"Mara\",\"x\":0,\"z\":0,\"hp\":100,\"maxHp\":100,\"online\":true}]},\"partyInvites\":[]}"})
		{
			bool rejected=false;using var document=JsonDocument.Parse(invalid);try{state.ReadSnapshot(document.RootElement,1);}catch(JsonException){rejected=true;}
			Check(rejected && state.PartyId==0 && state.Members.Count==0,"malformed social snapshots reject atomically without stale party state");
		}
		foreach((float width,float height) in new[]{(1280f,720f),(640f,360f)})foreach(bool expanded in new[]{false,true})
		{
			ChatLayout layout=ChatUiLogic.Layout(width,height,expanded);Check(layout.Panel.X>=0 && layout.Panel.Y>=0 && layout.Panel.X+layout.Panel.Z<=width && layout.Panel.Y+layout.Panel.W<=height,"normal/compact panel fits");
			foreach(Vector4 rect in new[]{layout.Log,layout.Input,layout.Expand,layout.Channel(0),layout.Channel(3)})Check(rect.X>=layout.Panel.X && rect.Y>=layout.Panel.Y && rect.X+rect.Z<=layout.Panel.X+layout.Panel.Z+.01f && rect.Y+rect.W<=layout.Panel.Y+layout.Panel.W+.01f,"all chat controls stay inside panel");
			Check(layout.Lines>=(width==640 ? 2 : 3) && layout.Input.W>=22,"readable collapsed rows and input hit target");
			Check(layout.Log.Y+layout.Log.W<=layout.Input.Y,"log rows never overlap editable input");
		}
		string directions="Meet beside the old northern bridge after you gather four copper ore; then we can forge two bars and return together to defend the village from the Mire Warden.";
		foreach(int columns in new[]{42,70})foreach(string filter in new[]{"all","nearby","world","party"})
		{
			List<SocialMessage> messages=new(){new(1,1,"chat",filter=="all" ? "nearby" : filter,7,"Mara",directions,0)};
			List<string> visual=ChatUiLogic.HistoryLines(messages,filter,_=>false,8,columns);Check(visual.Count>2,"accepted directions wrap into visual rows");
			string full=string.Join(" ",visual);Check(full.Contains("village from the Mire Warden."),"last words of accepted message are readable");
			HashSet<string> read=new();for(int offset=0;offset<visual.Count;offset++)foreach(string line in ChatUiLogic.Page(visual,2,offset).Text.Split('\n'))read.Add(line);
			foreach(string line in visual)Check(read.Contains(line),"visual-line scrolling can reach every accepted character at normal and640 widths");
		}
		Console.WriteLine("MMO chat text/focus, bounded identity history, mute/reset, party presence and normal/640 layout checks passed.");
	}
}
