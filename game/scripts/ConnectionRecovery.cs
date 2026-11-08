using System;

public sealed class ConnectionRecovery
{
	public bool Enabled {get;private set;}
	public bool Pending {get;private set;}
	public int Attempts {get;private set;}
	public float Remaining {get;private set;}
	private int failures;
	private bool resumeGraceUsed;
	public void BeginManual() {Enabled=true;Pending=false;Attempts=failures=0;Remaining=0;resumeGraceUsed=false;}
	public void BeginAttempt() {resumeGraceUsed=false;}
	public void Schedule()
	{
		if(!Enabled || Pending) return;
		Remaining=failures>=5 ? 20 : 1<<failures;failures=Math.Min(6,failures+1);Pending=true;
	}
	public bool Advance(float elapsed)
	{
		if(!Enabled || !Pending) return false;
		Remaining=MathF.Max(0,Remaining-SafeElapsed(elapsed));if(Remaining>0) return false;
		Pending=false;Attempts++;return true;
	}
	public void Succeeded() {Pending=false;Remaining=0;failures=0;resumeGraceUsed=false;}
	public void Cancel() {Enabled=Pending=false;Remaining=0;resumeGraceUsed=false;}
	public float WatchdogElapsed(float elapsed,bool receivedSnapshot)
	{
		if(receivedSnapshot) {resumeGraceUsed=false;return 0;}
		elapsed=SafeElapsed(elapsed);
		if(elapsed>2 && !resumeGraceUsed) {resumeGraceUsed=true;return 0;}
		return elapsed;
	}
	public static float SafeElapsed(float elapsed)=>float.IsFinite(elapsed) ? MathF.Max(0,elapsed) : 0;
	public static bool TemporaryRejection(string reason)=>reason.Equals("Profile already connected",StringComparison.OrdinalIgnoreCase) || reason.Equals("Profile already connected.",StringComparison.OrdinalIgnoreCase);
}
