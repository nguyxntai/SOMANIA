# M0 — Project Foundation

Baseline inspected on 2026-11-27. Scope and roadmap come from [HANDOFF.md](../HANDOFF.md), especially sections 2, 11 and 15.

SOMANIA targets a Windows PC third-person action RPG with keyboard and mouse. The vertical slice covers The Crossroads, Aetherion, and Sunken Memories, with solo and 2–4 player co-op. The confirmed network stack is NGO with Unity Lobby and Relay, with the Host authoritative for critical state. Realm Replay keeps an independent session per Realm, and Boss Replay leaves Story progression intact. Design entries marked proposed or TBD remain open.

| Area | Status | Evidence |
| --- | --- | --- |
| Unity and rendering | Verified | The live Editor and `ProjectVersion.txt` report `6000.4.7f1`, which the project owner confirmed to keep for M0. URP `17.4.0` is installed and active. PC and Mobile render profiles are configured. The handoff still records the original Unity 6.3 LTS target. |
| Scenes and assets | Partial | The existing `SampleScene` contains a camera, light, and Global Volume with a missing `sharedProfile`. It was outside the build list. `FoundationTest` is now the enabled entry scene for development. No gameplay prefabs, character meshes, or animation controllers were found under `Assets`. |
| Player, camera and combat | Absent | No project gameplay C# or gameplay asmdefs were found. Cinemachine `3.1.6` is resolved transitively, and the existing scene has a regular camera. The earlier movement, dash, roll, and pillow combat prototype mentioned in the handoff was not found in this checkout. Its availability elsewhere is unknown. |
| Input | Partial | Input System `1.19.0` is installed and selected in Player Settings. There is no project-owned Input Actions asset or controller binding. |
| Multiplayer | Absent | Multiplayer Center `1.0.1` is present. NGO, Unity Transport, Lobby and Relay are absent from the manifest and resolved package graph. A local NGO smoke test needs NGO and its compatible transport. Managed Lobby/Relay later needs a compatible services package and Unity project/service configuration, including connection authentication as required. |
| Persistence | Absent | No save/load code, Story/Player DTOs, or Replay state is present. Local versioned saves are a proposed design, with replay snapshot timing and co-op save ownership still open. |
| Tests | Partial | Unity Test Framework `1.6.0` is installed. No project-owned tests or test asmdefs were found. This increment uses a focused Editor smoke check. |
| Source control and tooling | Verified | Git has existing modified and untracked files. Visible Meta Files and text serialization are enabled, and generated Unity directories are ignored. Unity MCP `1.14.3` responded from the correct project. Keep tool dependencies separate from gameplay decisions, and check Git LFS attributes before adding large assets. |

There is no existing gameplay layer to refactor. Once the prototype is located or its absence is confirmed, keep input, locomotion, camera and combat separable. Implement shared gameplay rules for solo and co-op and put network ownership and transport in NGO adapters. Validate the Host-authoritative path early. Stable authored identifiers will be needed for Story, Realm and replay state, and save data must remain separate from runtime scene objects.

## First increment

- Added [FoundationTest.unity](../Assets/_Somania/Scenes/FoundationTest.unity) and its Unity metadata. The scene has four root objects, including a camera, directional light, 16 m square ground, and one collision obstacle. It has no custom runtime scripts or dependencies.
- Registered the scene as the sole enabled scene in [EditorBuildSettings.asset](../ProjectSettings/EditorBuildSettings.asset). It is a test entry point until the game has a bootstrap or hub flow.
- Preserved the existing scene and its GUID, URP assets and package files. The existing scene's missing volume profile is isolated from the new build entry.

## Verification

- Queried the live Editor via Unity MCP before the change. It opened SOMANIA at the expected path without playing, compiling or importing. The pre-existing `SampleScene` was loaded and clean, with three roots and the missing volume reference noted above.
- Unity saved the new scene, then reloaded it in an isolated preview. Checked the build entry and scene GUID, active URP, four root objects, camera and audio listener, directional light, supported shaders, both box colliders, camera framing of the obstacle, and absence of missing script components. The original active scene was restored.
- Checked the serialized build list on disk separately. It contains one enabled entry, and its scene path and GUID match the saved scene asset.
- Compared SHA-256 hashes before and after the successful change for the existing scene and its meta, both URP pipeline assets, manifest, and package lock. All matched.
- To reproduce in Unity, open `FoundationTest` and check its hierarchy and collider components. In **File → Build Profiles → Platforms → Scene List**, verify it is enabled at index 0. Press Play and check the Game view for the floor and obstacle and the Console for new errors.
- A Windows standalone build, physical input, performance and multiplayer were not tested in M0.

### Play Mode smoke test — 2026-11-27

**Passed** on Unity `6000.4.7f1`. The active runtime scene was `FoundationTest`. The Unity Editor Game View rendered the gray floor, cube obstacle and sky at 1920 × 1080. The initial capture showed a transient cyan frame. The repeated capture showed both meshes clearly when the Editor reported no shader compilation in progress. The light icon in the capture is an Editor gizmo.

The Unity Console recorded no new warnings, errors, exceptions or assertions between the smoke test markers. The raw Editor log recorded assembly-load skips during domain reload, and Play Mode completed. Local evidence is in the ignored `Logs/` directory as `m0_foundation_playmode_checked.png` and `m0_foundation_playmode_editor.log`.

After the test, the Editor returned to Edit Mode with `SampleScene` open and its original Play Mode start override restored. SHA-256 checks matched for the two scene files and their metadata, Editor version, build list, package manifest, and package lock.

## Next work

M0 stops after the FoundationTest smoke pass. M1 remains pending.

1. When M1 starts, locate the earlier prototype in the team branches or project files. Reuse it if found. Otherwise, start with a small Input Actions asset and a solo locomotion and camera smoke test in `FoundationTest`.
2. Verify compatible NGO and Unity Transport versions for Unity `6000.4.7f1`, then run a local Host and one client in the test scene. Check owner input, remote movement and Host authority before adding combat or managed services.
3. Leave Lobby/Relay deployment, actual content, persistence implementation and provisional product rules to their roadmap milestones.
