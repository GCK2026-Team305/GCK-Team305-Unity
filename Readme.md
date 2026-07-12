# GCK-Team305-Unity

<div align="center">
	Readme on<br> English | <a href="https://github.com/nhs240037/GCK-Team305-Unity/blob/main/Readme-ja.md">日本語</a>
</div>

## Prerequisites
- Windows 10, 11
- Unity 6000.0.73f1
- Visual Studio 2022 or above with C++ game development toolchain
- Git + Git LFS

## First Setup

- Open Unity Hub <br>└ Projects tab <br>└ Add ∨ <br>└ Add from repository
- Source control provider: GitHub
	- Repository: `nhs240037/GCK-Team305-Unity`
- "…"
- "Show in Explorer"
- Run `Setup.bat`
- Wait a minute...
- then Open

## Asset Size Policy

- Files committed to this repository must be no larger than 5 MiB (5,242,880 bytes).
- Files larger than 5 MiB must not be committed, including through Git LFS.
- `Assets/Project/Resources/PauseAudio/pause_bgm.wav` is the only legacy Git LFS exception and must not be replaced without updating the repository policy.
- Put larger shared materials in `Assets/ExternalAssets`. This local folder is excluded from Git and is created by `Setup.bat`.
- Share external materials as a ZIP whose paths start at `Assets/ExternalAssets`. Include every Unity `.meta` file so that all members receive the same asset GUIDs, then extract the ZIP at the repository root before opening the project.
- Do not commit the external ZIP, its extracted files, or links to a team-specific distribution channel.

## File Storage Policy
|File Type|Folder Path|
|:--|:--|
|Animation Clip|`Assets/Animation/Clips`|
|Animator Controller|`Assets/Animation/Controllers`|
|Material|`Assets/Materials`|
|Scene|`Assets/Scenes`|
|Script|`Assets/Project/Scripts`|
|URP Global Settings|`Assets/Settings`|
|Universal Renderer Data|`Assets/Settings`|
|URP Asset|`Assets/Settings`|
|Volume Profile|`Assets/Settings`|
|Shader|`Assets/Shaders`|
|Texture|`Assets/Textures`|

## Gameplay Tuning

Frequently adjusted gameplay values are stored in one typed Unity asset:

`Assets/Project/Resources/Data/gameplay_tuning.asset`

Edit this asset in the Inspector instead of changing values on `Game.unity` or gameplay prefabs. Object references, input bindings, tags/layers, scene names, and stage-specific positions remain on their owning scene or prefab.

When requesting a parameter change, send the following information:

1. Branch name
2. Section and field name in `gameplay_tuning.asset`
3. Requested value, intended behavior, or a screenshot

Use `Tools > Team305 > Validate Gameplay Tuning` after editing. The validator checks required sections, value relationships, the attack-curve owner, and leftover legacy prefab/scene overrides.
