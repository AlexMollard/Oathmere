using System.Numerics;

static class SocialLabelChecks
{
	static void Check(bool value,string message){if(!value)throw new Exception("Social labels: "+message);}
	public static void Run()
	{
		var viewport=new Vector2(1280,720);
		var a=new SocialLabelRequest(7,new(500,350),new(210,25),new(270,54),1);
		var b=a with { Player=8 };
		var placed=SocialLabelLayout.Place(new[]{b,a},viewport,Array.Empty<Vector4>());
		Check(placed.Count==2 && placed[0].Player==7,"stable identity determines overlapping equal-priority groups, independent of dictionary order");
		Check(!Overlaps(placed[0].Bounds,placed[1].Bounds),"simultaneous nearby names and speech never overlap");
		foreach(var group in placed)
		{
			Check(Inside(group.Bounds,group.Name) && Inside(group.Bounds,group.Speech),"name and speech remain attributed inside one group");
			Check(!Overlaps(group.Name,group.Speech),"a speaker's speech never covers their own name");
			Vector2 center=new(group.Speech.X+group.Speech.Z/2,group.Speech.Y+group.Speech.W/2);
			Check(SocialLabelLayout.Hit(group.Speech,center) && !SocialLabelLayout.Hit(group.Speech,new(-1,-1)),"right click follows the displayed rectangle");
		}
		Check(placed[1].Bounds.Y<placed[0].Bounds.Y,"equal-distance collision moves above rather than covering the actor");
		var reordered=SocialLabelLayout.Place(new[]{a,b},viewport,Array.Empty<Vector4>());
		Check(placed.SequenceEqual(reordered),"stationary players do not swap labels when snapshot insertion order changes");
		var priority=SocialLabelLayout.Place(new[]{a,b with { Priority=0 }},viewport,Array.Empty<Vector4>());
		Check(priority[0].Player==8,"hovered speaker receives the closest placement");
		var blockers=new[]{new Vector4(0,0,320,125),new Vector4(450,0,190,360),new Vector4(0,260,345,100)};
		var compact=SocialLabelLayout.Place(new[]{a with { Anchor=new(380,200) },b with { Anchor=new(380,200) }},new(446,360),blockers);
		foreach(var group in compact)
		{
			Check(Inside(new(0,0,640,360),group.Bounds),"compact labels fit the viewport");
			foreach(var blocker in blockers)Check(!Overlaps(group.Bounds,blocker),"compact labels do not obscure HUD controls");
		}
		Check(compact.Count==2 && compact.Count(group=>group.Speech.W>0)==1,"crowded view keeps both names while excess speech stays in chat");
		var hidden=SocialLabelLayout.Place(new[]{a with { Anchor=new(-1,-1) },b with { Anchor=new(float.NaN,100) }},viewport,Array.Empty<Vector4>());
		Check(hidden.Count==0,"behind-camera and nonfinite anchors cannot pin labels to an edge");
		var edge=SocialLabelLayout.Place(new[]{a with { Anchor=new(5,350) }},viewport,Array.Empty<Vector4>());
		Check(edge.Count==1 && edge[0].Bounds.X>=4,"visible edge speaker is clamped without clipping their words");
		var crowded=Enumerable.Range(1,100).Select(id=>a with { Player=id }).ToArray();
		Check(SocialLabelLayout.Place(crowded,viewport,Array.Empty<Vector4>()).Count<=16,"busy MMO scenes have a bounded label budget");
		Check(SocialLabelLayout.TextHeight(new string('W',48),270,13)>=54,"wide speech reserves its wrapped text height");
		var partyButton=new Vector4(8,160,114,24);
		var nearParty=SocialLabelLayout.Place(new[]{a with { Anchor=new(110,172),SpeechSize=default }},viewport,new[]{new Vector4(8,8,128,146),partyButton});
		Check(nearParty.Count==1 && !Overlaps(nearParty[0].Name,partyButton),"normal-size Party toggle stays readable and clickable beneath the minimap");
		foreach(Vector2 bad in new[]{new Vector2(-1,-1),new Vector2(float.NaN,100),new Vector2(100,float.PositiveInfinity),new Vector2(1300,100)})
			Check(SocialLabelLayout.Place(new[]{a with { Anchor=bad }},viewport,Array.Empty<Vector4>()).Count==0,"invisible or invalid projections never become edge labels");
		string fontPath=Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../engine/AetherCore/resources/fonts/Roboto-Regular.fontcurves"));
		byte[] fontBytes=File.ReadAllBytes(fontPath);uint glyphs=BitConverter.ToUInt32(fontBytes,8);
		Check(BitConverter.ToSingle(fontBytes,32)*16<=21,"pinned font line spacing fits the conservative name bound");
		for(int i=0;i<glyphs;i++)Check(BitConverter.ToSingle(fontBytes,36+i*40+20)<=1,"pinned font glyph advance fits the conservative wrapping model");
		Console.WriteLine("Social name/speech placement, attribution, HUD exclusion, stable priority and screen-hit checks passed.");
	}
	static bool Overlaps(Vector4 a,Vector4 b)=>a.X<b.X+b.Z && a.X+a.Z>b.X && a.Y<b.Y+b.W && a.Y+a.W>b.Y;
	static bool Inside(Vector4 outer,Vector4 inner)=>inner.X>=outer.X && inner.Y>=outer.Y && inner.X+inner.Z<=outer.X+outer.Z+.001f && inner.Y+inner.W<=outer.Y+outer.W+.001f;
}
