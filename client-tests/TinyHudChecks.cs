using System.Numerics;

static class TinyHudChecks
{
	public static void Run()
	{
		static void Check(bool value,string message){if(!value)throw new Exception(message);}
		static bool Overlap(Vector4 a,Vector4 b)=>a.Z>0 && a.W>0 && b.Z>0 && b.W>0 && a.X<b.X+b.Z && b.X<a.X+a.Z && a.Y<b.Y+b.W && b.Y<a.Y+a.W;
		foreach(Vector2 size in new[]{new Vector2(416,234),new Vector2(480,270),new Vector2(559,319)})
		{
			HudLayout hud=HudLayout.Calculate(size.X,size.Y);ChatLayout chat=ChatUiLogic.Layout(size.X,size.Y,false);
			Check(hud.Region==default && hud.Objective==default,"tiny tracker collapses instead of covering vitals/chat "+size);
			Vector4[] essentials={hud.Vitals,hud.Map,chat.Panel,hud.Tab(0),hud.Tab(1),hud.Tab(2),hud.Tab(3)};
			for(int i=0;i<essentials.Length;i++)
			{
				Vector4 rect=essentials[i];Check(rect.X>=8 && rect.Y>=8 && rect.X+rect.Z<=size.X-8 && rect.Y+rect.W<=size.Y-8,"tiny essential stays inside margin "+size);
				for(int j=0;j<i;j++)Check(!Overlap(rect,essentials[j]),"tiny actual visible essential rectangles never overlap "+size);
			}
			// The run toggle is now the ring's round run gem; it keeps at least the approved 22 unit hit height.
			Check(chat.Lines>=3 && chat.Font==12 && chat.Input.W==30 && hud.RunControl.W>=22 && hud.RunControl==MinimapLayout.For(hud).RunButton,"tiny chat/run retain approved rows, font and hit heights");
			Vector4 party=PartyPanelLayout.Calculate(hud,chat).Button;
			Vector4[] headerControls={party,hud.SessionToggle,hud.Control(3)};
			for(int i=0;i<headerControls.Length;i++)
			{
				Vector4 rect=headerControls[i];Check(rect.X>=8 && rect.Y>=8 && rect.X+rect.Z<=size.X-8 && rect.Y+rect.W<=size.Y-8,"tiny social header control inside margin");
				foreach(Vector4 essential in essentials)Check(!Overlap(rect,essential),"tiny social actions clear essential panels");
				for(int j=0;j<i;j++)Check(!Overlap(rect,headerControls[j]),"tiny social actions remain independently clickable");
				for(int channel=0;channel<4;channel++)Check(!Overlap(rect,chat.Channel(channel)),"tiny social actions never steal channel clicks");
			}
			ActivityLayout activity=ActivityUiLogic.Calculate(hud,true);
			foreach(Vector4 essential in essentials)Check(!Overlap(activity.Panel,essential),"expanded tiny warning clears essential controls "+size);
			foreach(Vector4 control in headerControls)Check(!Overlap(activity.Panel,control),"tiny warning clears social actions");
		}
		foreach(Vector2 size in new[]{new Vector2(640,360),new Vector2(900,600),new Vector2(1280,720)})
		{
			HudLayout hud=HudLayout.Calculate(size.X,size.Y);
			Check(hud.Region.Z>0 && hud.Objective.Z>0,"approved compact/desktop trackers remain available");
			Check(hud.Vitals==new Vector4(hud.Map.X-8-(hud.Compact ? 180 : 200),hud.Compact ? 8 : 12,hud.Compact ? 180 : 200,HudLayout.VitalsHeight),"approved vitals unchanged");
			Check(ActivityUiLogic.Calculate(hud,true).Panel.W==108,"approved work cards use the readable compact height on desktop too");
		}
		// Ember minimap: the wider forged ring moves vitals left and drops their run row (was 356/616/904, 80 high, desktop 212 wide).
		Check(HudLayout.Calculate(640,360).Vitals==new Vector4(267,8,180,56) && HudLayout.Calculate(640,360).Region==new Vector4(8,8,243,28),"compact vitals preserved with approved narrower region");
		Check(HudLayout.Calculate(900,600).Vitals==new Vector4(527,8,180,56) && HudLayout.Calculate(1280,720).Vitals==new Vector4(824,12,200,56),"approved medium/desktop exact vitals unchanged");
		foreach(Vector2 size in new[]{new Vector2(384,216),new Vector2(320,180)})
		{
			HudLayout hud=HudLayout.Calculate(size.X,size.Y);ChatLayout chat=ChatUiLogic.Layout(size.X,size.Y,false);
			Check(chat.Lines==3 && chat.Font==12,"minimum-size limitation must not silently shrink text or remove chat history");
			// The Ember vitals lost their run row (80 to 56 high), so the old vitals/chat collision may now clear; report it either way.
			bool collides=Overlap(hud.Vitals,chat.Panel) || Overlap(hud.Map,chat.Panel);
			Console.WriteLine($"{(collides ? "Unsupported" : "Clear")} tiny composition {size.X}x{size.Y}: chat top {chat.Panel.Y}, vitals bottom {hud.Vitals.Y+hud.Vitals.W}, map bottom {hud.Map.Y+hud.Map.W}; three-row history retained.");
		}
		foreach(Vector2 size in new[]{new Vector2(834,469),new Vector2(640,360)})
		{
			HudLayout hud=HudLayout.Calculate(size.X,size.Y);ChatLayout chat=ChatUiLogic.Layout(size.X,size.Y,false),more=ChatUiLogic.Layout(size.X,size.Y,true);
			Check(chat.Panel.Z<=MathF.Max(340,size.X*.42f),"compact normal chat leaves central combat readable");
			Check(chat.Lines==(hud.Small ? 3 : 7) && more.Lines==(hud.Small ? 6 : 12),"compact chat keeps normal/expanded history capacity");
			Vector4 center=new(size.X/2-32,140,64,MathF.Min(100,chat.Panel.Y-148));
			Check(!Overlap(chat.Panel,center),"normal compact chat clears measured center fighter reserve");
			ActivityLayout activity=ActivityUiLogic.Calculate(hud,true);
			Check(activity.Panel.Z<=300 && activity.Panel.W<=108 && !Overlap(activity.Panel,center),"compact activity clears center fighter reserve");
			Check(activity.Stop==default && activity.Title.W>=20 && activity.Detail.W>=36 && activity.Receipt.W>=16,"compact card retains readable copy and removes duplicate Stop");
			Vector4[] header={chat.Channel(0),chat.Channel(1),chat.Channel(2),chat.Channel(3),PartyPanelLayout.Calculate(hud,chat).Button,new(chat.Panel.X+chat.Panel.Z-108,chat.Panel.Y+4,52,24),new(chat.Panel.X+chat.Panel.Z-52,chat.Panel.Y+4,44,24)};
			for(int i=0;i<header.Length;i++)for(int j=0;j<i;j++)Check(!Overlap(header[i],header[j]),"compact chat header keeps every channel/social action separately clickable");
			Check(more.Panel.Z==hud.Bottom.Z,"expanded chat keeps its existing full reading width");
		}
		Console.WriteLine("Tiny HUD essential rectangles, collapsed trackers, warning clearance and approved-layout preservation passed.");
	}
}
