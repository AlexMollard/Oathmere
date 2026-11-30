public readonly record struct DisplayNameObservation(bool Changed,bool ReplaceDraft);
public sealed class DisplayNameState
{
	private int player;
	public string Name {get;private set;}="";
	public static string Preferred(string? saved)=>VillageProtocol.TryNickname(saved ?? "Traveller",out string name,out _) ? name : "Traveller";
	public DisplayNameObservation Observe(int id,string accepted,string draft,bool editing,bool submitted=false,bool applying=false)
	{
		bool first=id!=player || player==0;
		bool dirty=!first && draft!=Name && draft!=accepted;
		bool changed=first || accepted!=Name;player=id;Name=accepted;
		return new(changed,changed && !editing && !submitted && !applying && !dirty);
	}
	public void ResetConnection(){player=0;Name="";}
}
