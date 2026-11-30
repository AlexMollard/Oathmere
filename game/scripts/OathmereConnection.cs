using System;
using System.Collections.Generic;
using System.Text.Json;
using AetherCore;

public sealed partial class OathmereClient
{
	public int RetryAttempts;
	public bool AutoReconnectPending;
	public float ReconnectIn;
	public string LastDisconnectReason="";
	private readonly ConnectionRecovery recovery=new();
	private void SyncRecovery()
	{
		RetryAttempts=recovery.Attempts;AutoReconnectPending=recovery.Pending;ReconnectIn=recovery.Remaining;
	}
	private void Join()
	{
		if(!worldReady) return;
		if(!VillageProtocol.TryNickname(Ui.GetTextBoxText(nameBox),out string name,out string error)) {Status=error;return;}
		pendingName=name;recovery.BeginManual();SyncRecovery();BeginConnectionAttempt();
	}
	private void BeginConnectionAttempt()
	{
		SocialDisconnected();
		ReleaseConnection();connection=new ServerConnection();ClearPlayers();Connected=helloSent=false;sequence=CommandSequence=0;
		commandNotice.Clear();connectAge=snapshotAge=0;presentationTime.Reset();recovery.BeginAttempt();
		joining=connection.Connect(Host,Port,targetAlias:"oathmere");Status=joining ? "Joining Willowmere..." : "Join failed: "+connection.LastError;
		Ui.ClearFocus();keyboardUiMode=false;
		if(!joining) LoseConnection(Status);
	}
	private void ReleaseConnection()
	{
		ServerConnection? previous=connection;connection=null;previous?.Disconnect();previous?.Dispose();
	}
	private void StopConnection(string reason)
	{
		SocialDisconnected();
		ReleaseConnection();joining=Connected=helloSent=false;Status=LastDisconnectReason=reason;commandNotice.Clear();ClearPlayers();slimeAlive=false;
		if(slime!=null) slime.Entity.SetActive(false);foreach(Resource resource in resources) resource.Available=false;
		marker.SetActive(false);Ui.ClearFocus();keyboardUiMode=false;
	}
	private void Leave(string reason)
	{
		recovery.Cancel();StopConnection(reason);SyncRecovery();
	}
	private void LoseConnection(string reason)
	{
		StopConnection(reason);recovery.Schedule();SyncRecovery();
		if(AutoReconnectPending) Status=reason+$" Retrying in {MathF.Ceiling(ReconnectIn):0}s.";
	}
	private void RejectConnection(string reason)
	{
		if(ConnectionRecovery.TemporaryRejection(reason)) LoseConnection(reason);else Leave(reason);
	}
	private void CancelConnectionRecovery() {recovery.Cancel();SyncRecovery();}
	private void PollNetwork(float deltaTime)
	{
		deltaTime=ConnectionRecovery.SafeElapsed(deltaTime);
		if(recovery.Pending)
		{
			bool ready=recovery.Advance(deltaTime);SyncRecovery();
			if(ready) BeginConnectionAttempt();
			else Status=LastDisconnectReason+$" Retrying in {MathF.Ceiling(ReconnectIn):0}s.";
			return;
		}
		if(connection==null || (!joining && !Connected)) return;
		ServerConnection polled=connection;receivedSnapshotThisPoll=false;polled.Poll();
		bool sentGreeting=false;
		if(polled.IsConnected && !helloSent)
		{
			helloSent=polled.Send("{\"v\":1,\"type\":\"hello\",\"name\":"+Quote(pendingName)+",\"resume\":"+Quote(credential)+"}");
			if(!helloSent) {LoseConnection("Could not send greeting: "+polled.LastError);return;}
			sentGreeting=true;connectAge=0;
		}
		for(int i=0;i<VillageProtocol.ReceiveBudgetPerPoll && polled.TryReceive(out string packet);i++)
		{
			bool previouslyConnected=Connected;
			try {Receive(packet);}
			catch(Exception error) when(error is JsonException or InvalidOperationException or FormatException or KeyNotFoundException or OverflowException)
			{
				Leave("Server sent an invalid message: "+error.Message);return;
			}
			// Rejection/loss disposed this transport. Never drain its queued stale states.
			if(!ReferenceEquals(connection,polled) || (!joining && !Connected)) return;
			if(!previouslyConnected && Connected) {recovery.Succeeded();connectAge=snapshotAge=0;SyncRecovery();}
		}
		float watchdogElapsed=recovery.WatchdogElapsed(deltaTime,receivedSnapshotThisPoll);
		if(Connected)
		{
			snapshotAge=VillageProtocol.SnapshotAgeAfterPoll(snapshotAge,watchdogElapsed,receivedSnapshotThisPoll);
			if(!polled.IsConnected || snapshotAge>12) LoseConnection("Connection lost. Your profile will reconnect automatically.");
		}
		else if(joining)
		{
			if(!sentGreeting) connectAge+=watchdogElapsed;
			if(!polled.IsConnected && polled.LastError.Length>0) LoseConnection("Join transport failed: "+polled.LastError);
			else if(connectAge>15) LoseConnection("Join timed out. Retrying the village connection.");
		}
	}
}
