using System.Numerics;
using System.Text.Json;
using AetherCore;

public sealed partial class OathmereClient
{
	private sealed class Resource
	{
		public int Id,Remaining;
		public string Kind="tree",Visual="",VisualName="";
		public Vector3 Position;
		public Entity Entity;
		public bool Available=true,HasState,Depleted,OwnsVisual,CanopyHidden;
		public float PickHalfX,PickHalfZ,PickRadius,PickHeight,TrunkHeight,TrunkHalfX,TrunkHalfZ,GatherReach;
		public readonly List<HarvestPart> Leaves=new(),Trunks=new();
		public HarvestPart? StumpVisual;
		public readonly Queue<(int Tick,bool Available,int Remaining)> PendingStates=new();
	}
	private sealed class Actor {public Entity Entity;}
	private readonly SnapshotTimeline presentationTime=new();
	private readonly List<Resource> resources=new();
	private readonly Dictionary<int,Actor> actors=new();
	private bool Connected;
	private int PlayerId=1;
	private float CameraX,CameraY=110,CameraZ;
	private static string Text(JsonElement e,string key)=>e.GetProperty(key).GetString()!;
	private static void DestroyOwned(Entity e)=>e.Destroy();
	private static int checks;
	private static void Check(bool ok,string why){checks++;if(!ok)throw new Exception(why);}
	private Resource Bind(string json,Vector3 position)
	{
		using var doc=JsonDocument.Parse(json);var r=new Resource{Id=doc.RootElement.GetProperty("id").GetInt32(),Position=position};BindResourceVisual(r,doc.RootElement);resources.Add(r);return r;
	}
	public static void Main()
	{
		var client=new OathmereClient();Vector3 ground=new(10,100,20),position=new(10,104,20),scale=new(3,4,5),euler=new(5,90,8);
		Entity trunk=Scene.Add("Trunk_10",position,scale,euler),leaf=Scene.Add("Canopy_10",position,scale,euler);
		Resource tree=client.Bind("{\"id\":10,\"visual\":\"woodland\",\"harvestTree\":true,\"collisionRadius\":2,\"pickHalfX\":5,\"pickHalfZ\":6,\"pickRadius\":7,\"pickHeight\":8,\"pickTrunkHeight\":3}",ground);
		Check(Scene.Instantiations==0 && tree.Trunks.Count==1 && tree.Leaves.Count==1,"authored woodland binds without a duplicate prefab");
		Check(tree.Available && !tree.HasState && !tree.Depleted,"unknown far resource initially offers server-validated Chop");
		Check(tree.PickHalfX==5 && tree.PickHalfZ==6 && tree.PickRadius==7 && tree.PickHeight==8 && tree.TrunkHeight==3 && MathF.Abs(tree.GatherReach-2.37f)<.0001f,"metadata pick bounds and reach retained");
		ApplyResourceState(tree,false,0);
		Check(tree.Depleted && !MeshRenderer.GetVisible(leaf),"authoritative depletion hides leaves");
		Check(Vector3.Distance(trunk.Position,new(10,100.72f,20))<.0001f && trunk.Scale==scale*new Vector3(.45f,.18f,.45f),"stump scales around resource ground rather than global origin");
		int transforms=Scene.TransformWrites;ApplyResourceState(tree,false,0);Check(Scene.TransformWrites==transforms,"identical snapshots do not resend transform setters");
		client.UpdateCanopies();Check(!MeshRenderer.GetVisible(leaf),"disconnect never reveals depleted leaves");
		ApplyResourceState(tree,true,3);Check(trunk.Position==position && trunk.Scale==scale && trunk.EulerDegrees==euler && MeshRenderer.GetVisible(leaf),"regrowth restores exact authored transform and leaves");
		tree.Available=false;client.UpdateCanopies();Check(!tree.Depleted && trunk.Scale==scale,"connection availability is not depletion");
		Entity actor=Scene.Add("Player",ground,Vector3.One,Vector3.Zero);client.actors.Add(1,new(){Entity=actor});client.Connected=true;
		MeshRenderer.Reads=MeshRenderer.Writes=0;client.UpdateCanopies();Check(MeshRenderer.Reads==0 && !leaf.State.Visible && trunk.State.Visible,"view occlusion uses cached handles and leaves trunk visible");
		Check(client.WoodlandCanopyCount==1 && client.HiddenWoodlandCanopies==1 && client.VisibleTrunksUnderHiddenCanopies==1 && client.VisibleHiddenWoodlandCanopies==0,"logical debug counts derive from cached state");
		int visibility=MeshRenderer.Writes;client.UpdateCanopies();Check(MeshRenderer.Reads==0 && MeshRenderer.Writes==visibility,"stationary frame performs no renderer visibility reads or writes");
		ApplyResourceState(tree,false,0);client.Connected=false;client.UpdateCanopies();Check(!leaf.State.Visible && tree.Depleted,"cut canopy stays hidden after view reveal and disconnect");
		Entity oak=Scene.Add("VillageOak_20",ground,Vector3.One,Vector3.Zero),wood=Scene.Add("Trunk_wood",position,scale,euler),foliage=Scene.Add("Canopy_leaf",position,scale,euler),dark=Scene.Add("Canopy_leafdark",position,scale,euler,false);oak.State.Children.AddRange([wood,foliage,dark]);
		Resource village=client.Bind("{\"id\":20,\"visual\":\"village_oak\",\"entityName\":\"VillageOak_20\"}",ground);ApplyResourceState(village,false,0);Check(village.Trunks.Count==1 && village.Leaves.Count==2 && !foliage.State.Visible,"oak prefab children bind to one authoritative resource");
		Resource willow=client.Bind("{\"id\":30}",ground);Resource copper=new(){Id=31,Kind="ore",Position=ground};using(var doc=JsonDocument.Parse("{\"id\":31}"))client.BindResourceVisual(copper,doc.RootElement);
		Check(willow.Trunks.Count==2 && willow.Leaves.Count==3 && copper.Trunks.Count==3,"actual WillowTree and CopperRock prefab mesh children bind; empty roots are excluded");
		foreach(Resource owned in new[]{willow,copper})
		{
			var original=owned.Trunks.Select(part=>(part.Entity,part.Entity.Position,part.Entity.Scale,part.Entity.EulerDegrees)).ToArray();
			ApplyResourceState(owned,false,0);
			Check(owned.Entity.Position==ground && owned.Entity.Scale==Vector3.One,"depletion leaves the empty prefab root unchanged");
			foreach(var part in original)Check(part.Entity.Scale==part.Scale*new Vector3(.45f,.18f,.45f) && part.Entity.Position==ground,"depletion transforms actual world-space mesh children around elevated ground");
			ApplyResourceState(owned,true,3);
			foreach(var part in original)Check(part.Entity.Position==part.Position && part.Entity.Scale==part.Scale && part.Entity.EulerDegrees==part.EulerDegrees,"regrowth restores every owned mesh child's exact authored transform");
		}client.resources.Add(copper);
		Check(Scene.Instantiations==2 && willow.OwnsVisual && copper.OwnsVisual,"only legacy Willow/Copper resources instantiate owned visuals");
		client.ResetHarvestVisuals();Check(trunk.Position==position && trunk.Scale==scale && leaf.State.Visible && wood.Position==position && wood.Scale==scale && foliage.State.Visible && !dark.State.Visible,"detach restores exact authored static transforms and visibility");
		Check(Scene.Destroyed.SetEquals([willow.Entity.Id,copper.Entity.Id]) && !Scene.Destroyed.Contains(trunk.Id) && !Scene.Destroyed.Contains(oak.Id),"detach destroys only owned prefab roots");
		Entity nearTrunk=Scene.Add("Trunk_40",position,scale,euler),nearLeaf=Scene.Add("Canopy_40",position,scale,euler);
		Entity farTrunk=Scene.Add("Trunk_40_LOD1",position,scale,euler),farLeaf=Scene.Add("Canopy_40_LOD1",position,scale,euler);
		Resource lodTree=client.Bind("{\"id\":40,\"visual\":\"woodland\"}",ground);
		Check(lodTree.Trunks.Count==2 && lodTree.Leaves.Count==2,"all LOD representations share one harvest owner");
		ApplyResourceState(lodTree,false,0);
		Check(!nearLeaf.State.Visible && !farLeaf.State.Visible && nearTrunk.Position==farTrunk.Position && nearTrunk.Scale==farTrunk.Scale,"depletion hides every canopy and gives every LOD the same grounded stump");
		ApplyResourceState(lodTree,true,3);
		Check(new[]{nearTrunk,farTrunk}.All(p=>p.Position==position && p.Scale==scale && p.EulerDegrees==euler) && nearLeaf.State.Visible && farLeaf.State.Visible,"regrowth restores exact transforms in every LOD");
		client.Connected=true;client.UpdateCanopies();Check(!nearLeaf.State.Visible && !farLeaf.State.Visible,"foreground canopy clearing includes distant representations");
		client.ResetHarvestVisuals();Check(nearLeaf.State.Visible && farLeaf.State.Visible && farTrunk.Position==position,"detach restores every LOD representation");
		Scene.Add("Trunk_41",position,scale,euler);Scene.Add("Canopy_41",position,scale,euler);Scene.Add("Trunk_41_LOD1",position,scale,euler);
		bool incomplete=false;try{client.Bind("{\"id\":41,\"visual\":\"woodland\"}",ground);}catch(InvalidOperationException){incomplete=true;}Check(incomplete,"partial LOD bindings fail instead of leaving an uncuttable representation");
		bool missing=false;try{client.Bind("{\"id\":999,\"visual\":\"woodland\"}",Vector3.Zero);}catch(InvalidOperationException){missing=true;}Check(missing,"missing authored binding fails setup rather than duplicating scenery");
		Entity[] standing=new Entity[3],crowns=new Entity[3];
		for(int level=0;level<3;level++)
		{
			string suffix=level==0 ? "" : "_LOD"+level;
			standing[level]=Scene.Add("Trunk_50"+suffix,position,scale,euler,level!=1);
			crowns[level]=Scene.Add("Canopy_50"+suffix,position,scale,euler,level!=1);
		}
		Entity stump=Scene.Add("Stump_50",ground,new(.8f,.9f,.7f),euler,false);
		Resource branching=client.Bind("{\"id\":50,\"visual\":\"woodland\"}",ground);
		Check(branching.Trunks.Count==3 && branching.Leaves.Count==3,"all three complete LOD pairs share the authoritative harvest identity");
		Check(!stump.State.Visible,"authored real stump is hidden before authoritative depletion");
		int originalTransforms=Scene.TransformWrites;
		ApplyResourceState(branching,false,0);
		Check(standing.All(p=>!p.State.Visible) && crowns.All(p=>!p.State.Visible) && stump.State.Visible,"depletion replaces every standing LOD with the one real stump");
		Check(Scene.TransformWrites==originalTransforms && standing.All(p=>p.Position==position && p.Scale==scale),"real stumps never compress branching tree geometry");
		int originalVisibility=MeshRenderer.Writes;
		ApplyResourceState(branching,false,0);client.UpdateCanopies();
		Check(Scene.TransformWrites==originalTransforms && MeshRenderer.Writes==originalVisibility,"repeated depleted snapshots and foreground checks issue no setters");
		ApplyResourceState(branching,true,3);
		Check(!stump.State.Visible && standing[0].State.Visible && !standing[1].State.Visible && standing[2].State.Visible,"regrowth restores authored standing visibility and hides the real stump");
		Check(crowns.All(p=>!p.State.Visible),"regrowth respects foreground canopy hiding in all three LODs");
		actor.SetTransform(ground+new Vector3(50,0,0),Vector3.Zero,Vector3.One);client.UpdateCanopies();
		Check(crowns[0].State.Visible && !crowns[1].State.Visible && crowns[2].State.Visible,"view reveal restores only authored-visible crown representations");
		branching.Available=false;client.Connected=false;client.UpdateCanopies();
		Check(!branching.Depleted && !stump.State.Visible && standing[0].State.Visible,"connection availability never substitutes a stump without an authoritative snapshot");
		ApplyResourceState(branching,false,0);client.ResetHarvestVisuals();
		Check(!stump.State.Visible && standing[0].State.Visible && !standing[1].State.Visible && standing[2].State.Visible && crowns[0].State.Visible && !crowns[1].State.Visible && crowns[2].State.Visible,"detach restores every original standing/canopy/stump visibility bit");
		Check(stump.Position==ground && stump.Scale==new Vector3(.8f,.9f,.7f) && stump.EulerDegrees==euler,"real stump keeps its authored transform throughout lifecycle");
		Scene.Add("Trunk_60",position,scale,euler);Scene.Add("Canopy_60",position,scale,euler);
		Entity authoredStump=Scene.Add("Stump_60",ground,Vector3.One,Vector3.Zero,true);
		Resource originalStump=client.Bind("{\"id\":60,\"visual\":\"woodland\"}",ground);
		Check(!authoredStump.State.Visible,"binding suppresses an authored-visible stump during unknown/standing state");
		ApplyResourceState(originalStump,false,0);client.ResetHarvestVisuals();Check(authoredStump.State.Visible,"detach retains the exact authored stump state even when initially visible");
		for(int id=61;id<=63;id++)
		{
			Scene.Add("Trunk_"+id,position,scale,euler);Scene.Add("Canopy_"+id,position,scale,euler);
			if(id==61){Scene.Add("Trunk_61_LOD1",position,scale,euler);Scene.Add("Canopy_61_LOD1",position,scale,euler);Scene.Add("Canopy_61_LOD2",position,scale,euler);}
			if(id==62){Scene.Add("Trunk_62_LOD2",position,scale,euler);Scene.Add("Canopy_62_LOD2",position,scale,euler);}
			if(id==63)Scene.Add("Canopy_63_LOD1",position,scale,euler);
			bool rejected=false;try{client.Bind("{\"id\":"+id+",\"visual\":\"woodland\"}",ground);}catch(InvalidOperationException){rejected=true;}
			Check(rejected,"partial pairs or missing intermediate LOD cannot leave unmanaged standing geometry: "+id);
		}
		Resource timed=new(){Id=70,Kind="ore"};client.resources.Add(timed);
		Check(!client.presentationTime.Started,"a fresh connection's first snapshot is recognisable so it applies resource state immediately");
		client.presentationTime.Observe(103);
		Check(client.presentationTime.Started,"later snapshots queue resource state for playback");timed.PendingStates.Enqueue((102,false,0));client.UpdateCanopies();
		Check(!timed.HasState && timed.Available,"depletion waits for delayed playback to reach its snapshot tick");
		client.presentationTime.Observe(105);client.UpdateCanopies();
		Check(timed.HasState && timed.Depleted && !timed.Available && timed.PendingStates.Count==0,"depletion applies once playback reaches its tick");
		Console.WriteLine($"Harvest visual integration: {checks} checks passed.");
	}
}

namespace AetherCore
{
	public sealed class Node {public string Name="";public Vector3 Position,Scale,Euler;public bool Visible=true;public List<Entity> Children=new();}
	public readonly struct Entity(uint id)
	{
		public uint Id=>id;public bool IsValid=>id!=0;public Node State=>Scene.Nodes[id];public Vector3 Position=>State.Position;public Vector3 Scale=>State.Scale;public Vector3 EulerDegrees=>State.Euler;public string Name=>State.Name;public int ChildCount=>State.Children.Count;public Entity GetChild(int i)=>State.Children[i];
		public void SetTransform(Vector3 p,Vector3 e,Vector3 s){State.Position=p;State.Scale=s;State.Euler=e;Scene.TransformWrites++;}
		public void Destroy()=>Scene.Destroyed.Add(id);
	}
	public static class Scene
	{
		public static Dictionary<uint,Node> Nodes=new();public static HashSet<uint> Destroyed=new();public static int Instantiations,TransformWrites;
		public static Entity Add(string name,Vector3 p,Vector3 s,Vector3 e,bool visible=true){uint id=(uint)Nodes.Count+1;Nodes.Add(id,new(){Name=name,Position=p,Scale=s,Euler=e,Visible=visible});return new(id);}
		public static Entity Find(string name){foreach(var p in Nodes)if(p.Value.Name==name)return new(p.Key);return default;}
		public static Entity Instantiate(string name,Vector3 position)
		{
			Instantiations++;
			var directory=new DirectoryInfo(Directory.GetCurrentDirectory());
			while(directory!=null && !File.Exists(Path.Combine(directory.FullName,"game/assets/prefabs",name+".prefab.toml")))directory=directory.Parent;
			if(directory==null)throw new Exception("Missing real prefab fixture "+name);
			string text=File.ReadAllText(Path.Combine(directory.FullName,"game/assets/prefabs",name+".prefab.toml"));
			Entity root=Add(name,position,Vector3.One,Vector3.Zero);
			foreach(string block in text.Split("[[entities]]").Skip(2))
			{
				if(!block.Contains("[entities.mesh]") || !System.Text.RegularExpressions.Regex.IsMatch(block,@"(?m)^parent = 0\r?$"))throw new Exception("Prefab fixture hierarchy changed");
				var match=System.Text.RegularExpressions.Regex.Match(block,@"(?m)^name = '([^']+)'");
				if(!match.Success)throw new Exception("Missing prefab mesh name");
				root.State.Children.Add(Add(match.Groups[1].Value,position,Vector3.One,Vector3.Zero));
			}
			return root;
		}
	}
	public static class MeshRenderer
	{
		public static int Reads,Writes;public static bool GetVisible(Entity e){Reads++;return e.State.Visible;}public static void SetVisible(Entity e,bool v){Writes++;e.State.Visible=v;}
	}
}

public static class VillagePresentation
{
	public static bool IsLeaf(string name)=>name.StartsWith("WillowTree leaf",StringComparison.Ordinal);
	public static bool HideCanopy(Vector3 camera,Vector3 player,Vector3 tree,bool hidden=false)=>Vector3.Distance(player,tree)<(hidden?3.5f:3.2f);
}
