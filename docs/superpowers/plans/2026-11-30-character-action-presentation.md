# Character action presentation

Advance the full graphics/gameplay goal by making held tools and their action
poses believable at both ordinary orbit distance and close inspection. Preserve
the approved UI, authored world, authoritative multiplayer rules and player data.

The existing articulated-palm attachment and sparse-finger fallback are already
implemented. Audit their actual output before changing them. Do not substitute
new models or an animation system without evidence that the existing primitives
cannot solve a confirmed problem.

## Acceptance

- The right-hand shaft/blade grip lies inside the articulated closed palm; it
  must remain attached throughout idle, chopping, mining and attack poses.
- An authored two-hand pose must put the supporting hand on the shaft, rather
  than floating beside it or intersecting the tool head. Single-hand phases
  must retain their authored free-arm motion.
- Tool arcs must read as the intended action without hand/body penetration or
  a tool floating away from the actor. Preserve motion timing and distinct clips.
- Use the actual 1.75-metre rig, source geometry and sampled animated transforms
  for measurements. Keep source licences and appearance/armor compatibility.
- Inspect real joined Vulkan and hardware WebGPU actions from matching inputs.
  Capture stationary phases and retain screenshots with each pass. Pixel motion
  alone is evidence of animation, not evidence of correct grip or action quality.

## Execution

1. Audit existing source/FK poses and obtain close-up baseline captures.
2. Identify a concrete defect and fix it in the appropriate existing asset,
   animation or reusable engine primitive. Keep unrelated work intact.
3. Reproduce source assets deterministically and run the affected checks.
4. Qualify affected actions on both backends and inspect the actual results.

No Git operations, live-world recovery or deployment are authorized by this
continuation. The broader RuneScape-quality goal remains unproven after this pass.

## Confirmed defect and implementation boundary

The canonical mining clip misses the supporting palm by up to 10.58 cm at game
scale. The source mannequin uses both hands throughout that clip. Chopping,
attacking and hammering intentionally use one hand and retain their free arm.

A left-arm-only correction cannot reach the finite shaft throughout the mining
motion. Correct the six arm rotation channels in the offline mining retarget:
retain the authored shaft direction and primary grip orientation, find the
smallest common grip-frame translation that both arms can reach, then solve
their actual two-bone chains using the authored elbow poles. Do not stretch
bones, change the torso, or modify the other nine clips.

Qualification uses normal equip, movement and gathering inputs. Follow the
server's actual picked resource and active action phase: a foreground resource
can intercept a projected click, and large trees have a larger valid reach.
The native bounded gameplay runner gains shared mouse-position/button playback
so the same public interactions can be checked on Vulkan without a game-only
testing bridge. Source previews and live rendered captures remain distinct.
