using System.Numerics;

public static class HudTheme
{
	private static Vector4 Rgb(int value,float alpha=1)=>new(((value>>16)&255)/255f,((value>>8)&255)/255f,(value&255)/255f,alpha);
	public static readonly Vector4 Outer=Rgb(0x0b1115),Body=Rgb(0x1c272c),Inset=Rgb(0x111b20),Trim=Rgb(0x8c795a),SlotEdge=Rgb(0x5d655e),Accent=Rgb(0xd7bc87),Text=Rgb(0xf1e9d7),Muted=Rgb(0xaeb9b7),Health=Rgb(0x7fa16f),Error=Rgb(0xe7a18e),Hover=Rgb(0x34454a),Pressed=Rgb(0x131e24),Primary=Rgb(0x4b4230),Highlight=Rgb(0x566361);
	public const float ButtonFont=15,CompactButtonFont=13;
}
