using System.Numerics;

public static class HudTheme
{
	private static Vector4 Rgb(int value,float alpha=1)=>new(((value>>16)&255)/255f,((value>>8)&255)/255f,(value&255)/255f,alpha);
	public static readonly Vector4 Outer=Rgb(0x0c1215),Body=Rgb(0x242a2b),Inset=Rgb(0x151c1f),Trim=Rgb(0x5c5547),SlotEdge=Rgb(0x343e40),Accent=Rgb(0xd5b77c),Text=Rgb(0xeee9df),Muted=Rgb(0xadb5b1),Health=Rgb(0x719b82),Error=Rgb(0xe7a18e),Hover=Rgb(0x344044),Pressed=Rgb(0x11191d),Primary=Rgb(0x51452f);
}
