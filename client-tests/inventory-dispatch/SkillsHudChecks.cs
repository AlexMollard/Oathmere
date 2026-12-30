using AetherCore;

public sealed partial class OathmereClient
{
	public void CheckSkillsHudInvalidation()
	{
		static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
		Connected=itemHudReady=true;HudWidth=1280;HudHeight=720;BuildSkillsHud();ReadShippedSkills();
		// Unique stub entities let this assert actual panel calls independently
		// of per-frame journal/input chrome, which intentionally keeps updating.
		for(int i=0;i<skillRows.Length;i++)skillRows[i]=new(Ui.NextId++);
		for(int i=0;i<skillGuideRows.Length;i++)skillGuideRows[i]=new(Ui.NextId++);
		skillDetailText=new(Ui.NextId++);skillHeadingText=new(Ui.NextId++);
		int TextCalls()=>skillRows.Sum(e=>Ui.TextWrites.GetValueOrDefault(e.Id))+skillGuideRows.Sum(e=>Ui.TextWrites.GetValueOrDefault(e.Id))+Ui.TextWrites.GetValueOrDefault(skillDetailText.Id);
		int LayoutCalls()=>skillRows.Sum(e=>Ui.PlaceWrites.GetValueOrDefault(e.Id))+Ui.PlaceWrites.GetValueOrDefault(skillDetailText.Id);
		void Unchanged(string message)
		{
			int text=TextCalls(),layout=LayoutCalls();for(int frame=0;frame<30;frame++)UpdateSkillsHud();
			Check(TextCalls()==text && LayoutCalls()==layout,message);
		}
		void Refresh(Action change,string message)
		{
			int text=TextCalls(),layout=LayoutCalls();change();UpdateSkillsHud();
			Check(TextCalls()>text && LayoutCalls()>layout,message);Unchanged(message+" then settles");
		}
		UpdateSkillsHud();Unchanged("stationary closed Skills performs no panel text/layout native calls");
		Refresh(()=>SkillsOpen=true,"opening Skills refreshes its widgets");
		Refresh(()=>skillXp[0]=50,"authoritative XP refreshes levels, progress and unlocks");
		Check(Ui.TextValues[skillRows[0].Id].Contains("2"),"new authoritative level is rendered");
		Refresh(()=>SelectedSkill="smithing","selecting another skill refreshes its details");
		Check(Ui.TextValues[skillHeadingText.Id]=="Smithing","selected skill heading updates");
		Refresh(()=>OpenSkillBand(1),"paging refreshes unlock rows");
		Refresh(()=>SkillPick=4,"picking an unlock tile refreshes the selected-level bar");
		Refresh(()=>{HudWidth=640;HudHeight=360;},"resizing refreshes compact layout and hit regions");
		Check(SkillGuideNextX>0 && SkillGuideNextY<360,"compact guide control remains in the real viewport");
		Refresh(()=>SkillsOpen=false,"closing Skills hides its widgets once");
		Check(!Entity.Visibility.GetValueOrDefault(skillRows[0].Id,true),"closed Skills rows are actually hidden");
		Refresh(()=>skillXp[2]=150,"XP changed while closed invalidates the next presentation");
		Refresh(()=>SkillsOpen=true,"reopening displays the newest cached authoritative state");
		Console.WriteLine("Actual Skills panel native-call suppression and mutation invalidation checks passed.");
	}
}
