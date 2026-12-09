using System.Numerics;

static class ApprovedStoryUiChecks
{
	static void Check(bool value,string message){if(!value)throw new Exception("Approved story UI: "+message);}
	static bool Overlap(Vector4 a,Vector4 b)=>a.Z>0 && a.W>0 && b.Z>0 && b.W>0 && a.X<b.X+b.Z && b.X<a.X+a.Z && a.Y<b.Y+b.W && b.Y<a.Y+a.W;
	public static void Run()
	{
		float Measure(string text)=>text.Sum(c=>c=='W' ? 13f : c=='i' ? 3f : 7f);
		string longBody=string.Join(" ",Enumerable.Repeat("Wren asks you to bring copper ore and timber to the northern lodge.",28));
		float hintWidth=Measure(StoryPanelLayout.DialogueHint),escWidth=Measure(StoryPanelLayout.DialogueLeave);
		foreach(Vector2 viewport in new[]{new Vector2(640,360),new Vector2(853.3333f,480),new Vector2(960,480),new Vector2(1024,768),new Vector2(1280,720),new Vector2(1720,720),new Vector2(426.6667f,240)})
		{
			HudLayout layoutHud=HudLayout.Calculate(viewport.X,viewport.Y);bool compact=layoutHud.Compact;float width=StoryPanelLayout.DialogueInner(viewport.X,viewport.Y),line=StoryPanelLayout.LineHeight(compact);
			DialogueType type=StoryPanelLayout.DialogueText(viewport.X,viewport.Y);bool covers=StoryPanelLayout.DialogueCoversHud(viewport.X,viewport.Y);
			Check(covers==layoutHud.Tiny,"only the tiny tier hides the HUD behind the conversation");
			// Every widget the visible HUD keeps beside the slab: tracker, chat line, vitals, minimap, status, XP pill, target frame and the dock
			List<Vector4> widgets=new(StoryPanelLayout.DialogueObstacles(viewport.X,viewport.Y));
			if(layoutHud.HasRibbon){widgets.Add(layoutHud.Sidebar);widgets.Add(layoutHud.Ribbon);}
			else{for(int tab=0;tab<4;tab++)widgets.Add(layoutHud.Tab(tab));widgets.Add(layoutHud.SessionToggle);widgets.Add(layoutHud.Control(3));}
			var lines=ChatUiLogic.WrapMeasured(longBody,width,Measure);
			// Every header combination, the small tier's one-row cap included, keeps the slab on screen with nothing overlapping
			foreach(int headerRows in new[]{1,2})foreach(int storyRows in new[]{0,1,2})
			{
				var dialogue=StoryPanelLayout.Dialogue(viewport.X,viewport.Y,headerRows,headerRows,storyRows,lines.Count,hintWidth,escWidth);
				Check(dialogue.Panel.X>=0 && dialogue.Panel.Y>=0 && dialogue.Panel.X+dialogue.Panel.Z<=viewport.X && dialogue.Panel.Y+dialogue.Panel.W<=viewport.Y && dialogue.Frame.Y>=0,"long dialogue stays on screen");
				Check(dialogue.Panel.Y+dialogue.Panel.W==viewport.Y-type.Margin && dialogue.Panel.X==type.Margin && dialogue.CoversHud==covers,"the slab is anchored bottom-left at the tier's margin");
				if(!covers)foreach(Vector4 widget in widgets)Check(!Overlap(dialogue.Panel,widget) && !Overlap(dialogue.Frame,widget),"the slab and its portrait never cover a visible HUD widget at "+viewport);
				Vector4[] sections={dialogue.Frame,dialogue.Title,dialogue.Role,dialogue.Story,dialogue.Body,dialogue.Previous,dialogue.Page,dialogue.Next,dialogue.Divider,dialogue.Action,dialogue.About,dialogue.Close,dialogue.Hint,dialogue.Footer};
				for(int i=0;i<sections.Length;i++)
				{
					// The portrait frame rises over the slab's top edge, as the mockup's; everything else stays inside
					Vector4 s=sections[i];float top=i==0 ? dialogue.Panel.Y-type.Lift : dialogue.Panel.Y;
					Check(s.Z<=0 || s.W<=0 || s.X>=dialogue.Panel.X && s.Y>=top && s.X+s.Z<=dialogue.Panel.X+dialogue.Panel.Z+.01f && s.Y+s.W<=dialogue.Panel.Y+dialogue.Panel.W+.01f,"dialogue sections stay inside the slab");
					for(int j=i+1;j<sections.Length;j++)Check(!Overlap(sections[i],sections[j]),"portrait, speaker, body, pager, divider, rows and hints never overlap at "+viewport+" ("+i+","+j+")");
				}
				Check(dialogue.Portrait.X>dialogue.Frame.X && dialogue.Portrait.X+dialogue.Portrait.Z<dialogue.Frame.X+dialogue.Frame.Z && dialogue.Portrait.Z==type.Inner,"the portrait image sits inside its octagonal frame");
				Check(dialogue.Paged && dialogue.Body.W==dialogue.BodyRows*type.BodyLine && dialogue.BodyRows>=1,"long conversations reserve the pager and a whole number of speech lines");
				Check(dialogue.Action.Y==dialogue.About.Y && dialogue.Close.X==dialogue.Action.X && dialogue.Close.Y>dialogue.Action.Y && dialogue.Action.W==type.RowHeight,"the game's three actions fill the two-column response grid in order");
				Check(dialogue.Footer.X+dialogue.Footer.Z<=dialogue.Body.X+dialogue.Body.Z+.01f && (dialogue.Hint.Z<=0 || dialogue.Hint.X==dialogue.Body.X),"the reply hint is on the left and Esc to leave on the right");
				var pages=StoryPanelLayout.Pages(lines,dialogue.BodyRows);Check(pages.Count>1,"long conversations paginate without reducing text size");
				Check(string.Join(" ",pages).Replace('\n',' ')==string.Join(" ",lines),"all measured conversation lines remain accessible");
				var brief=StoryPanelLayout.Dialogue(viewport.X,viewport.Y,1,1,storyRows,2,hintWidth,escWidth);
				Check(!brief.Paged && brief.BodyRows==2 && brief.Footer.W==type.FooterLine && brief.Panel.W<=dialogue.Panel.W && brief.Previous.Z==0,"a short reply has no pager row and no taller slab");
				Check(brief.Hint.Z>=hintWidth || hintWidth+escWidth+StoryPanelLayout.DialoguePagerGap>width,"without pages the reply hint shows whenever the column has room for both hints");
			}
			Check(type.HeaderRows==(viewport.Y<400 ? 1 : 2) && (compact || type.BodySize==19 && type.BodyLine==28 && type.NameSize==18 && type.RoleSize==12 && type.RowHeight==42 && type.Badge==24),"desktop keeps the mockup's type; the small tiers cap header rows");
			foreach(string row in lines)Check(Measure(row)<=width,"actual proportional widths fit the body");
			// The journal keeps its own approved viewports; the extra sizes above exercise the dialogue beside the visible HUD
			if(viewport.X is 853.3333f or 1024 or 426.6667f)continue;
			HudLayout hud=HudLayout.Calculate(viewport.X,viewport.Y);JournalBoardLayout board=JournalBoardLayout.Calculate(hud);
			Check(board.Detail.X>=0 && board.Detail.Y>=0 && board.Detail.X+board.Detail.Z<=viewport.X+.01f && board.Detail.Y+board.Detail.W<=viewport.Y+.01f,"journal detail stays on screen");
			if(!board.Inline)Check(board.List.X>=board.Detail.X+board.Detail.Z && board.List.X+board.List.Z<=viewport.X+.01f && board.List.Y>=0 && !Overlap(board.Detail,board.List),"journal list sits beside the detail without overlap");
			if(!board.Inline && !hud.Compact && !hud.Tiny)Check(board.List.Y>=hud.Status.Y+hud.Status.W,"journal list starts below the status line");
			SkillPanelLayout skillBoard=SkillPanelLayout.Calculate(hud);
			if(!skillBoard.Inline && !hud.Compact && !hud.Tiny)Check(skillBoard.List.Y>=hud.Status.Y+hud.Status.W,"skills list starts below the status line");
			foreach(bool rich in new[]{true,false})
			{
				JournalFlow flow=board.Flow(rich,rich,rich,rich ? 2 : 0,line);Vector4 box=board.Box;
				Vector4[] parts={board.Icon,board.Title,board.Giver,board.Track,flow.Card,flow.Body,flow.Previous,flow.Page,flow.Next,flow.Rewards};
				for(int i=0;i<parts.Length;i++)
				{
					Check(parts[i].Z<=0 || parts[i].X>=box.X-.01f && parts[i].X+parts[i].Z<=box.X+box.Z+.01f && parts[i].Y>=box.Y-.01f && parts[i].Y+parts[i].W<=box.Y+box.W+.01f,"journal sections stay inside the detail board");
					for(int j=i+1;j<parts.Length;j++)Check(!Overlap(parts[i],parts[j]),"journal sections never overlap");
				}
				Check(!Overlap(flow.Quote,flow.Body) && !Overlap(flow.Quote,flow.Card) && (!rich || flow.Action.Y+flow.Action.W<=flow.Card.Y+flow.Card.W),"journal quote, body and card action are separate");
				Check(flow.PageRows>=1 && StoryPanelLayout.Pages(lines,flow.PageRows).Count>1,"long journal descriptions have bounded accessible pages");
				JournalFlow quoted=board.Flow(rich,rich,rich,4,line,lines.Count);var (quoteRect,bodyRect)=board.Split(quoted,Math.Min(4,quoted.PageRows),Math.Max(0,quoted.PageRows-4),line);
				Check(quoteRect.Y+quoteRect.W<=quoted.Previous.Y+.01f && bodyRect.Y+bodyRect.W<=quoted.Previous.Y+.01f,"a long quote and the story text page together above the pager");
				Check(Math.Abs(flow.Body.W-flow.BodyRows*line)<.001f,"journal body is a whole number of lines");
			}
			JournalFlow whole=board.Flow(true,true,true,2,line,1),paged=board.Flow(true,true,true,2,line);
			Check(whole.BodyRows>=paged.BodyRows && whole.Body.Y+whole.Body.W<=whole.Rewards.Y+.001f,"short journal text takes the pager's rows and still ends above the rewards");
			for(int s=0;s<4;s++)for(int t=0;t<4;t++)if(s!=t)Check(!Overlap(board.Step(s,4),board.Step(t,4)),"step sockets never overlap");
			if(!board.Inline)
			{
				for(int r=0;r<4;r++){Check(board.Row(r).Y+board.Row(r).W<=board.FooterRule.Y,"story rows end above the footer");if(r>0)Check(!Overlap(board.Row(r-1),board.Row(r)),"story rows never overlap");}
			}
		}
		// The tiny HUD (640x360 at display scale 1.5) still fits the worst header, a paged speech line and the rows
		foreach(Vector2 tiny in new[]{new Vector2(426.6667f,240)})
		{
			var worst=StoryPanelLayout.Dialogue(tiny.X,tiny.Y,3,3,3,40,hintWidth,escWidth);
			Check(worst.Panel.Y>=0 && worst.Panel.X>=0 && worst.Panel.X+worst.Panel.Z<=tiny.X && worst.BodyRows>=1 && worst.Paged,"tiny dialogue fits with a pager and at least one speech line");
		}
		// The mockup's desktop geometry: 932 slab 18 from the bottom-left, 150 portrait lifted 48 over the 18 padding, 722 speech
		var desk=StoryPanelLayout.Dialogue(1280,720,1,1,0,2,hintWidth,escWidth);
		Check(desk.Panel.X==18 && desk.Panel.Z==932 && desk.Body.X==18+18+150+20 && desk.Body.Z==722 && desk.Frame.Z==150 && desk.Frame.Y==desk.Panel.Y+18-48 && desk.Frame.X==36,"desktop slab is the mockup's 932 with its 150 portrait column and 722 speech");
		Check(desk.Title.Z==150 && desk.Title.Y==desk.Frame.Y+150+8 && desk.ChatLine==new Vector4(18,236,300,28),"name sits centred under the portrait and the chat line under the tracker, as the mockup");
		Check(desk.Panel.X+desk.Panel.Z<HudLayout.Calculate(1280,720).Sidebar.X,"the slab stops short of the docked bag");
		Vector4 octagon=HudTheme.OctagonFill(desk.Frame);Vector2 centre=new(desk.Frame.X+desk.Frame.Z/2,desk.Frame.Y+desk.Frame.W/2);
		Check(MathF.Abs(octagon.Z/2*MathF.Cos(MathF.PI/8)-desk.Frame.Z/2)<.001f && MathF.Abs(octagon.X+octagon.Z/2-centre.X)<.001f && MathF.Abs(octagon.Y+octagon.W/2-centre.Y)<.001f,"the portrait octagon's flats meet its box edges about the same centre");
		Check(DialogueUiLogic.Reply(true,false,false,false)==DialogueUiLogic.Action && DialogueUiLogic.Reply(false,true,false,false)==DialogueUiLogic.About && DialogueUiLogic.Reply(false,false,true,false)==DialogueUiLogic.Goodbye,"1, 2 and 3 answer action, About and Goodbye");
		Check(DialogueUiLogic.Reply(true,true,true,true)==DialogueUiLogic.None && DialogueUiLogic.Reply(false,false,false,false)==DialogueUiLogic.None,"typing keeps its digits and no key is no reply");
		// The portrait camera stands in front of the resident's face and looks back at its head and shoulders
		foreach(float facing in new[]{0f,90f,-135f,200f})
		{
			Vector3 feet=new(12,3,-7);var pose=DialoguePortraitMath.Pose(feet,facing);
			Vector3 face=new(MathF.Sin(facing*MathF.PI/180),0,MathF.Cos(facing*MathF.PI/180)),head=feet+Vector3.UnitY*DialoguePortraitMath.Centre;
			Check(Vector3.Distance(pose.Position,head+face*DialoguePortraitMath.Distance)<1e-4f && Vector3.Distance(PerspectiveCameraMath.Forward(pose.Yaw,0),-face)<1e-4f,"the portrait camera faces the resident's front at "+facing);
		}
		float half=DialoguePortraitMath.Distance*MathF.Tan(DialoguePortraitMath.Fov*MathF.PI/360);
		Check(MathF.Abs(DialoguePortraitMath.Centre+half-1.87f)<.01f && DialoguePortraitMath.Centre-half<1.3f && DialoguePortraitMath.TextureSize>=140*1.5f,"the view spans the 1.75 m rig's crown to its shoulders and the texture covers the 1080p octagon");
		Check(StoryPanelLayout.DialogueRole("quartermaster")=="QUARTERMASTER" && StoryPanelLayout.DialogueRole("")=="RESIDENT" && StoryPanelLayout.DialogueRole("forgeronne d'été")=="Forgeronne d'été","role is upper-cased only when it is pure ASCII");
		string title="WWWW narrow iiiiiii title";Check(Measure(StoryPanelLayout.Heading(title,85,Measure))<=85,"objective heading uses real proportional advances");
		Check(StoryPanelLayout.Heading(title,8,Measure)=="","undersized heading never draws an overflowing ellipsis");
		var objectiveRows=ChatUiLogic.WrapMeasured(longBody,180,Measure);
		string preview=StoryPanelLayout.Preview(objectiveRows,2,180,Measure);
		Check(preview.Split('\n').Length==2 && preview.EndsWith("...",StringComparison.Ordinal),"objective preview exposes more detail in Journal without a third row");
		foreach(string row in preview.Split('\n'))Check(Measure(row)<=180,"objective last-row ellipsis also fits actual measured width");
		Check(StoryPanelLayout.Preview(new[]{"Bring 3 / 5 logs."},2,180,Measure)=="Bring 3 / 5 logs.","complete objective progress is not needlessly abbreviated");
		Console.WriteLine("Approved measured story panels: objective width, long dialogue/journal pages, compact actions and section spacing passed.");
	}
}
