using System.Numerics;
using System.Text.Json;

public sealed partial class OathmereClient
{
	public void CheckAuthoredSceneryPrecedence()
	{
		static void Check(bool ok,string why){if(!ok)throw new Exception(why);}
		var directory=new DirectoryInfo(AppContext.BaseDirectory);
		while(directory!=null && !File.Exists(Path.Combine(directory.FullName,"game/assets/world/world.json")))directory=directory.Parent;
		if(directory==null)throw new Exception("Missing canonical world fixture");
		using var world=JsonDocument.Parse(File.ReadAllText(Path.Combine(directory.FullName,"game/assets/world/world.json")));
		ReadItemsAndScenery(world.RootElement);
		var lake=scenery.Where(prop=>prop.Id==401).ToArray();
		Check(lake.Length==1 && lake[0].BaseY==-.075f,"authored water selection replaces the raw navigation region");
		Check(scenery.Count==world.RootElement.GetProperty("scenery").GetArrayLength(),"authored houses and water regions are not duplicated");
		Vector3 origin=new(-22.6f,8,13),direction=-Vector3.UnitY;int selected=0;float nearest=float.PositiveInfinity;
		foreach(var prop in scenery.Where(prop=>prop.Id==401 || prop.Id==95000))
		{
			float y=prop.BaseY??0,top=prop.Kind=="water" ? y : y+MathF.Max(.02f,prop.Height);
			if(WorldInteractionMath.TryBounds(origin,direction,new(prop.Bounds.X,y,prop.Bounds.Y),new(prop.Bounds.Z,top,prop.Bounds.W),out float distance) && distance<nearest){nearest=distance;selected=prop.Id;}
		}
		Check(selected==95000,"actual loaded lily bounds win over the actual loaded water plane");
		var fallback=new OathmereClient();
		using var minimal=JsonDocument.Parse("{\"items\":[],\"buildings\":[{\"id\":301,\"name\":\"House\",\"minX\":0,\"maxX\":3,\"minZ\":0,\"maxZ\":3}],\"water\":[{\"id\":401,\"name\":\"Water\",\"minX\":4,\"maxX\":6,\"minZ\":0,\"maxZ\":3}]}");
		fallback.ReadItemsAndScenery(minimal.RootElement);
		Check(fallback.scenery.Count==2 && fallback.scenery.Any(prop=>prop.Kind=="building") && fallback.scenery.Any(prop=>prop.Kind=="water"),"worlds without authored scenery retain region fallback identities");
		Console.WriteLine("Actual scenery loading, authored-volume precedence and lily/water selection checks passed.");
	}
}
