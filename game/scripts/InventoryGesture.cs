using System.Numerics;

// Input edges and authoritative source identity are supplied by the shared client.
public sealed class InventoryGesture
{
	public bool Active {get;private set;}
	public bool Dragging {get;private set;}
	public bool FromEquipment {get;private set;}
	public int Source {get;private set;}=-1;
	public string Item {get;private set;}="";
	private Vector2 origin;
	public void Begin(int source,string item,bool equipment,Vector2 pointer)
	{
		Active=item.Length>0;Dragging=false;Source=source;Item=item;FromEquipment=equipment;origin=pointer;
	}
	public void Move(Vector2 pointer,bool held,bool released)
	{
		if(Active && (held || released) && Vector2.DistanceSquared(origin,pointer)>=36) Dragging=true;
	}
	public bool SourceMatches(string authoritativeItem)=>Active && Item==authoritativeItem;
	public void Cancel() {Active=Dragging=FromEquipment=false;Source=-1;Item="";}
}
