using System.Numerics;
using AetherCore;

public sealed partial class OathmereClient
{
	// One portrait camera per client session. Its render texture is made once, at the first join, and kept paused: creating
	// one rebuilds the Vulkan frame graph (about 50 ms), while pausing and resuming it are free.
	private Entity dialoguePortraitCamera;
	private bool dialoguePortraitActive,dialoguePortraitUnavailable;
	// Render textures requested this session: stays 1 however many conversations open and close
	public int DialoguePortraitTextures;
	partial void UpdateDialoguePortrait()
	{
		if(!dialoguePortrait.IsValid || dialoguePortraitUnavailable)return;
		if(!World.IsValid(dialoguePortraitCamera))
		{
			if(!Connected)return;
			// Owned by the HUD so OnDetach destroys it, which frees the texture
			dialoguePortraitCamera=hudWidgets.Own(Camera.CreateFree(Vector3.Zero,DialoguePortraitMath.Fov));dialoguePortraitCamera.MarkTransient();DialoguePortraitTextures++;
			if(!Camera.SetRenderTexture(dialoguePortraitCamera,DialoguePortraitMath.TextureSize,DialoguePortraitMath.TextureSize))
			{
				dialoguePortraitUnavailable=true;Log.Warn("Conversation portrait render texture unavailable; showing the bust");return;
			}
			Camera.SetRenderTextureActive(dialoguePortraitCamera,false);dialoguePortraitActive=false;
		}
		// The bust stands in until the resident's model has loaded and the renderer has built the texture
		if(!DialogueOpen || !residents.TryGetValue(DialogueTarget,out Actor? resident) || !World.IsValid(resident.Entity) || resident.Animation is not {ClipCount:>0})
		{
			if(DialoguePortraitLive)SetDialoguePortraitCamera(default);
			if(dialoguePortraitActive){Camera.SetRenderTextureActive(dialoguePortraitCamera,false);dialoguePortraitActive=false;}
			return;
		}
		if(Camera.GetRenderRoot(dialoguePortraitCamera)!=resident.Entity)Camera.SetRenderRoot(dialoguePortraitCamera,resident.Entity);
		// Follow the resident every frame: it turns to face the speaker and may walk off while the slab is open
		var pose=DialoguePortraitMath.Pose(resident.Entity.Position,resident.Facing);
		Camera.SetPosition(dialoguePortraitCamera,pose.Position);Camera.SetYawPitch(dialoguePortraitCamera,pose.Yaw,0);
		if(!dialoguePortraitActive){Camera.SetRenderTextureActive(dialoguePortraitCamera,true);dialoguePortraitActive=true;}
		bool ready=Camera.IsRenderTextureReady(dialoguePortraitCamera);
		if(ready!=DialoguePortraitLive)SetDialoguePortraitCamera(ready ? dialoguePortraitCamera : default);
	}
}
