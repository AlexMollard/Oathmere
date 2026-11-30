using System;
using System.Collections.Generic;
using AetherCore;

static class CombatAnimationChecks
{
	public static void Run()
	{
		static void Check(bool ok,string what){if(!ok)throw new Exception(what);}
		Check((int)CharacterPose.UnarmedAttack==10&&(int)CharacterPose.Death==9,"UnarmedAttack appends without changing established enum indices");
		foreach(bool local in new[]{true,false})Check(CharacterAnimationState.Tool(CharacterPose.UnarmedAttack,"copper_sword",local)=="","unarmed pose never reveals a weapon");
		Entity root=new("Combat"),body=new("Model"),tool=new("ToolSword");root.Children.AddRange([body,tool]);var visual=new CharacterAnimationVisual(root);
		visual.Step(.5f,CharacterPose.Hit,0,"ToolSword");Check(body.Time==0&&body.Speed==0,"fresh Hit starts at zero without consuming old elapsed time");
		visual.Step(.2f,CharacterPose.Hit,0,"ToolSword");Check(MathF.Abs(body.Time-.2f)<.0001f&&tool.Time==body.Time,"one-shot age advances once per visual call across all animators");
		visual.Step(.2f,CharacterPose.Hit,0,"ToolSword");Animation.Tick(body,.1f);
		Check(body.Time>0&&body.Time<Animation.ClipDuration(body)&&body.Speed==0,"Hit never wraps beyond its actual one-third-second clip");
		visual.Step(.5f,CharacterPose.Death,0,"");Check(body.Time==0,"new Death starts once rather than inheriting Hit age");
		visual.Step(10,CharacterPose.Death,0,"");float end=body.Time;
		Check(MathF.Abs(visual.Duration-1.1f)<.000001f,"public duration reports actual active clip length");
		Check(end<Animation.ClipDuration(body)&&end>.9f,"Death holds the actual last pose before its loop endpoint");
		visual.Step(.4f,CharacterPose.Death,0,"");Check(body.Time==end,"Death remains clamped across repeated calls");
		visual.Step(.1f,CharacterPose.Attack,0,"ToolSword",1f/60,.432655f);Check(MathF.Abs(body.Time-.432655f)<.000001f&&body.Speed==0,"authoritative attack contact seeks exact authored pose");
		visual.Step(.1f,CharacterPose.Attack,0,"ToolSword",1f/60,99);Check(body.Time<Animation.ClipDuration(body),"authoritative seek clamps before actual clip duration");
		visual.Step(.1f,CharacterPose.Idle,0,"");Check(body.Speed>0,"ordinary locomotion/idle rate resumes after held one-shot");
		visual.Step(.1f,CharacterPose.UnarmedAttack,0,"",1f/60,.26f);Check(body.Clip==0,"old ten-clip assets retain safe fallback for appended unarmed pose");
		body.AvailableClips=tool.AvailableClips=11;body.Missing.Add("UnarmedAttack");
		visual.Step(.5f,CharacterPose.UnarmedAttack,0,"",1f/60,.26f);body.Missing.Clear();
		visual.Step(.5f,CharacterPose.UnarmedAttack,0,"",1f/60,.26f);
		Check(body.Clip==10&&MathF.Abs(body.Time-.26f)<.000001f&&!tool.Visible,"late unarmed clip joins authoritative phase without displaying a weapon");
		Entity lateRoot=new("LateHit"),lateBody=new("Model");lateRoot.Children.Add(lateBody);lateBody.Missing.Add("Hit");var late=new CharacterAnimationVisual(lateRoot);
		late.Step(.5f,CharacterPose.Hit,0,"");Check(lateBody.Clip==0,"missing Hit safely falls back while retaining its one-shot age");
		lateBody.Missing.Clear();late.Step(.5f,CharacterPose.Hit,0,"");
		Check(lateBody.Clip==6&&lateBody.Time>.3f&&lateBody.Time<Animation.ClipDuration(lateBody),"late Hit clamps to current age instead of replaying a fresh hit or looping");
		Console.WriteLine("Combat adapter one-shot endpoints, authoritative seek and appended/late unarmed clip checks passed.");
	}
}
