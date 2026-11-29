using System.Numerics;

public static class HudTheme
{
	private static Vector4 Rgb(int value,float alpha=1)=>new(((value>>16)&255)/255f,((value>>8)&255)/255f,(value&255)/255f,alpha);
	public static readonly Vector4 Outer=Rgb(0x090d10),Body=Rgb(0x403e37),Inset=Rgb(0x141b20),Trim=Rgb(0x645442),Accent=Rgb(0xe0b972),Text=Rgb(0xf2e8d5),Muted=Rgb(0xb8b3a5),Health=Rgb(0x719b72),Error=Rgb(0xe98e78),Hover=Rgb(0x494b43),Pressed=Rgb(0x1b242a);
}
