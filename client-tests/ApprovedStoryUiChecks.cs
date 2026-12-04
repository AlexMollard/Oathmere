using System.Numerics;

static class ApprovedStoryUiChecks
{
	static void Check(bool value,string message){if(!value)throw new Exception("Approved story UI: "+message);}
	static bool Overlap(Vector4 a,Vector4 b)=>a.Z>0 && a.W>0 && b.Z>0 && b.W>0 && a.X<b.X+b.Z && b.X<a.X+a.Z && a.Y<b.Y+b.W && b.Y<a.Y+a.W;
	public static void Run()
	{
		float Measure(string text)=>text.Sum(c=>c=='W' ? 13f : c=='i' ? 3f : 7f);
		string longBody=string.Join(" ",Enumerable.Repeat("Wren asks you to bring copper ore and timber to the northern lodge.",28));
		foreach(Vector2 viewport in new[]{new Vector2(640,360),new Vector2(960,480),new Vector2(1280,720),new Vector2(1720,720)})
		{
			bool compact=HudLayout.Calculate(viewport.X,viewport.Y).Compact;float width=MathF.Min(520,viewport.X-24)-(compact ? 24 : 32),line=StoryPanelLayout.LineHeight(compact);
			var lines=ChatUiLogic.WrapMeasured(longBody,width,Measure);var dialogue=StoryPanelLayout.Dialogue(viewport.X,viewport.Y,2,1,2,lines.Count);
			Check(dialogue.Panel.X>=0 && dialogue.Panel.Y>=0 && dialogue.Panel.X+dialogue.Panel.Z<=viewport.X && dialogue.Panel.Y+dialogue.Panel.W<=viewport.Y,"long dialogue stays on screen");
			Vector4[] sections={dialogue.Title,dialogue.Role,dialogue.Story,dialogue.Body,dialogue.Previous,dialogue.Page,dialogue.Next,dialogue.Action,dialogue.About,dialogue.Close};
			for(int i=0;i<sections.Length;i++)for(int j=i+1;j<sections.Length;j++)Check(!Overlap(sections[i],sections[j]),"speaker, body, pager and actions never overlap");
			var pages=StoryPanelLayout.Pages(lines,(int)(dialogue.Body.W/line));Check(pages.Count>1,"long conversations paginate without reducing text size");
			Check(string.Join(" ",pages).Replace('\n',' ')==string.Join(" ",lines),"all measured conversation lines remain accessible");
			foreach(string row in lines)Check(Measure(row)<=width,"actual proportional widths fit the body");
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
