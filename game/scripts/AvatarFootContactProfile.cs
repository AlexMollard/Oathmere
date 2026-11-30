using System;
using System.Numerics;
using System.Text.Json;

public readonly record struct AvatarFootInfluence(string Joint,string Anchor,Vector3 Position,float Weight);

public sealed class AvatarFootContactProfile
{
	public required Vector3[] Left {get;init;}
	public required Vector3[] Right {get;init;}
	public float LeftSoleHeight {get;init;}
	public float RightSoleHeight {get;init;}
	public AvatarFootInfluence[][] LeftVertices {get;init;}=Array.Empty<AvatarFootInfluence[]>();
	public AvatarFootInfluence[][] RightVertices {get;init;}=Array.Empty<AvatarFootInfluence[]>();
	public static AvatarFootContactProfile Read(JsonElement value)
	{
		Vector3[] Points(string name)
		{
			JsonElement array=value.GetProperty(name);
			if(array.ValueKind!=JsonValueKind.Array || array.GetArrayLength() is <3 or >96)throw new JsonException("Invalid sole supports.");
			Vector3[] points=new Vector3[array.GetArrayLength()];int i=0;
			foreach(JsonElement item in array.EnumerateArray())
			{
				if(item.ValueKind!=JsonValueKind.Array || item.GetArrayLength()!=3)throw new JsonException("Invalid sole point.");
				Vector3 point=new(item[0].GetSingle(),item[1].GetSingle(),item[2].GetSingle());
				if(!float.IsFinite(point.X+point.Y+point.Z) || point.LengthSquared()>4)throw new JsonException("Invalid sole coordinate.");
				points[i++]=point;
			}
			return points;
		}
		float Height(string name)
		{
			float height=value.GetProperty(name).GetSingle();
			if(!float.IsFinite(height) || height is <0 or >1)throw new JsonException("Invalid sole elevation.");
			return height;
		}
		AvatarFootInfluence[][] Vertices(string name)
		{
			if(!value.TryGetProperty(name,out JsonElement vertices))return Array.Empty<AvatarFootInfluence[]>();
			if(vertices.ValueKind!=JsonValueKind.Array || vertices.GetArrayLength() is <3 or >96)throw new JsonException("Invalid weighted sole supports.");
			AvatarFootInfluence[][] result=new AvatarFootInfluence[vertices.GetArrayLength()][];int vertexIndex=0;
			foreach(JsonElement vertex in vertices.EnumerateArray())
			{
				JsonElement influences=vertex.GetProperty("influences");
				if(influences.ValueKind!=JsonValueKind.Array || influences.GetArrayLength() is <1 or >4)throw new JsonException("Invalid sole skin weights.");
				AvatarFootInfluence[] output=new AvatarFootInfluence[influences.GetArrayLength()];int index=0;float total=0;
				foreach(JsonElement influence in influences.EnumerateArray())
				{
					string joint=influence.GetProperty("joint").GetString() ?? "",anchor=influence.GetProperty("anchor").GetString() ?? "";
					JsonElement position=influence.GetProperty("position");
					if(joint.Length is <1 or >96 || anchor.Length is <1 or >96 || position.GetArrayLength()!=3)throw new JsonException("Invalid sole skin joint.");
					Vector3 point=new(position[0].GetSingle(),position[1].GetSingle(),position[2].GetSingle());float weight=influence.GetProperty("weight").GetSingle();
					if(!float.IsFinite(point.X+point.Y+point.Z+weight) || point.LengthSquared()>4 || weight is <=0 or >1)throw new JsonException("Invalid sole skin influence.");
					output[index++]=new(joint,anchor,point,weight);total+=weight;
				}
				if(MathF.Abs(total-1)>.001f)throw new JsonException("Sole skin weights must sum to one.");
				result[vertexIndex++]=output;
			}
			return result;
		}
		return new(){Left=Points("left"),Right=Points("right"),LeftSoleHeight=Height("leftSoleHeight"),RightSoleHeight=Height("rightSoleHeight"),LeftVertices=Vertices("leftVertices"),RightVertices=Vertices("rightVertices")};
	}
}
