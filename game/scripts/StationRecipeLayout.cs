using System;
using System.Numerics;

public readonly record struct StationRecipeLayout(Vector4 Panel,Vector4 Title,Vector4 Close,Vector4 List,Vector4 Icon,Vector4 RecipeName,Vector4 Body,Vector4 Previous,Vector4 Page,Vector4 Next,Vector4 Back,Vector4 Craft,bool Compact,int RowCount,int BodyRows,float Font,float LineHeight)
{
	public const int MaxRows=7;
	public Vector4 Row(int index)=>List.Z<=0 || index<0 || index>=RowCount ? Vector4.Zero : new(List.X,List.Y+index*List.W/RowCount,List.Z,List.W/RowCount-4);
	// The Craft bar shared by its quantities: one, five and all.
	public Vector4 Order(int index,int count){float width=(Craft.Z-6*(count-1))/count;return new(Craft.X+index*(width+6),Craft.Y,width,Craft.W);}
	public static StationRecipeLayout Calculate(float width,float height,bool detail)
	{
		bool compact=HudLayout.Calculate(width,height).Compact;float w=MathF.Min(680,width-24),h=MathF.Min(compact ? 260 : 470,height-24),x=(width-w)/2,y=(height-h)/2,pad=compact ? 10 : 16,gap=compact ? 6 : 10;
		float header=compact ? 28 : 32,footer=compact ? 28 : 34,pager=24,font=compact ? 12 : 14,line=compact ? 16 : 20;
		Vector4 panel=new(x,y,w,h),title=new(x+pad,y+pad,w-pad*2-66,header),close=new(x+w-pad-60,y+pad,60,header),craft=new(x+pad,y+h-pad-footer,w-pad*2,footer);
		float top=title.Y+header+gap,contentH=craft.Y-gap-top;
		Vector4 list=new(x+pad,top,compact ? w-pad*2 : 206,contentH-pager-gap);
		int rowCount=Math.Clamp((int)MathF.Floor(list.W/44),1,compact ? 3 : MaxRows);
		if(compact && !detail)return new(panel,title,close,list,default,default,default,new(x+pad,craft.Y,54,footer),new(x+pad+60,craft.Y,w-pad*2-120,footer),new(x+w-pad-54,craft.Y,54,footer),default,default,true,rowCount,1,font,line);
		float dx=compact ? x+pad : list.X+list.Z+16,dw=x+w-pad-dx;
		Vector4 icon=new(dx,top,compact ? 28 : 36,compact ? 28 : 36),name=new(dx+icon.Z+8,top,dw-icon.Z-8,icon.W);
		// The wide window pages the recipe list; its detail column is tall enough for every requirement.
		float bodyY=top+icon.W+gap,pagerY=craft.Y-gap-pager,px=compact ? dx : list.X,pw=compact ? dw : list.Z;int rows=Math.Max(1,(int)MathF.Floor(((compact ? pagerY : craft.Y)-gap-bodyY)/line));
		Vector4 body=new(dx,bodyY,dw,rows*line),previous=new(px,pagerY,44,pager),next=new(px+pw-44,pagerY,44,pager),page=new(px+48,pagerY,pw-96,pager),back=default;
		if(compact){list=default;rowCount=0;back=new(x+pad,craft.Y,64,footer);craft=new(x+pad+72,craft.Y,w-pad*2-72,footer);}
		else craft=new(dx,craft.Y,dw,footer);
		return new(panel,title,close,list,icon,name,body,previous,page,next,back,craft,compact,rowCount,rows,font,line);
	}
}
