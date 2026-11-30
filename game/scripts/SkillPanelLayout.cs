using System;
using System.Numerics;

public readonly record struct SkillPanelLayout(Vector4 Content,float TileHeight,float Gap,int GuideRows,float GuideRowHeight)
{
	public static SkillPanelLayout Calculate(HudLayout hud)
	{
		Vector4 content=hud.Content;float gap=hud.Compact ? 6 : 8,tile=hud.Compact ? 38 : 60,row=hud.Compact ? 40 : 52;
		float summary=hud.Compact ? 96 : 120;
		int rows=Math.Clamp((int)((content.W-(2*tile+gap)-summary-(hud.Compact ? 32 : 36))/row),1,4);
		return new(content,tile,gap,rows,row);
	}
	public Vector4 Tile(int index) {float width=(Content.Z-Gap)/2;return new(Content.X+(index%2)*(width+Gap),Content.Y+(index/2)*(TileHeight+Gap),width,TileHeight);}
	private bool Small=>TileHeight<40;
	public Vector4 Heading=>new(Content.X,Content.Y+2*TileHeight+Gap+8,Content.Z,Small ? 20 : 26);
	public Vector4 Experience=>new(Content.X,Heading.Y+Heading.W+4,Content.Z,Small ? 18 : 22);
	public Vector4 Summary=>new(Content.X,Experience.Y+Experience.W+6,Content.Z,Small ? 30 : 42);
	public Vector4 Guide(int index)=>new(Content.X,Summary.Y+Summary.W+4+index*GuideRowHeight,Content.Z,GuideRowHeight);
	public Vector4 GuideLevel(int index){Vector4 row=Guide(index);return new(row.X,row.Y+4,48,row.W-8);}
	public Vector4 GuideBody(int index){Vector4 row=Guide(index);return new(row.X+56,row.Y+4,row.Z-132,row.W-8);}
	public Vector4 GuideState(int index){Vector4 row=Guide(index);return new(row.X+row.Z-68,row.Y+4,68,row.W-8);}
	public Vector4 Previous=>new(Content.X,Content.Y+Content.W-(Small ? 22 : 26),26,Small ? 22 : 26);
	public Vector4 Next=>new(Content.X+Content.Z-26,Previous.Y,26,Previous.W);
	public Vector4 PageLabel=>new(Content.X+30,Previous.Y+2,Content.Z-60,Previous.W-4);
	public int PageCount=>(20+GuideRows-1)/GuideRows;
	public static int PageForLevel(int level,int rows)=>(Math.Clamp(level,1,20)-1)/rows;
	public static string UnlockText(SkillDefinition skill,int level)
	{
		string copy="";foreach(var unlock in skill.Unlocks) if(unlock.Level==level) copy+=(copy.Length>0 ? "; " : "")+unlock.Label;
		return "L"+level+"  "+(copy.Length==0 ? "Training / no added ability" : copy);
	}
	public static string NextBenefit(SkillDefinition skill,int level)
	{
		foreach(var unlock in skill.Unlocks)if(unlock.Level>level)return "Next: L"+unlock.Level+" / "+unlock.Label;
		return level==20 ? "Mastered / all abilities unlocked" : "Next: level 20 mastery";
	}
}
