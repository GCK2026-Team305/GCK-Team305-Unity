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
|Script|`Assets/Scripts`|
|URP Global Settings|`Assets/Settings`|
|Universal Renderer Data|`Assets/Settings`|
|URP Asset|`Assets/Settings`|
|Volume Profile|`Assets/Settings`|
|Shader|`Assets/Shaders`|
|Texture|`Assets/Textures`|
