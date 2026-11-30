using System;
using System.Collections.Generic;
using System.Numerics;

public readonly record struct SocialLabelRequest(int Player,Vector2 Anchor,Vector2 NameSize,Vector2 SpeechSize,int Priority);
public readonly record struct SocialLabelPlacement(int Player,Vector4 Bounds,Vector4 Name,Vector4 Speech);

public static class SocialLabelLayout
{
	private const float Gap=4;
	public static List<SocialLabelPlacement> Place(IReadOnlyList<SocialLabelRequest> input,Vector2 viewport,IReadOnlyList<Vector4> blocked)
	{
		List<SocialLabelPlacement> result=new();
		if(!float.IsFinite(viewport.X) || !float.IsFinite(viewport.Y) || viewport.X<16 || viewport.Y<16)return result;
		List<SocialLabelRequest> ordered=new(input);
		ordered.Sort((a,b)=>a.Priority!=b.Priority ? a.Priority.CompareTo(b.Priority) : a.Player.CompareTo(b.Player));
		List<Vector4> occupied=new(blocked);
		foreach(SocialLabelRequest request in ordered)
		{
			if(result.Count==16)break;
			if(!Finite(request.Anchor) || request.Anchor.X<0 || request.Anchor.Y<0 || request.Anchor.X>viewport.X || request.Anchor.Y>viewport.Y || !Finite(request.NameSize) || !Finite(request.SpeechSize))continue;
			bool speaking=request.SpeechSize.Y>0;
			Vector2 size=new(MathF.Max(request.NameSize.X,request.SpeechSize.X),request.NameSize.Y+(speaking ? request.SpeechSize.Y+Gap : 0));
			if(!TryBounds(request.Anchor,request.NameSize.Y,size,viewport,occupied,out Vector4 group))
			{
				if(!speaking || !TryBounds(request.Anchor,request.NameSize.Y,request.NameSize,viewport,occupied,out group))continue;
				speaking=false;
			}
			Vector4 name=new(group.X+(group.Z-request.NameSize.X)/2,group.Y+group.W-request.NameSize.Y,request.NameSize.X,request.NameSize.Y);
			Vector4 speech=speaking ? new(group.X+(group.Z-request.SpeechSize.X)/2,group.Y,request.SpeechSize.X,request.SpeechSize.Y) : default;
			result.Add(new(request.Player,group,name,speech));occupied.Add(new(group.X-Gap,group.Y-Gap,group.Z+2*Gap,group.W+2*Gap));
		}
		return result;
	}
	public static bool Hit(Vector4 rect,Vector2 pointer)=>rect.Z>0 && rect.W>0 && pointer.X>=rect.X && pointer.X<=rect.X+rect.Z && pointer.Y>=rect.Y && pointer.Y<=rect.Y+rect.W;
	public static float TextHeight(string text,float width,float font)
	{
		// The fixed default UI font advances no wider than its pixel size. Reserve
		// whole words and leading as well as glyph count; narrow names stay compact.
		int columns=Math.Max(1,(int)(width/font)),lines=1,column=0,word=0;
		foreach(char c in text)
		{
			if(c=='\n'){lines++;column=word=0;continue;}
			word=c==' ' ? 0 : word+1;
			if(column==columns){lines++;column=word>1 && word<=columns ? word-1 : 0;}
			column++;
		}
		return MathF.Max(25,lines*(font+5));
	}
	private static bool TryBounds(Vector2 anchor,float nameHeight,Vector2 size,Vector2 viewport,IReadOnlyList<Vector4> occupied,out Vector4 group)
	{
		group=default;float width=size.X,height=size.Y;
		if(width<=0 || height<=0 || width>viewport.X-2*Gap || height>viewport.Y-2*Gap)return false;
		float x=Math.Clamp(anchor.X-width/2,Gap,viewport.X-width-Gap),desired=anchor.Y+nameHeight/2-height;
		List<float> candidates=new(){desired};
		foreach(Vector4 obstacle in occupied){candidates.Add(obstacle.Y-height-Gap);candidates.Add(obstacle.Y+obstacle.W+Gap);}
		float best=float.NaN,distance=float.PositiveInfinity,maxShift=MathF.Min(180,viewport.Y*.4f);
		foreach(float y in candidates)
		{
			float shift=MathF.Abs(y-desired);if(y<Gap || y+height>viewport.Y-Gap || shift>maxShift || shift>distance)continue;
			Vector4 bounds=new(x,y,width,height);bool overlaps=false;
			foreach(Vector4 obstacle in occupied)if(Overlap(bounds,obstacle)){overlaps=true;break;}
			if(overlaps || shift==distance && y>=best)continue;
			best=y;distance=shift;
		}
		if(!float.IsFinite(best))return false;
		group=new(x,best,width,height);return true;
	}
	private static bool Finite(Vector2 value)=>float.IsFinite(value.X) && float.IsFinite(value.Y);
	private static bool Overlap(Vector4 a,Vector4 b)=>a.X<b.X+b.Z && a.X+a.Z>b.X && a.Y<b.Y+b.W && a.Y+a.W>b.Y;
}
