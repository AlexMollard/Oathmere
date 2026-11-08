using System.Numerics;

public static class HudTheme
{
	private static Vector4 Rgb(int value,float alpha=1)=>new(((value>>16)&255)/255f,((value>>8)&255)/255f,(value&255)/255f,alpha);
	public static readonly Vector4 Outer=Rgb(0x111713),Body=Rgb(0x252820,.98f),Inset=Rgb(0x1a1e18),Trim=Rgb(0x786b49),Accent=Rgb(0xc7ab6b),Text=Rgb(0xe3d8b8),Muted=Rgb(0xa99d7d),Health=Rgb(0x688153),Error=Rgb(0xb8614d),Hover=Rgb(0x3b4030),Pressed=Rgb(0x161d15);
}
