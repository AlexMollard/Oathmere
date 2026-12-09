using System.Text;

// Read the same authored glyph advances as FontRegistry::ShapeText. This is a
// qualification-side reader, not a replacement runtime font service.
internal sealed class FontMetrics
{
	private readonly Dictionary<int,float> advances=new();
	private readonly float glyphBox;
	public FontMetrics(string path)
	{
		using FileStream stream=File.OpenRead(path);using BinaryReader reader=new(stream);
		if(stream.Length is <36 or >67108864 || reader.ReadUInt32()!=0x56434641 || reader.ReadUInt32()!=1)throw new InvalidDataException("Invalid fontcurves header");
		uint count=reader.ReadUInt32();if(count>65536 || stream.Length<36L+40L*count)throw new InvalidDataException("Invalid fontcurves glyph table");
		stream.Position=24;glyphBox=MathF.Max(0,reader.ReadSingle()+reader.ReadSingle());
		for(int i=0;i<count;i++)
		{
			stream.Position=36L+i*40;uint code=reader.ReadUInt32();stream.Position+=16;float advance=reader.ReadSingle();
			if(!float.IsFinite(advance) || advance<0 || !advances.TryAdd((int)code,advance))throw new InvalidDataException("Invalid glyph advance");
		}
	}
	// Tracking follows the engine's MeasureTextWidth: spacing after every glyph the font has.
	// An item icon token is the engine's inline image: a glyph-box square (ascent+descent). The engine caps
	// it by an explicit line height smaller than that box; no measured HUD label sets one that small.
	public float Width(string text,float font,float spacing=0)
	{
		float maximum=0,line=0;foreach(Rune rune in text.EnumerateRunes())
		{
			if(rune.Value=='\n'){maximum=Math.Max(maximum,line);line=0;}
			else if(rune.Value is >=0xF100 and <=0xF1FF)line+=glyphBox*font+spacing; // ItemIconText.First..Last; station-ui links this file alone
			else if(advances.TryGetValue(rune.Value,out float advance))line+=advance*font+spacing;
		}
		return Math.Max(maximum,line);
	}
}
