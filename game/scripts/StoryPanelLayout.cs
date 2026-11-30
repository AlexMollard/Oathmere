using System;
using System.Collections.Generic;
using System.Numerics;

public readonly record struct JournalPanelLayout(Vector4 Selector,Vector4 Title,Vector4 Body,Vector4 Reward,Vector4 Previous,Vector4 Page,Vector4 Next,Vector4 Action,int BodyRows,float Font,float LineHeight);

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
	public static JournalPanelLayout Journal(Vector4 content,bool compact,int titleRows,int rewardRows)
	{
		float line=LineHeight(compact),gap=compact ? 6 : 10,selector=compact ? 26 : 30,action=compact ? 28 : 34,pager=26;
		float titleHeight=Math.Clamp(titleRows,1,3)*line,rewardHeight=rewardRows>0 ? Math.Clamp(rewardRows,1,3)*line : 0;
		float bottom=content.Y+content.W;Vector4 footer=new(content.X,bottom-action,content.Z,action);
		float rewardY=footer.Y-gap-rewardHeight,pagerY=rewardY-gap-pager,bodyY=content.Y+selector+gap+titleHeight+gap;
		int rows=Math.Max(1,(int)MathF.Floor((pagerY-gap-bodyY)/line));
		return new(new(content.X,content.Y,content.Z,selector),new(content.X,content.Y+selector+gap,content.Z,titleHeight),new(content.X,bodyY,content.Z,rows*line),new(content.X,rewardY,content.Z,rewardHeight),
			new(content.X,pagerY,74,pager),new(content.X+82,pagerY,content.Z-164,pager),new(content.X+content.Z-74,pagerY,74,pager),footer,rows,Font(compact),line);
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
