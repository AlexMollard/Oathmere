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
			HudLayout hud=HudLayout.Calculate(viewport.X,viewport.Y);JournalPanelLayout journal=StoryPanelLayout.Journal(hud.Content,compact,3,3);
			Check(!Overlap(journal.Title,journal.Body) && !Overlap(journal.Body,journal.Previous) && !Overlap(journal.Body,journal.Reward) && !Overlap(journal.Reward,journal.Action),"journal content and action footer are separate");
			Check(journal.Action.Y+journal.Action.W<=hud.Content.Y+hud.Content.W+.001f,"journal footer stays in Detail content");
			Check(StoryPanelLayout.Pages(lines,journal.BodyRows).Count>1,"long journal descriptions have bounded accessible pages");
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
