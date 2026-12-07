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
	// RsDialogue (docs/ui/ember-forge/mockups/RsDialogue.dc.html): a 932 slab anchored 18 from the bottom-left, the octagonal
	// portrait column (150) on the left lifted 48 over the slab's padding, then the speech column (722) with the divider, the
	// game's three actions in the two-column reply grid and the footer hints. The HUD stays up beside it, so the slab stops short
	// of the dock (bag or tabs) and the status line, and its top clears the tracker and the collapsed chat line.
	// The tiny tier cannot fit beside a visible HUD (see DialogueCoversHud): there the slab spans the bottom over the hidden HUD
	// and the portrait shrinks to a small octagon beside the name.
	public const float DialogueWidth=932,DialoguePagerLabel=60,DialoguePagerGap=8;
	// Mockup sizes at desktop height; compact and small step down, and tiny keeps one header row each.
	public static DialogueType DialogueText(float width,float height)
	{
		HudLayout hud=HudLayout.Calculate(width,height);
		if(!hud.Compact)return new(18,22,12,16,14,20,19,28,16,42,13,18,18,18,22,14,6,8,2,932,150,150,140,48,20,24,26,74,12,300,28,false);
		if(hud.Tiny)return new(14,18,10,13,12,16,13,17,12,26,11,14,6,8,8,4,4,6,1,0,0,34,30,0,6,16,22,52,6,0,0,true);
		return hud.Small ? new(14,18,10,13,12,16,14,19,13,28,11,14,8,8,10,5,4,4,1,560,76,72,66,22,10,18,22,56,8,220,22,false)
			: new(15,20,11,14,12,17,15,21,14,32,12,15,8,12,14,8,4,6,2,720,104,104,96,32,14,20,24,64,8,260,24,false);
	}
	// The tiny tier keeps today's full-modal conversation: the HUD hides behind the slab instead of being overlapped.
	public static bool DialogueCoversHud(float width,float height)=>DialogueText(width,height).Inline;
	// The slab's horizontal extent: from the margin to just before the dock (ribbon bag or tab row) and the status line.
	public static (float X,float Width) DialogueSpan(float width,float height)
	{
		DialogueType t=DialogueText(width,height);HudLayout hud=HudLayout.Calculate(width,height);
		if(t.Inline)return (t.Margin,MathF.Max(0,width-2*t.Margin));
		float right=MathF.Min(hud.HasRibbon ? hud.Sidebar.X : hud.Tab(0).X,hud.Status.X)-t.DockGap;
		return (t.Margin,MathF.Max(0,MathF.Min(t.Cap,right-t.Margin)));
	}
	// Speech column width; the name and role wrap in the portrait column (or beside the small portrait on tiny).
	public static float DialogueInner(float width,float height)
	{
		DialogueType t=DialogueText(width,height);return MathF.Max(1,DialogueSpan(width,height).Width-t.Pad-t.PadRight-t.Column-(t.Inline ? 0 : t.ColumnGap));
	}
	public static float DialogueHeaderWidth(float width,float height)
	{
		DialogueType t=DialogueText(width,height);return t.Inline ? MathF.Max(1,DialogueInner(width,height)-t.Frame-t.ColumnGap) : t.Column;
	}
	// RsDialogue's chat line under the quest tracker (mockup left 18, top 236, 300 wide): chat collapses to its newest line.
	public static Vector4 DialogueChatLine(float width,float height)
	{
		DialogueType t=DialogueText(width,height);if(t.Inline)return default;
		Vector4 objective=HudLayout.Calculate(width,height).Objective;return new(t.Margin,objective.Y+objective.W+6,MathF.Min(t.StripWidth,width-2*t.Margin),t.StripHeight);
	}
	// Name, role, story title and speech wrapped in the widths and faces that draw them; header lines past the tier's cap
	// move to the top of the speech so nothing is cut.
	public static DialogueCopy WrapDialogue(float width,float height,string speaker,string role,string story,string body,Func<string,float> name,Func<string,float> roleWidth,Func<string,float> storyWidth,Func<string,float> speech)
	{
		DialogueType t=DialogueText(width,height);float header=DialogueHeaderWidth(width,height),inner=DialogueInner(width,height);int cap=t.HeaderRows;
		var names=ChatUiLogic.WrapMeasured(speaker,header,name);var roles=ChatUiLogic.WrapMeasured(role,header,roleWidth);var stories=ChatUiLogic.WrapMeasured(story,inner,storyWidth);
		if(names.Count>cap)body=speaker+"\n\n"+body;
		if(roles.Count>cap)body=role+"\n\n"+body;
		if(stories.Count>cap)body=story+"\n\n"+body;
		return new(names,roles,story.Length==0 ? new() : stories,ChatUiLogic.WrapMeasured(body,inner,speech));
	}
	// Upper-case only pure ASCII roles: the faces cover ASCII capitals, and invariant casing elsewhere can change the text.
	public static string DialogueRole(string authored)
	{
		if(authored.Length==0)return "RESIDENT";
		foreach(char c in authored)if(c>127)return char.ToUpperInvariant(authored[0])+authored[1..];
		return authored.ToUpperInvariant();
	}
	// The footer hints, keys in Bold and the rest Regular (RsDialogue: "Press 1-4 or click to reply", "Esc to leave")
	// A hyphen for the mockup's en dash: baked UI fonts carry ASCII and Latin-1 only (assetpack FontProcessor)
	public const string DialogueHintLead="Press ",DialogueHintKeys="1-3",DialogueHintTail=" or click to reply",DialogueHint=DialogueHintLead+DialogueHintKeys+DialogueHintTail;
	public const string DialogueLeaveKey="Esc",DialogueLeave=DialogueLeaveKey+" to leave";
	public static float DialogueHintWidth(Func<string,float> regular,Func<string,float> bold)=>MathF.Ceiling(regular(DialogueHintLead)+bold(DialogueHintKeys)+regular(DialogueHintTail));
	public static float DialogueLeaveWidth(Func<string,float> regular,Func<string,float> bold)=>MathF.Ceiling(bold(DialogueLeaveKey)+regular(DialogueLeave[DialogueLeaveKey.Length..]));
	// The HUD widgets a slab beside the visible HUD must clear from above, in canvas units.
	public static IEnumerable<Vector4> DialogueObstacles(float width,float height)
	{
		HudLayout hud=HudLayout.Calculate(width,height);
		return new[]{DialogueChatLine(width,height),hud.Region,hud.Objective,hud.Vitals,hud.Map,hud.Status,hud.XpPill,hud.CombatTarget};
	}
	// hintWidth and escWidth are the footer hints measured in the faces that draw them; a hint that cannot fit is dropped.
	public static EmberDialogueLayout Dialogue(float width,float height,int titleRows,int roleRows,int storyRows,int bodyLines,float hintWidth,float escWidth)
	{
		DialogueType t=DialogueText(width,height);int cap=t.HeaderRows;
		(float x,float w)=DialogueSpan(width,height);float inner=DialogueInner(width,height),header=DialogueHeaderWidth(width,height);
		float nameHeight=Math.Clamp(titleRows,1,cap)*t.NameLine,roleHeight=Math.Clamp(roleRows,1,cap)*t.RoleLine,storyHeight=storyRows>0 ? Math.Clamp(storyRows,1,cap)*t.StoryLine : 0;
		float names=nameHeight+2+roleHeight,headRow=t.Inline ? MathF.Max(t.Frame,names) : 0,head=t.Inline ? headRow+t.HeadGap : 0;
		// The portrait column below the slab's content top: the frame less its lift, the gap, then name and role
		float column=t.Inline ? 0 : t.Frame-t.Lift+t.HeadGap+names;
		float story=storyHeight>0 ? storyHeight+4 : 0,grid=2*t.RowHeight+t.RowGap,tail=t.Gap+1+t.Gap+grid+t.Gap;
		float bottom=height-t.Margin,top=t.Margin;
		if(!t.Inline)
		{
			// Clear every HUD widget over the slab's span, plus the portrait's lift above the slab
			float ceiling=0;foreach(Vector4 r in DialogueObstacles(width,height))if(r.Z>0 && r.W>0 && r.X<x+w && r.X+r.Z>x)ceiling=MathF.Max(ceiling,r.Y+r.W);
			top=MathF.Max(top,ceiling+t.DockGap+MathF.Max(0,t.Lift-t.Pad));
		}
		float room=bottom-top-2*t.Pad-head-story-tail;
		// The pager row is only reserved when the text needs more than one page; it is taller than the plain hint line.
		int whole=Math.Max(1,(int)MathF.Floor((room-t.FooterLine)/t.BodyLine));
		bool paged=bodyLines>whole;float footer=paged ? MathF.Max(t.Pager,t.FooterLine) : t.FooterLine;
		int rows=paged ? Math.Max(1,(int)MathF.Floor((room-footer)/t.BodyLine)) : Math.Max(1,bodyLines);
		float h=2*t.Pad+MathF.Max(head+story+rows*t.BodyLine+tail+footer,column),y=bottom-h,colX=x+t.Pad,textX=t.Inline ? colX : colX+t.Column+t.ColumnGap;
		Vector4 frame=t.Inline ? new(colX,y+t.Pad+(headRow-t.Frame)/2,t.Frame,t.Frame) : new(colX+(t.Column-t.Frame)/2,y+t.Pad-t.Lift,t.Frame,t.Frame);
		float inset=(t.Frame-t.Inner)/2,nameX=t.Inline ? colX+t.Frame+t.ColumnGap : colX,nameY=t.Inline ? y+t.Pad+(headRow-names)/2 : frame.Y+frame.W+t.HeadGap;
		float bodyY=y+t.Pad+head+story,footerY=y+h-t.Pad-footer,gridY=footerY-t.Gap-grid,dividerY=gridY-t.Gap-1,half=(inner-t.RowGap)/2;
		// Footer: the reply hint on the left, the pager in the middle when there are pages, "Esc to leave" on the right
		Vector4 esc=new(textX+inner-escWidth,footerY,escWidth,footer),previous=default,page=default,next=default;float limit=esc.X-DialoguePagerGap;
		if(paged)
		{
			// A narrow column tightens the page label and buttons first, then gives up the Esc hint (the key still works)
			float label=DialoguePagerLabel,button=t.PagerButton,space=limit-textX;
			if(2*button+2*DialoguePagerGap+label>space){label=MathF.Min(label,44);button=MathF.Max(40,MathF.Min(button,(space-2*DialoguePagerGap-label)/2));}
			if(2*button+2*DialoguePagerGap+label>space){esc=default;limit=textX+inner;}
			float pager=2*button+2*DialoguePagerGap+label,px=MathF.Max(textX,MathF.Min(textX+(inner-pager)/2,limit-pager));
			previous=new(px,footerY,button,footer);page=new(px+button+DialoguePagerGap,footerY,label,footer);next=new(page.X+page.Z+DialoguePagerGap,footerY,button,footer);limit=px-DialoguePagerGap;
		}
		Vector4 hint=hintWidth>0 && textX+hintWidth<=limit ? new(textX,footerY,limit-textX,footer) : default;
		return new(new(x,y,w,h),frame,new(frame.X+inset,frame.Y+inset,t.Inner,t.Inner),new(nameX,nameY,header,nameHeight),new(nameX,nameY+nameHeight+2,header,roleHeight),
			new(textX,y+t.Pad+head,inner,storyHeight),new(textX,bodyY,inner,rows*t.BodyLine),rows,previous,page,next,new(textX,dividerY,inner,1),
			new(textX,gridY,half,t.RowHeight),new(textX+half+t.RowGap,gridY,half,t.RowHeight),new(textX,gridY+t.RowHeight+t.RowGap,half,t.RowHeight),
			hint,esc,new(0,0,width,height),DialogueChatLine(width,height),paged,t.Inline);
	}
}

// Number keys answer in the game's order: 1 the story action, 2 About this place / Back to story, 3 Goodbye. Text entry
// keeps its digits.
public static class DialogueUiLogic
{
	public const int None=0,Action=1,About=2,Goodbye=3;
	public static int Reply(bool one,bool two,bool three,bool typing)=>typing ? None : one ? Action : two ? About : three ? Goodbye : None;
}

// The conversation portrait's live camera: head and shoulders of the 1.75 m resident rig, seen level from the front. The
// camera stands on the resident's facing (Atan2(x,z) degrees, the way OathmereClient turns actors) Distance away, so the
// Fov spans Reach above and below Centre. A 256 texture covers the 210 px inner octagon at 1920x1080.
public static class DialoguePortraitMath
{
	public const int TextureSize=256;
	public const float Fov=30,Centre=1.55f,Reach=.32f;
	public static float Distance=>Reach/MathF.Tan(Fov*MathF.PI/360);
	// Camera position and yaw (PerspectiveCameraMath convention) for a resident standing at feet and facing facing degrees
	public static (Vector3 Position,float Yaw) Pose(Vector3 feet,float facing)
	{
		float radians=facing*MathF.PI/180;
		return (feet+new Vector3(MathF.Sin(radians)*Distance,Centre,MathF.Cos(radians)*Distance),facing);
	}
}

// Dialogue type and spacing per tier: mockup name 18, role 12 (tracked .14em), speech 19 on 28, rows 16 on a 42 row, hints 13;
// Pad is the left, top and bottom padding (the mockup's 18) and PadRight its 22. HeaderRows caps the name, role and story lines.
// Cap is the slab's widest, Column the portrait column (Frame the octagon, Inner its backdrop, Lift how far it rises over the
// padding), Badge the reply number diamond, Pager the pager row, DockGap the clearance to HUD widgets, Strip the chat line.
// Inline is the tiny tier: the HUD hides and the small portrait sits beside the name.
public readonly record struct DialogueType(float NameSize,float NameLine,float RoleSize,float RoleLine,float StorySize,float StoryLine,float BodySize,float BodyLine,float RowSize,float RowHeight,float FooterSize,float FooterLine,
	float Margin,float Pad,float PadRight,float Gap,float RowGap,float HeadGap,int HeaderRows,
	float Cap,float Column,float Frame,float Inner,float Lift,float ColumnGap,float Badge,float Pager,float PagerButton,float DockGap,float StripWidth,float StripHeight,bool Inline);
public readonly record struct DialogueCopy(List<string> Name,List<string> Role,List<string> Story,List<string> Body);
// Footer is the "Esc to leave" hint; Hint is the reply hint's room (empty when it does not fit); ChatLine is the collapsed chat.
public readonly record struct EmberDialogueLayout(Vector4 Panel,Vector4 Frame,Vector4 Portrait,Vector4 Title,Vector4 Role,Vector4 Story,Vector4 Body,int BodyRows,Vector4 Previous,Vector4 Page,Vector4 Next,Vector4 Divider,
	Vector4 Action,Vector4 About,Vector4 Close,Vector4 Hint,Vector4 Footer,Vector4 Vignette,Vector4 ChatLine,bool Paged,bool CoversHud);
