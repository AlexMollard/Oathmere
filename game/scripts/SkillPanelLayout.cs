using System;
using System.Numerics;

public readonly record struct SkillPanelLayout(Vector4 Content,float TileHeight,float Gap,int GuideRows,float GuideRowHeight)
{
	public static SkillPanelLayout Calculate(HudLayout hud) {Vector4 content=hud.Content;content.W=MathF.Max(0,content.W-12);return new(content,hud.Small ? 38 : hud.Compact ? 42 : 48,hud.Small ? 4 : 6,hud.Small ? 2 : hud.Compact ? 3 : 4,hud.Small ? 26 : hud.Compact ? 28 : 32);}
	public Vector4 Tile(int index) {float width=(Content.Z-Gap)/2;return new(Content.X+(index%2)*(width+Gap),Content.Y+(index/2)*(TileHeight+Gap),width,TileHeight);}
	public Vector4 Summary=>new(Content.X,Content.Y+2*TileHeight+Gap+5,Content.Z,GuideRows==2 ? 20 : 25);
	public Vector4 Guide(int index)=>new(Content.X,Summary.Y+Summary.W+3+index*GuideRowHeight,Content.Z,GuideRowHeight);
	public Vector4 Previous=>new(Content.X,Content.Y+Content.W-20,24,20);
	public Vector4 Next=>new(Content.X+Content.Z-24,Previous.Y,24,20);
	public Vector4 PageLabel=>new(Content.X+28,Previous.Y+3,Content.Z-56,15);
	public int PageCount=>(20+GuideRows-1)/GuideRows;
	public static int PageForLevel(int level,int rows)=>(Math.Clamp(level,1,20)-1)/rows;
	public static string UnlockText(SkillDefinition skill,int level)
	{
		string copy="";foreach(var unlock in skill.Unlocks) if(unlock.Level==level) copy+=(copy.Length>0 ? "; " : "")+unlock.Label;
		return "L"+level+"  "+(copy.Length==0 ? "No new unlock" : copy);
	}
}
