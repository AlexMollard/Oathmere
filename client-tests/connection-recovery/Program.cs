using System.Text.Json;
using AetherCore;

new OathmereClient().CheckRecovery();
Console.WriteLine("Actual connection recovery, credential/name continuity, no replay, backoff, resume-watchdog and social cleanup ordering checks passed.");

public sealed partial class OathmereClient
{
	public void CheckRecovery()
	{
		static void Check(bool ok,string why) {if(!ok) throw new Exception(why);}
		const string welcome="{\"type\":\"welcome\",\"player\":1007,\"resume\":\"saved-profile-token\"}";
		void Hello(ServerConnection transport,string expectedName)
		{
			using var packet=JsonDocument.Parse(transport.Sent.Single());var root=packet.RootElement;
			Check(root.GetProperty("type").GetString()=="hello" && root.GetProperty("resume").GetString()=="saved-profile-token" && root.GetProperty("name").GetString()==expectedName,"automatic greeting retains exact credential and last joined nickname without command replay");
		}
		Join();ServerConnection original=connection!;original.IsConnected=true;PollNetwork(.01f);Hello(original,"Original name");original.Incoming.Enqueue(welcome);PollNetwork(.01f);
		Check(socialCleanupCount==1,"initial attempt clears previous social session exactly once");
		Check(Connected && PlayerId==1007,"initial handshake accepted");original.Send("{\"type\":\"move\"}");sequence=CommandSequence=12;Ui.Name="Edited but not joined";original.IsConnected=false;
		PollNetwork(.1f);int count=ServerConnection.Instances.Count;Check(AutoReconnectPending && ReconnectIn==1 && original.Disposed,"loss schedules first bounded retry and releases old slot");
		Check(socialCleanupCount==2,"transport loss performs exactly one social cleanup before retry scheduling");
		PollNetwork(.5f);Check(ServerConnection.Instances.Count==count,"backoff does not retry before due");PollNetwork(.5f);
		Check(ServerConnection.Instances.Count==count+1 && RetryAttempts==1 && CommandSequence==0,"transient loss creates exactly one fresh attempt without old sequence replay");
		Check(socialCleanupCount==3,"fresh retry clears social session exactly once");
		ServerConnection resumed=connection!;resumed.IsConnected=true;PollNetwork(.01f);Hello(resumed,"Original name");resumed.Incoming.Enqueue(welcome);PollNetwork(.01f);
		Check(Connected && PlayerId==1007 && RetryAttempts==1 && !AutoReconnectPending,"resumed welcome restores same identity and retains recovery observation");
		Check(socialCleanupCount==3,"successful resume does not clear the newly received social session");
		count=ServerConnection.Instances.Count;Leave("Manual disconnect");PollNetwork(25);Check(!Connected && !AutoReconnectPending && RetryAttempts==1 && ServerConnection.Instances.Count==count,"explicit disconnect stays disconnected beyond maximum retry delay");
		Check(socialCleanupCount==4,"explicit leave cleans social state once without later timer-driven cleanup");
		Ui.Name="Original name";Join();connection!.IsConnected=true;PollNetwork(.01f);ServerConnection rejected=connection;
		rejected.Incoming.Enqueue("{\"type\":\"error\",\"message\":\"Profile already connected\"}");rejected.Incoming.Enqueue("stale-invalid-old-packet");PollNetwork(.01f);
		Check(AutoReconnectPending && rejected.Incoming.Count==1,"temporary stale-session rejection retries and never drains disposed transport's old packets");PollNetwork(1);
		connection!.IsConnected=true;connection.Incoming.Enqueue("{\"type\":\"error\",\"message\":\"Unknown reconnect credential\"}");PollNetwork(.01f);count=ServerConnection.Instances.Count;PollNetwork(30);
		Check(!AutoReconnectPending && !Connected && ServerConnection.Instances.Count==count && credential=="saved-profile-token","invalid credential is permanent without silently discarding identity");
		for(int i=0;i<9;i++) ServerConnection.ConnectPlans.Enqueue(false);Join();
		foreach(int delay in new[]{1,2,4,8,16,20,20})
		{
			Check(AutoReconnectPending && ReconnectIn==delay,"capped exponential delay "+delay);count=ServerConnection.Instances.Count;PollNetwork(100);
			Check(ServerConnection.Instances.Count==count+1,"one retry per frame even after long suspended backlog");
		}
		Leave("Stop failed startup retries");ServerConnection.ConnectPlans.Clear();
		Join();connection!.LastError="Socket refused";PollNetwork(.01f);Check(AutoReconnectPending && LastDisconnectReason.Contains("Socket refused"),"terminal joining transport errors retry early");Leave("Reset");
		Join();connection!.IsConnected=true;connection.SendResult=false;PollNetwork(.01f);Check(AutoReconnectPending && connection==null,"failed greeting retries instead of stranding player");Leave("Reset");
		Join();PollNetwork(30);Check(joining && !AutoReconnectPending,"first suspended joining frame gets one grace");connection!.IsConnected=true;PollNetwork(30);
		Check(joining && helloSent && connectAge==0 && !AutoReconnectPending,"greeting first sent after wake receives a full welcome timeout");connection.Incoming.Enqueue(welcome);PollNetwork(.1f);
		Check(Connected,"delayed post-wake welcome succeeds without manual reconnect");snapshotAge=11;connection!.Incoming.Enqueue("{\"type\":\"state\"}");PollNetwork(20);
		Check(Connected && snapshotAge==0,"accepted snapshot wins over large elapsed watchdog time");PollNetwork(30);Check(Connected && snapshotAge==0,"connected wake gets one bounded snapshot grace");
		for(int i=0;i<5 && Connected;i++) PollNetwork(3);
		Check(AutoReconnectPending,"repeated large frames cannot keep genuinely dead snapshot watchdog alive forever");CancelConnectionRecovery();count=ServerConnection.Instances.Count;PollNetwork(100);
		Check(!AutoReconnectPending && ServerConnection.Instances.Count==count,"detach cancellation prevents later retries");
		Join();connection!.IsConnected=true;connection.Incoming.Enqueue("malformed packet");PollNetwork(.1f);count=ServerConnection.Instances.Count;PollNetwork(100);
		Check(!AutoReconnectPending && LastDisconnectReason.Contains("invalid message") && ServerConnection.Instances.Count==count,"protocol corruption permanently stops recovery");
		Check(ServerConnection.MaximumLive<=1,"all attempts dispose old SDK connection before allocating a replacement");
		Check(socialCleanupCount==35,"all exercised starts, failures and explicit leaves perform exactly the expected social cleanups");
		for(int start=0;start<RecoveryTrace.Events.Count;)
		{
			Check(RecoveryTrace.Events[start]=="social","social cleanup precedes every transport lifecycle transition");
			int end=RecoveryTrace.Events.IndexOf("social",start+1);if(end<0)end=RecoveryTrace.Events.Count;
			string[] events=RecoveryTrace.Events.GetRange(start+1,end-start-1).ToArray();
			if(events.FirstOrDefault()=="disconnect") {Check(events.Length>=2 && events[1]=="dispose","old transport disconnects and disposes after social cleanup");events=events.Skip(2).ToArray();}
			Check(events.SequenceEqual(new[]{"allocate","players"}) || events.SequenceEqual(new[]{"players"}),"social cleanup and old-slot release precede replacement allocation and player cleanup");
			start=end;
		}
	}
	private ServerConnection? connection;
	private bool worldReady=true,joining,Connected,helloSent,keyboardUiMode,receivedSnapshotThisPoll,slimeAlive;
	private string pendingName="Traveller",credential="saved-profile-token",Status="",Host="127.0.0.1";
	private int Port=27056,sequence,PlayerId,CommandSequence;
	private float connectAge,snapshotAge;
	private Entity nameBox,marker;
	private readonly List<Resource> resources=new();
	private Actor? slime;
	private sealed class Resource {public bool Available;}
	private sealed class Actor {public Entity Entity;}
	private readonly Notice commandNotice=new();private sealed class Notice {public void Clear(){}}
	private readonly Timeline presentationTime=new();private sealed class Timeline {public void Reset(){}}
	private int socialCleanupCount;
	// Record the cross-partial boundary; the production social reset itself is
	// deliberately not reproduced in this connection state-machine fixture.
	private void SocialDisconnected(){socialCleanupCount++;RecoveryTrace.Events.Add("social");}
	private void ClearPlayers()=>RecoveryTrace.Events.Add("players");
	private static string Quote(string text)=>JsonSerializer.Serialize(text);
	private void Receive(string packet)
	{
		using var doc=JsonDocument.Parse(packet);var root=doc.RootElement;
		if(root.GetProperty("type").GetString()=="welcome") {Connected=true;joining=false;receivedSnapshotThisPoll=true;PlayerId=root.GetProperty("player").GetInt32();credential=root.GetProperty("resume").GetString()!;}
		else if(root.GetProperty("type").GetString()=="error") RejectConnection(root.GetProperty("message").GetString()!);
		else if(root.GetProperty("type").GetString()=="state") receivedSnapshotThisPoll=true;
	}
}
public static class RecoveryTrace {public static readonly List<string> Events=new();}
public static class VillageProtocol
{
	public const int ReceiveBudgetPerPoll=64;
	public static bool TryNickname(string input,out string name,out string error) {name=input;error="";return true;}
	public static float SnapshotAgeAfterPoll(float age,float elapsed,bool received)=>received ? 0 : age+elapsed;
}
namespace AetherCore
{
	public struct Entity {public void SetActive(bool active){}}
	public static class Ui {public static string Name="Original name";public static string GetTextBoxText(Entity e)=>Name;public static void ClearFocus(){}}
	public sealed class ServerConnection : IDisposable
	{
		public static readonly List<ServerConnection> Instances=new();
		public static readonly Queue<bool> ConnectPlans=new();
		public static int Live,MaximumLive;
		public bool IsConnected;public string LastError="";public bool ConnectResult=true,SendResult=true,Disposed;
		public readonly List<string> Sent=new();public readonly Queue<string> Incoming=new();
		public ServerConnection(){RecoveryTrace.Events.Add("allocate");Instances.Add(this);if(ConnectPlans.TryDequeue(out bool result)) ConnectResult=result;MaximumLive=Math.Max(MaximumLive,++Live);}
		public bool Connect(string host,int port,string targetAlias="")=>ConnectResult;
		public void Poll(){}
		public bool Send(string packet) {Sent.Add(packet);return SendResult;}
		public bool TryReceive(out string packet)=>Incoming.TryDequeue(out packet!);
		public void Disconnect(){RecoveryTrace.Events.Add("disconnect");IsConnected=false;}
		public void Dispose(){RecoveryTrace.Events.Add("dispose");if(!Disposed) Live--;Disposed=true;IsConnected=false;}
	}
}
