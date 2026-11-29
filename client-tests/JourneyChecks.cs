using System;

public static class JourneyChecks
{
	public static void Run()
	{
		void Goal(int stage,int logs,int ore,int bars,bool blade,bool armed,string destination)
		{
			JourneyGoal goal=AdventureUiLogic.NextStep(stage,logs,ore,bars,blade,armed);
			if(goal.Destination!=destination || goal.Title.Length==0 || goal.Instruction.Length==0)throw new Exception("Wrong next step: "+goal);
		}
		Goal(0,4,0,0,false,false,"tree");Goal(0,5,0,0,false,false,"guide");
		Goal(1,0,0,0,true,false,"guide");Goal(1,0,0,2,false,false,"anvil");
		Goal(1,0,1,1,false,false,"ore");Goal(1,0,2,1,false,false,"tree");Goal(1,1,2,1,false,false,"furnace");
		Goal(2,0,0,0,true,false,"bag");Goal(2,0,0,0,false,false,"ore");Goal(2,0,0,0,true,true,"warden");
		Goal(3,0,0,0,true,true,"guide");Goal(4,2,0,0,true,true,"tree");Goal(4,3,1,0,true,true,"ore");Goal(4,3,2,0,true,true,"contract");
		Console.WriteLine("14 directed adventure goal checks passed.");
	}
}
