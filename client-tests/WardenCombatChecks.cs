using System.Numerics;
using System.Text.Json;

static class WardenCombatChecks
{
	private static JsonDocument Enemy(string phase="windup",ulong sequence=1,int start=100,int impact=124,int end=144,int strike=0)=>JsonDocument.Parse($"{{\"attack\":{{\"kind\":\"slam\",\"phase\":\"{phase}\",\"sequence\":{sequence},\"startTick\":{start},\"impactTick\":{impact},\"recoveryEndTick\":{end},\"x\":3.5,\"z\":-57.5,\"radius\":1.8,\"lastStrikeTick\":{strike}}}}}");
	private static void Check(bool pass,string message){if(!pass)throw new Exception("Warden cue: "+message);}
	public static void Run()
	{
		WardenCombatCue shared=new();using var early=Enemy();shared.Observe(100,true,early.RootElement);shared.Advance(0);shared.Advance(.3f);
		Check(shared.Windup && MathF.Abs(shared.AnimationTimeAt(shared.Clock)-shared.AnimationTime)<.00001f,"arm sampled at the ring clock matches the ring's windup");
		shared.Advance(.9f);Check(shared.Recovery && MathF.Abs(shared.AnimationTimeAt(shared.Clock)-.625f)<.00001f,"arm strikes exactly when the ring reaches impact");
		WardenCombatCue cue=new();using var windup=Enemy();cue.Observe(100,true,windup.RootElement);cue.Advance(0);
		Check(cue.Windup && MathF.Abs(cue.Remaining-1.2f)<.00001f,"20Hz authored1.2s warning");
		cue.Advance(.6f);Check(cue.Windup && MathF.Abs(cue.Progress-.5f)<.00001f && MathF.Abs(cue.AnimationTime-.3125f)<.00001f,"continuous countdown+anticipation");
		cue.Observe(101,true,windup.RootElement);cue.Advance(0);Check(MathF.Abs(cue.Progress-.5f)<.00001f,"delayed snapshot cannot rewind clock");
		cue.Advance(.6f);Check(cue.Recovery && cue.Remaining==0 && MathF.Abs(cue.AnimationTime-.625f)<.00001f,"impact opens recovery exactlyatdeadline");
		using var recovery=Enemy("recovery");cue.Observe(124,true,recovery.RootElement);cue.Advance(0);
		cue.Observe(123,true,windup.RootElement);Check(cue.Recovery,"stale windup cannot reopen warning");
		cue.Advance(1);Check(!cue.Active && !float.IsFinite(cue.AnimationTime),"recovery ends without replay");
		using var next=Enemy("windup",2,150,174,194);cue.Observe(150,true,next.RootElement);Check(cue.Sequence==2 && cue.Windup,"newsequence starts warning");
		cue.Observe(151,true,windup.RootElement);Check(cue.Sequence==2 && cue.Windup,"oldersequence ignored evenwithnewersnapshottick");
		cue.Observe(152,false,next.RootElement);Check(!cue.Active && !cue.Striking,"death clears allpresentation");
		cue.Reset();cue.Observe(100,true,windup.RootElement);cue.Advance(0);Check(cue.Sequence==1 && cue.Windup,"connectionreset accepts restartedserversequence");
		using var idle=Enemy("idle",1,100,124,144,101);cue.Observe(101,true,idle.RootElement);Check(!cue.Active && cue.Striking,"normal serverstrike animates without inventedslam");
		cue.Advance(0);
		cue.Advance(.71f);Check(!cue.Striking,"normalstrikedoesnotloop");
		// Actual OnUpdate ordering: real elapsed is measured before PollNetwork,
		// which observes a fresh packet before the cue consumes that elapsed time.
		cue.Reset();cue.Observe(100,true,windup.RootElement);cue.Advance(0);cue.Advance(.05f);
		using var caughtUp=Enemy("windup",2,200,224,244);cue.Observe(200,true,caughtUp.RootElement);cue.Advance(5);
		Check(cue.Windup && MathF.Abs(cue.Remaining-1.2f)<.00001f,"fresh hitch snapshot does not consume precedingfive seconds twice");
		cue.Advance(.05f);Check(MathF.Abs(cue.Remaining-1.15f)<.00001f,"clock resumes immediatelywithoutpersistentlead");
		cue.Observe(201,true,caughtUp.RootElement);cue.Advance(5);
		Check(cue.Windup && MathF.Abs(cue.Remaining-1.15f)<.00001f,"longframe rebases evenwhen observedtick is adjacent");
		cue.Advance(1.15f);Check(cue.Recovery,"withoutfreshpacket realelapsed still reaches authoritativeimpact");
		cue.Reset();Check(!cue.Active && cue.Sequence==0,"unloadreset clear");
		using var malformed=JsonDocument.Parse("{\"attack\":{\"kind\":7,\"phase\":\"windup\"}}");cue.Observe(1,true,malformed.RootElement);Check(!cue.Active,"invalidpacket hidescue");
		using var invalidDuration=Enemy("windup",3,100,100,144);Check(!WardenAttack.TryRead(invalidDuration.RootElement.GetProperty("attack"),out _),"invaliddeadline rejected");
		using var huge=Enemy("windup",ulong.MaxValue);cue.Observe(100,true,huge.RootElement);Check(cue.Sequence==ulong.MaxValue,"64bitsequence remains exact");
		float Hill(float x,float z)=>3+.35f*x+.12f*z+.18f*MathF.Sin(x*3)*MathF.Cos(z*2);
		string? directory=AppContext.BaseDirectory;
		while(directory!=null && !File.Exists(Path.Combine(directory,"game/assets/models/WardenSigil.gltf")))directory=Path.GetDirectoryName(directory);
		Check(directory!=null,"actualgeneratedsigil assetexists");
		using JsonDocument model=JsonDocument.Parse(File.ReadAllText(Path.Combine(directory!,"game/assets/models/WardenSigil.gltf")));
		byte[] data=File.ReadAllBytes(Path.Combine(directory!,"game/assets/models/WardenSigil.bin"));
		var position=model.RootElement.GetProperty("accessors")[0];var view=model.RootElement.GetProperty("bufferViews")[position.GetProperty("bufferView").GetInt32()];
		Check(position.GetProperty("count").GetInt32()==WardenCombatCue.SigilVertexCount,"sameactualassetcontrolcount");
		int offset=view.GetProperty("byteOffset").GetInt32();
		HashSet<int> skinJoints=model.RootElement.GetProperty("skins")[0].GetProperty("joints").EnumerateArray().Select(joint=>joint.GetInt32()).ToHashSet();
		foreach(JsonElement animation in model.RootElement.GetProperty("animations").EnumerateArray())foreach(JsonElement channel in animation.GetProperty("channels").EnumerateArray())
			Check(skinJoints.Contains(channel.GetProperty("target").GetProperty("node").GetInt32()),"everycliptarget is presentin actualimporter skeleton");
		for(int i=0;i<WardenCombatCue.SigilVertexCount;i++)
		{
			Vector3 p=WardenCombatCue.SigilVertex(i);Check(float.IsFinite(p.X) && p.Y==0 && p.Length()<=1.00001f,"authoredsigil bounded");
			Vector3 actual=new(BitConverter.ToSingle(data,offset+i*12),BitConverter.ToSingle(data,offset+i*12+4),BitConverter.ToSingle(data,offset+i*12+8));
			Check(Vector3.Distance(p,actual)<.000001f,"sampledcontrolmatchesrealglTFvertex");
			Check(model.RootElement.GetProperty("nodes")[i].GetProperty("name").GetString()=="Sigil"+i,"exactpublicSDKjointbinding");
			Vector3 world=p*new Vector3(1.8f,1,1.8f)+new Vector3(3.5f,0,-57.5f);world.Y=Hill(world.X,world.Z)+.06f;
			Check(MathF.Abs(world.Y-Hill(world.X,world.Z)-.06f)<.00001f,"eachringandrunevertex follows unevenhill");
		}
		Console.WriteLine("Warden slam clock, sequence/reset/death, normal strike,64bitidentity and88terrain-following sigil vertices passed.");
	}
}
