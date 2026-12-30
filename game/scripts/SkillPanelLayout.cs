using System;
using System.Numerics;

// RsSkills: a SKILLS list panel beside a detail panel (level ring, bands, next-unlock spotlight, level grid, selected level).
// All sizes are the mockup's CSS pixels times K; the skin draws its 4 unit outline inward, so each panel is its mockup box plus 4.
// Where both panels cannot fit at K>=MinK (small and tiny HUDs), the list folds into a strip of skill tiles inside the detail panel.
public readonly record struct SkillPanelLayout(Vector4 Detail,Vector4 List,float K,bool Inline,bool Spotlight)
{
	public const float DetailWidth=440,DetailHeight=620,ListWidth=248,ListHeight=472,PanelGap=8,MinK=.7f,MinFont=9;
	public const int Levels=SkillUiLogic.MaxLevel,BandLevels=10,Bands=Levels/BandLevels,MaxTiles=28;
	// Gathering, Artisan, Combat & support, by index into SkillUiLogic.Ids.
	public static readonly (string Title,int[] Skills)[] Groups={("GATHERING",new[]{SkillUiLogic.Woodcutting,SkillUiLogic.Mining,SkillUiLogic.Fishing}),("ARTISAN",new[]{SkillUiLogic.Cooking,SkillUiLogic.Smithing,SkillUiLogic.Leatherworking,SkillUiLogic.Fletching,SkillUiLogic.Firemaking}),("COMBAT & SUPPORT",new[]{SkillUiLogic.Combat})};
	public static int GroupOf(int skill)=>Array.FindIndex(Groups,g=>Array.IndexOf(g.Skills,skill)>=0);

	// Outline 4+4, padding 14+14, hero 86, bands 68, spotlight 70, selected 64, 10 unit gaps; the grid takes the rest.
	private static float Natural(bool inline,bool spotlight,float tileRows)=>8+28+86+10+68+10+(spotlight ? 70+10 : 0)+(inline ? 46+10 : 0)+12+tileRows*44.125f+(tileRows-1)*5+10+64;
	public static SkillPanelLayout Calculate(HudLayout hud)
	{
		bool ribbon=hud.HasRibbon;
		// Desktop follows the mockup's anchors: list 74 from the right, panels 18 above the bottom, plus the 4 unit outline.
		float bottom=hud.Height-(ribbon ? 14 : 8),right=hud.Width-(ribbon ? 70 : 8),room=bottom-8;
		float k=MathF.Min(1,MathF.Min(MathF.Min(room/Natural(false,true,2),(hud.Height-4-hud.DockedTop)/ListHeight),(right-8-PanelGap)/(DetailWidth+ListWidth)));
		// The mockup's 18 unit anchor sits a few units too high under the status line, so the boards drop just far enough to clear it.
		bottom=MathF.Max(bottom,MathF.Min(hud.Height-4,hud.DockedTop+ListHeight*k));
		if(k>=MinK)
		{
			float listHeight=MathF.Min(ListHeight*k,room),detailHeight=k<1 ? Natural(false,true,2)*k : MathF.Min(DetailHeight,room);
			Vector4 list=new(right-ListWidth*k,bottom-listHeight,ListWidth*k,listHeight);
			return new(new(list.X-PanelGap-DetailWidth*k,bottom-detailHeight,DetailWidth*k,detailHeight),list,k,false,true);
		}
		// One centred panel: the strip replaces the list, and the spotlight stays only while it leaves text at MinK or more.
		float width=MathF.Min(DetailWidth,hud.Width-16),height=hud.Height-16;
		bool spotlight=height/Natural(true,true,1)>=MinK;
		k=MathF.Min(1,height/Natural(true,spotlight,1));
		float h=Natural(true,spotlight,1)*k;
		return new(new((hud.Width-width)/2,(hud.Height-h)/2,width,h),default,k,true,spotlight);
	}
	public float Font(float size)=>MathF.Max(MinFont,MathF.Round(size*K*2)/2);
	private float U(float value)=>value*K;
	private static Vector4 Shrink(Vector4 r,float a)=>new(r.X+a,r.Y+a,r.Z-2*a,r.W-2*a);

	// Detail panel
	public Vector4 Box=>Shrink(Detail,4);
	private float X0=>Box.X+U(16);
	private float W0=>Box.Z-U(32);
	private float Top=>Box.Y+U(14);
	public Vector4 Strip=>Inline ? new(X0,Top,W0,U(46)) : default;
	public Vector4 Hero=>new(X0,Inline ? Strip.Y+Strip.W+U(10) : Top,W0,U(86));
	public Vector4 Ring=>new(Hero.X,Hero.Y,U(86),U(86));
	public Vector4 RingDisc=>Shrink(Ring,U(8));
	public Vector4 RingPicture=>new(Ring.X+U(14),Ring.Y+U(8),U(58),U(58));
	public Vector4 RingLevel=>new(Ring.X+Ring.Z/2-U(19),Ring.Y+U(60),U(38),U(24));
	public Vector4 Close=>new(X0+W0-U(30),Hero.Y,U(30),U(30));
	public Vector4 Name=>new(Ring.X+Ring.Z+U(14),Hero.Y+U(12),MathF.Max(0,Close.X-U(14)-(Ring.X+Ring.Z+U(14))),U(30));
	public Vector4 Chips=>new(Name.X,Hero.Y+U(48),Name.Z,U(26));
	public Vector4 BandStrip=>new(X0,Hero.Y+Hero.W+U(10),W0,U(68));
	public Vector4 Band(int index)
	{
		float width=(BandStrip.Z-U(12)-U(3)*(Bands-1))/Bands;
		return new(BandStrip.X+U(6)+index*(width+U(3)),BandStrip.Y+U(6),width,U(56));
	}
	public Vector4 BandCount(int index){Vector4 b=Band(index);return new(b.X,b.Y+U(10),b.Z,U(15));}
	public Vector4 BandTrack(int index){Vector4 b=Band(index);return new(b.X+U(3),b.Y+U(30),b.Z-U(6),U(6));}
	public Vector4 BandLabel(int index){Vector4 b=Band(index);return new(b.X,b.Y+U(38),b.Z,U(14));}
	public Vector4 Spot=>Spotlight ? new(X0,BandStrip.Y+BandStrip.W+U(10),W0,U(70)) : default;
	public Vector4 SpotWell=>new(Spot.X+U(9),Spot.Y+U(9),U(52),U(52));
	public Vector4 SpotDiamond=>new(Spot.X+U(73),Spot.Y+U(17),U(26),U(26));
	public Vector4 SpotName(float toGoWidth)=>new(Spot.X+U(107),Spot.Y+U(19),MathF.Max(0,SpotTrack(toGoWidth).Z-U(34)),U(22));
	public Vector4 SpotTrack(float toGoWidth)=>new(Spot.X+U(73),Spot.Y+U(47),MathF.Max(0,Spot.Z-U(73)-U(25)-toGoWidth),U(6));
	public Vector4 SpotToGo(float toGoWidth)=>new(Spot.X+Spot.Z-U(13)-toGoWidth,Spot.Y+U(26),toGoWidth,U(18));
	public Vector4 Selected=>new(X0,Box.Y+Box.W-U(14)-U(64),W0,U(64));
	public Vector4 Grid {get {float top=(Spotlight ? Spot.Y+Spot.W : BandStrip.Y+BandStrip.W)+U(10);return new(X0,top,W0,MathF.Max(0,Selected.Y-U(10)-top));}}
	// The largest tiles that show every unlock of the band at once; past ten columns the rest go behind a "more" tile.
	public (int Columns,int Capacity,float Tile) Guide(int count)
	{
		for(int columns=Inline ? BandLevels : 6;;columns++)
		{
			float tile=MathF.Min((Grid.Z-U(12)-U(5)*(columns-1))/columns,Grid.W-U(12));int rows=Math.Max(1,(int)((Grid.W-U(7))/(tile+U(5))));
			if(columns*rows>=count || columns>=BandLevels)return (columns,Math.Min(MaxTiles,columns*rows),tile);
		}
	}
	public Vector4 Tile(int index,int count){var (columns,_,tile)=Guide(count);return new(Grid.X+U(6)+(index%columns)*(tile+U(5)),Grid.Y+U(6)+(index/columns)*(tile+U(5)),tile,tile);}
	public static Vector4 TilePicture(Vector4 t)=>Shrink(t,MathF.Round(t.Z*.1f));
	public Vector4 TileLock(Vector4 t)=>new(t.X+t.Z-U(15),t.Y+U(4),U(11),U(11));
	public Vector4 TileBadge(Vector4 t,float textWidth){float w=textWidth+U(6);return new(t.X+t.Z-U(3)-w,t.Y+t.W-U(3)-U(14),w,U(14));}
	public Vector4 SelectedWell=>new(Selected.X+U(6),Selected.Y+(Selected.W-U(40))/2,U(40),U(40));
	public Vector4 SelectedName(float pillWidth)=>new(Selected.X+U(56),Selected.Y+U(12),MathF.Max(0,SelectedPill(pillWidth).X-U(10)-(Selected.X+U(56))),U(21));
	public Vector4 SelectedSubGlyph=>new(Selected.X+U(56),Selected.Y+U(35),U(12),U(12));
	public Vector4 SelectedSub(float pillWidth)=>new(Selected.X+U(74),Selected.Y+U(32),MathF.Max(0,SelectedName(pillWidth).Z-U(18)),U(17));
	public Vector4 SelectedPill(float textWidth)=>new(Selected.X+Selected.Z-U(10)-(textWidth+U(20)),Selected.Y+U(19),textWidth+U(20),U(26));

	// List panel (or the strip in its place)
	public Vector4 ListBox=>Shrink(List,4);
	public Vector4 TitleRow=>new(ListBox.X+U(12),ListBox.Y+U(12),ListBox.Z-U(24),U(24));
	public Vector4 ListClose=>new(TitleRow.X+TitleRow.Z-U(24),TitleRow.Y,U(24),U(24));
	public Vector4 Title(float textWidth)
	{
		float end=ListClose.X-U(8),width=MathF.Min(MathF.Max(0,textWidth),MathF.Max(0,end-TitleRow.X));
		return new(TitleRow.X+(end-TitleRow.X-width)/2,TitleRow.Y,width,TitleRow.W);
	}
	public Vector4 LeftRule(float textWidth){Vector4 t=Title(textWidth);return new(TitleRow.X,TitleRow.Y+TitleRow.W/2,MathF.Max(0,t.X-U(8)-TitleRow.X),1);}
	public Vector4 RightRule(float textWidth){Vector4 t=Title(textWidth);float start=t.X+t.Z+U(8);return new(start,TitleRow.Y+TitleRow.W/2,MathF.Max(0,ListClose.X-U(8)-start),1);}
	private float ListTileWidth=>(TitleRow.Z-U(8))/3;
	private float GroupTop(int group)
	{
		float y=TitleRow.Y+TitleRow.W+U(8);
		for(int g=0;g<group;g++){int rows=(Groups[g].Skills.Length+2)/3;y+=U(17)+rows*U(46)+(rows-1)*U(4)+U(6);}
		return y;
	}
	public Vector4 GroupHeading(int group)=>Inline ? default : new(TitleRow.X+U(2),GroupTop(group),TitleRow.Z-U(2),U(13));
	public Vector4 GroupGlyph(int group){Vector4 h=GroupHeading(group);return new(h.X,h.Y+U(.5f),U(12),U(12));}
	public Vector4 GroupTitle(int group){Vector4 h=GroupHeading(group);return new(h.X+U(18),h.Y,h.Z-U(18),h.W);}
	public Vector4 SkillTile(int skill)
	{
		if(Inline){float w=(Strip.Z-U(4)*(SkillUiLogic.Count-1))/SkillUiLogic.Count;return new(Strip.X+skill*(w+U(4)),Strip.Y,w,Strip.W);}
		int group=GroupOf(skill),slot=Array.IndexOf(Groups[group].Skills,skill);
		return new(TitleRow.X+(slot%3)*(ListTileWidth+U(4)),GroupTop(group)+U(17)+(slot/3)*U(50),ListTileWidth,U(46));
	}
	public Vector4 SkillPicture(int skill){Vector4 t=SkillTile(skill);float size=MathF.Min(U(36),t.Z*(Inline ? .42f : .56f));return new(t.X+U(2),t.Y+U(2)+(U(36)-size)/2,size,size);}
	public Vector4 SkillLevel(int skill){Vector4 t=SkillTile(skill),p=SkillPicture(skill);float x=p.X+p.Z;return new(x,t.Y+U(8),t.X+t.Z-U(Inline ? 2 : 5)-x,U(20));}
	public Vector4 SkillTrack(int skill){Vector4 t=SkillTile(skill);return new(t.X+U(6),t.Y+t.W-U(8),t.Z-U(12),U(3));}
	public Vector4 SkillReady(int skill){Vector4 t=SkillTile(skill);return new(t.X+t.Z-U(12),t.Y+t.W-U(16),U(6),U(6));}
	public Vector4 FooterRule=>Inline ? default : new(TitleRow.X,ListBox.Y+ListBox.W-U(12)-U(27),TitleRow.Z,1);
	public Vector4 FooterStar=>new(TitleRow.X,FooterRule.Y+U(11),U(14),U(14));
	public Vector4 FooterTotal=>new(TitleRow.X+U(19),FooterRule.Y+U(9),TitleRow.Z/2-U(19),U(18));
	public Vector4 FooterCombat(float textWidth)=>new(TitleRow.X+TitleRow.Z-textWidth,FooterRule.Y+U(9),textWidth,U(18));
	public Vector4 FooterCombatGlyph(float textWidth)=>new(TitleRow.X+TitleRow.Z-textWidth-U(19),FooterRule.Y+U(11),U(14),U(14));

	// The level bands are the guide's pages, ten levels each.
	public int PageCount=>Bands;
	public static int PageForLevel(int level,int rows)=>(Math.Clamp(level,1,Levels)-1)/rows;
	public bool Contains(Vector2 point)=>In(Detail,point) || !Inline && In(List,point);
	private static bool In(Vector4 r,Vector2 p)=>p.X>=r.X && p.Y>=r.Y && p.X<r.X+r.Z && p.Y<r.Y+r.W;
	public static string LevelLabel(SkillDefinition skill,int level)
	{
		string copy="";foreach(var unlock in skill.Unlocks) if(unlock.Level==level) copy+=(copy.Length>0 ? ", " : "")+unlock.Label;
		return copy;
	}
	public static string NextBenefit(SkillDefinition skill,int level)
	{
		foreach(var unlock in skill.Unlocks)if(unlock.Level>level)return "Next: L"+unlock.Level+" / "+unlock.Label;
		return level==SkillUiLogic.MaxLevel ? "Mastered" : $"Next: level {SkillUiLogic.MaxLevel} mastery";
	}
}
