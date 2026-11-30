using System;
using System.Numerics;

internal static class CombatFlowChecks
{
	public static void Run()
	{
		void Check(bool value,string label){if(!value)throw new Exception(label);}
		Check(AdventureUiLogic.NextStep(2,0,0,0,true,true,0,5).Destination=="bakery","An armed new adventurer is directed to buy the two required supplies before the mire");
		Check(AdventureUiLogic.NextStep(2,0,0,0,true,true,1,2).Destination=="bakery","One missing bread costs only the remaining two coins");
		Check(AdventureUiLogic.NextStep(2,0,0,0,true,true,0,3).Destination=="slime","Insufficient supply coins have an available earning route instead of a shopping dead end");
		Check(AdventureUiLogic.NextStep(2,0,0,0,true,true,2,0).Destination=="warden","Prepared adventurers can proceed without spare coins");
		Check(AdventureUiLogic.NextStep(2,0,0,0,true,false,0,0).Destination=="bag","Equipping a blade remains the first preparation step");
		Check(AdventureUiLogic.NextStep(3,0,0,0,true,true,0,0).Destination=="guide","After victory the reward destination does not revert to supply preparation");
		foreach(Vector2 size in new[]{new Vector2(1280,720),new Vector2(834,469),new Vector2(416,234)})
		{
			HudLayout hud=HudLayout.Calculate(size.X,size.Y);Vector4 preferred=hud.CombatTarget;
			var obstacles=new[]{hud.Region,hud.Objective,hud.Vitals,hud.Map,ChatUiLogic.Layout(size.X,size.Y,false).Panel,ActivityUiLogic.Calculate(hud,true).Panel};
			var placed=SocialLabelLayout.Place(new[]{new SocialLabelRequest(201,new(preferred.X+preferred.Z/2,preferred.Y+preferred.W/2),new(preferred.Z,preferred.W),default,0)},size,obstacles);
			Check(placed.Count==1,"Combat target remains readable alongside essential HUD at "+size);
			Check(placed[0].Bounds.Y+placed[0].Bounds.W<size.Y/2-24,"Target frame leaves the centre fighter and weapon visible at "+size);
		}
		Console.WriteLine("Combat preparation and recovery supply-flow checks passed.");
	}
}
