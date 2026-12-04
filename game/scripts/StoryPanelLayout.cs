using System;
using System.Collections.Generic;
using System.Numerics;

// What the story column under the objective card holds, top to bottom: card, intro quote, body, pager, then the reward block.
public readonly record struct JournalFlow(Vector4 Card,Vector4 Quote,Vector4 Body,int BodyRows,Vector4 Previous,Vector4 Page,Vector4 Next,Vector4 Action,float ChipY,Vector4 Rewards,int PageRows);

// RsJournal: a story detail panel (432x560) beside a JOURNAL list panel (240x464). All sizes are the mockup's CSS pixels times K;
// the skin draws its 4 unit outline inward, so each panel is its mockup box plus 4 (as SkillPanelLayout does).
// Where both cannot fit at K>=MinK, one centred detail panel remains and the arrows pick the story.
public readonly record struct JournalBoardLayout(Vector4 Detail,Vector4 List,float K,bool Inline)
{
	public const float DetailWidth=440,DetailHeight=568,ListWidth=248,ListHeight=472,PanelGap=8,MinK=.7f,InlineMinK=.55f,MinFont=9;
	public const int MaxSteps=8,MaxChips=3,MaxRewards=3,MaxRows=9,MaxPips=8;
	public static JournalBoardLayout Calculate(HudLayout hud)
	{
		bool ribbon=hud.HasRibbon;
		float bottom=hud.Height-(ribbon ? 14 : 8),right=hud.Width-(ribbon ? 70 : 8),room=bottom-8;
		float k=MathF.Min(1,MathF.Min(MathF.Min(room/DetailHeight,(hud.Height-4-hud.DockedTop)/ListHeight),(right-8-PanelGap)/(DetailWidth+ListWidth)));
		// Same drop as the skills boards: just far enough below the status line.
		bottom=MathF.Max(bottom,MathF.Min(hud.Height-4,hud.DockedTop+ListHeight*k));
		if(k>=MinK)
		{
			Vector4 list=new(right-ListWidth*k,bottom-ListHeight*k,ListWidth*k,ListHeight*k);
			return new(new(list.X-PanelGap-DetailWidth*k,bottom-DetailHeight*k,DetailWidth*k,DetailHeight*k),list,k,false);
		}
		k=MathF.Max(InlineMinK,MathF.Min(1,MathF.Min((hud.Height-16)/DetailHeight,(hud.Width-16)/DetailWidth)));
		float width=MathF.Min(DetailWidth*k,hud.Width-16),height=MathF.Min(DetailHeight*k,hud.Height-16);
		return new(new((hud.Width-width)/2,(hud.Height-height)/2,width,height),default,k,true);
	}
	public float Font(float size)=>MathF.Max(MinFont,MathF.Round(size*K*2)/2);
	private float U(float value)=>value*K;
	private static Vector4 Shrink(Vector4 r,float a)=>new(r.X+a,r.Y+a,r.Z-2*a,r.W-2*a);
	private static bool In(Vector4 r,Vector2 p)=>p.X>=r.X && p.Y>=r.Y && p.X<r.X+r.Z && p.Y<r.Y+r.W;
	public bool Contains(Vector2 point)=>In(Detail,point) || !Inline && In(List,point);

	// Detail panel
	public Vector4 Box=>Shrink(Detail,4);
	private float X0=>Box.X+U(16);
	private float W0=>Box.Z-U(32);
	private float Top=>Box.Y+U(16);
	public Vector4 Icon=>new(X0,Top,U(56),U(56));
	public Vector4 Close=>new(X0+W0-U(28),Top,U(28),U(28));
	// The story arrows sit on the giver row, so the title keeps the whole width beside the close button.
	public Vector4 Next=>new(X0+W0-U(24),Top+U(46),U(24),U(24));
	public Vector4 Count=>new(Next.X-U(34),Top+U(46),U(34),U(24));
	public Vector4 Previous=>new(Count.X-U(24),Top+U(46),U(24),U(24));
	private float TextX=>X0+U(68);
	private float TextWidth=>MathF.Max(0,Close.X-U(8)-TextX);
	public Vector4 TagGlyph=>new(TextX,Top+U(1),U(12),U(12));
	public Vector4 Tag=>new(TextX+U(18),Top,MathF.Max(0,TextWidth-U(18)),U(14));
	public Vector4 Title=>new(TextX,Top+U(16),TextWidth,U(28));
	public Vector4 Giver=>new(TextX,Top+U(48),MathF.Max(0,Previous.X-U(8)-TextX),U(20));
	public Vector4 Track=>new(X0,Top+U(80),W0,U(87));
	private float StepWidth(int count)=>(Track.Z-U(16))/Math.Max(1,count);
	public Vector4 Step(int index,int count)=>new(Track.X+U(8)+index*StepWidth(count)+(StepWidth(count)-U(48))/2,Track.Y+U(10),U(48),U(48));
	public Vector4 StepLink(int index,int count){Vector4 s=Step(index,count);return new(s.X+s.Z,s.Y+U(23),MathF.Max(0,StepWidth(count)-s.Z),U(2));}
	public Vector4 StepCheck(int index,int count){Vector4 s=Step(index,count);return new(s.X+s.Z-U(14),s.Y+s.W-U(14),U(18),U(18));}
	public Vector4 StepLabel(int index,int count)=>new(Track.X+U(8)+index*StepWidth(count),Track.Y+U(64),StepWidth(count),U(13));
	public static float ChipWidth(float haveWidth,float needWidth,bool done)=>4+28+4+haveWidth+4+needWidth+(done ? 20 : 10);
	// The pager row is reserved only when the text needs more than one page (lineCount over what fits without it).
	public JournalFlow Flow(bool chips,bool action,bool rewards,int quoteRows,float line,int lineCount=int.MaxValue)
	{
		float cardHeight=U(12+20+(chips ? 46 : 0)+(action ? 44 : 0)+12);
		Vector4 card=new(X0,Track.Y+Track.W+U(12),W0,cardHeight);
		float rewardsHeight=rewards ? U(67) : 0,bottom=Box.Y+Box.W-U(16),rewardsY=bottom-rewardsHeight;
		float top=card.Y+card.W+U(12),regionBottom=rewards ? rewardsY-U(12) : bottom,pagerY=regionBottom-U(26),gap=quoteRows>0 ? U(6) : 0;
		// The quote and the story text are one run of lines, paged together: a page holds PageRows of them, the quote's first.
		long total=(long)quoteRows+lineCount;
		int whole=Math.Max(1,(int)MathF.Floor((regionBottom-top-gap)/line)),page=total<=whole ? whole : Math.Max(1,(int)MathF.Floor((pagerY-U(8)-top-gap)/line));
		int first=Math.Min(quoteRows,page);float bodyTop=top+(first>0 ? first*line+gap : 0);
		Vector4 act=new(card.X+U(12),card.Y+U(12+20+(chips ? 46 : 0)+10),card.Z-U(24),U(34));
		return new(card,new(X0,top,W0,first*line),new(X0,bodyTop,W0,(page-first)*line),page-first,new(X0,pagerY,U(74),U(26)),new(X0+U(82),pagerY,W0-U(164),U(26)),new(X0+W0-U(74),pagerY,U(74),U(26)),act,card.Y+U(42),new(X0,rewardsY,W0,rewardsHeight),page);
	}
	// One page's quote and story rects, from how many of each line it holds.
	public (Vector4 Quote,Vector4 Body) Split(JournalFlow flow,int quoteLines,int bodyLines,float line)=>
		(new(X0,flow.Quote.Y,W0,quoteLines*line),new(X0,flow.Quote.Y+(quoteLines>0 ? quoteLines*line+U(6) : 0),W0,bodyLines*line));
	public Vector4 CardDiamond(Vector4 card)=>new(card.X+U(11),card.Y+U(15),U(14),U(14));
	public Vector4 CardTitle(Vector4 card)=>new(card.X+U(30),card.Y+U(12),MathF.Max(0,card.Z-U(42)),U(20));
	public Vector4 ChipRow(float chipY,float x,float width)=>new(x,chipY,width,U(36));
	public Vector4 RewardHeading(Vector4 block)=>new(block.X,block.Y,block.Z,U(13));
	public Vector4 RewardTile(Vector4 block,int index,int count){float w=(block.Z-U(8)*(count-1))/Math.Max(1,count);return new(block.X+index*(w+U(8)),block.Y+U(19),w,U(48));}
	public Vector4 RewardIcon(Vector4 tile)=>new(tile.X+U(6),tile.Y+U(6),U(36),U(36));
	public Vector4 RewardLabel(Vector4 tile)=>new(tile.X+U(50),tile.Y,MathF.Max(0,tile.Z-U(56)),tile.W);

	// List panel
	public Vector4 ListBox=>Shrink(List,4);
	public Vector4 TitleRow=>new(ListBox.X+U(12),ListBox.Y+U(12),ListBox.Z-U(24),U(24));
	public Vector4 ListClose=>new(TitleRow.X+TitleRow.Z-U(24),TitleRow.Y,U(24),U(24));
	public Vector4 ListTitle(float textWidth)
	{
		float end=ListClose.X-U(8),width=MathF.Min(MathF.Max(0,textWidth),MathF.Max(0,end-TitleRow.X));
		return new(TitleRow.X+(end-TitleRow.X-width)/2,TitleRow.Y,width,TitleRow.W);
	}
	public Vector4 LeftRule(float textWidth){Vector4 t=ListTitle(textWidth);return new(TitleRow.X,TitleRow.Y+TitleRow.W/2,MathF.Max(0,t.X-U(8)-TitleRow.X),1);}
	public Vector4 RightRule(float textWidth){Vector4 t=ListTitle(textWidth);float start=t.X+t.Z+U(8);return new(start,TitleRow.Y+TitleRow.W/2,MathF.Max(0,ListClose.X-U(8)-start),1);}
	public Vector4 Row(int index)=>Inline ? default : new(TitleRow.X,TitleRow.Y+TitleRow.W+U(10)+index*U(60),TitleRow.Z,U(54));
	public Vector4 RowIcon(int index){Vector4 r=Row(index);return new(r.X+U(9),r.Y+U(8),U(38),U(38));}
	public Vector4 RowTitle(int index){Vector4 r=Row(index);return new(r.X+U(57),r.Y+U(11),MathF.Max(0,r.Z-U(67)),U(18));}
	public Vector4 RowPip(int index,int pip){Vector4 r=Row(index);return new(r.X+U(57)+pip*U(17),r.Y+U(34),U(14),U(5));}
	public Vector4 FooterRule=>Inline ? default : new(TitleRow.X,ListBox.Y+ListBox.W-U(12)-U(27),TitleRow.Z,1);
	public Vector4 FooterStar=>new(TitleRow.X,FooterRule.Y+U(11),U(14),U(14));
	public Vector4 FooterText=>new(TitleRow.X+U(19),FooterRule.Y+U(9),MathF.Max(0,TitleRow.Z-U(19)-U(50)),U(18));
	public Vector4 FooterCount(float textWidth)=>new(TitleRow.X+TitleRow.Z-textWidth,FooterRule.Y+U(9),textWidth,U(18));
	public Vector4 FooterCountGlyph(float textWidth)=>new(TitleRow.X+TitleRow.Z-textWidth-U(19),FooterRule.Y+U(11),U(14),U(14));
}

public static class StoryPanelLayout
{
	public static float Font(bool compact)=>compact ? 12 : 14;
	public static float LineHeight(bool compact)=>compact ? 17 : 20;
	public static IReadOnlyList<string> Pages(IReadOnlyList<string> lines,int rows)
	{
		rows=Math.Max(1,rows);List<string> pages=new();
		for(int first=0;first<lines.Count;first+=rows)
		{
			List<string> page=new();for(int i=first;i<Math.Min(lines.Count,first+rows);i++)page.Add(lines[i]);pages.Add(string.Join("\n",page));
		}
		if(pages.Count==0)pages.Add("");return pages;
	}
	public static string Heading(string text,float width,Func<string,float> measure)
	{
		if(measure(text)<=width)return text;
		string suffix="...";if(measure(suffix)>width)return "";int take=text.Length;
		while(take>0 && measure(text[..take]+suffix)>width){take--;if(take>0 && char.IsHighSurrogate(text[take-1]))take--;}
		return take==0 ? suffix : text[..take].TrimEnd()+suffix;
	}
	public static string Preview(IReadOnlyList<string> lines,int rows,float width,Func<string,float> measure)
	{
		rows=Math.Clamp(rows,1,Math.Max(1,lines.Count));List<string> visible=new();
		for(int i=0;i<Math.Min(rows,lines.Count);i++)visible.Add(lines[i]);
		if(lines.Count>rows)visible[^1]=Heading(visible[^1].TrimEnd()+"...",width,measure);
		return string.Join('\n',visible);
	}
	public static StoryDialogueLayout Dialogue(float width,float height,int titleRows,int roleRows,int storyRows,int bodyLines)
	{
		bool compact=HudLayout.Calculate(width,height).Compact;float pad=compact ? 12 : 16,gap=compact ? 5 : 8,line=LineHeight(compact),w=MathF.Min(520,width-24),inner=w-2*pad;
		float titleHeight=Math.Clamp(titleRows,1,2)*(compact ? 22 : 26),roleHeight=Math.Clamp(roleRows,1,2)*line,storyHeight=storyRows>0 ? Math.Clamp(storyRows,1,2)*line : 0;
		float head=pad+titleHeight+gap+roleHeight+(storyHeight>0 ? gap+storyHeight : 0)+gap;
		float action=compact ? 28 : 34,secondary=compact ? 28 : 30,pager=26;
		float footer=gap+pager+gap+action+gap+secondary+pad,maximum=MathF.Min(560,height-24);
		int rows=Math.Max(1,(int)MathF.Floor((maximum-head-footer)/line));float bodyHeight=Math.Min(Math.Max(1,bodyLines),rows)*line;
		float h=head+bodyHeight+footer,x=(width-w)/2,y=(height-h)/2,bodyY=y+head,pagerY=bodyY+bodyHeight+gap,actionY=pagerY+pager+gap;
		return new(new(x,y,w,h),new(x+pad,bodyY,inner,bodyHeight),new(x+pad,actionY,inner,action),new(x+pad,actionY+action+gap,(inner-8)/2,secondary),new(x+w/2+4,actionY+action+gap,(inner-8)/2,secondary),
			new(x+pad,y+pad,inner,titleHeight),new(x+pad,y+pad+titleHeight+gap,inner,roleHeight),new(x+pad,bodyY-gap-storyHeight,inner,storyHeight),
			new(x+pad,pagerY,74,pager),new(x+pad+82,pagerY,inner-164,pager),new(x+w-pad-74,pagerY,74,pager));
	}
}
