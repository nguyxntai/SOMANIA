# SOMANIA — Project Handoff for Codex

> **Mục đích:** Tài liệu chuyển giao để coding agent bắt đầu hoặc tiếp tục phát triển SOMANIA trong Unity. Đọc toàn bộ tài liệu, kiểm tra repository thực tế rồi triển khai theo milestone; không coi toàn bộ scope là một yêu cầu phải viết xong trong một lần.
>
> **Baseline:** SOMANIA Capstone Project Register (bản cập nhật 2 Realm) và các quyết định gameplay đã chốt. Các mục **[TBD]** chưa được xác nhận; các mục **[PROPOSED]** là đề xuất kỹ thuật, không phải tính năng đã triển khai hay quyết định cuối cùng.

## 1. Project overview

- **Project name:** SOMANIA: A Third-Person Fantasy Action RPG.
- **Genre:** Third-person fantasy action RPG, handcrafted world kết hợp room-based encounters, exploration, character progression và randomized loot.
- **Platform:** Windows PC, standalone build, keyboard & mouse.
- **Modes:** Solo; online co-op 2–4 players trong một Party.
- **Team:** 4–5 thành viên; dự án Capstone, mục tiêu playable vertical slice.
- **Combat reference:** Elden Ring (deliberate action combat, stamina, dodge, lock-on); Soul Knight (room encounters, loot và item level theo room level). Chỉ tham khảo thiết kế, không sao chép code, assets hay IP.
- **Art direction:** Stylized 3D, hình thể đơn giản, dễ đọc silhouette; có thể tham khảo tỷ lệ nhân vật Human: Fall Flat, nhưng sử dụng thiết kế riêng.
- **Không phải** open-world, pure roguelike, MMO, PvP hay live-service game.

### Confirmed content scope

| Content | Quantity / scope |
|---|---|
| Central Hub | 1 — The Crossroads |
| Dream Realms | 2 — Aetherion, Sunken Memories |
| Areas | 6 — 3 per Realm |
| Common enemy types | 6 — 3 per Realm |
| Elite enemies | 2 — 1 per Realm |
| Main bosses | 2 — 1 per Realm, 2 phases mỗi boss, unique mechanics |
| Story | Prologue, tutorial, 2 chương liên kết, ending cho vertical slice |
| Replay | Realm Replay + Story Boss Replay; suspend/resume/restart độc lập từng Realm |
| Multiplayer | Host-Client, 2–4 players, Host quyết định Realm của Party |

## 2. Technical stack and constraints

| Component | Decision |
|---|---|
| Engine | Unity `6000.4.7f1` (see ProjectVersion.txt) |
| Language | C# |
| Rendering | Universal Render Pipeline (URP) |
| Multiplayer gameplay | Unity Netcode for GameObjects (NGO) |
| Lobby | Unity Lobby |
| Connectivity | Unity Relay |
| Architecture | Host-Client; Host authoritative cho critical gameplay/world state |
| Version control | Git + GitHub |
| Custom backend / dedicated database | Không xây dựng |
| Persistence | Save/load Story, Player và Realm Replay; local file là phương án đề xuất |
| Performance | Target 60 FPS; target PC hardware và network thresholds [TBD] |

**Important:** Không tự chọn Photon, Mirror, ASP.NET, MySQL, Firebase, dedicated server, cloud-save hoặc account/shop backend thay thế stack đã chốt. Unity Lobby/Relay là managed services; chúng không tự lưu gameplay progress hoặc đảm bảo host migration. Kiểm tra package manifest, lock file và API tương thích với phiên bản thực tế trước khi cài đặt. Authentication nếu dịch vụ Unity yêu cầu chỉ phục vụ kết nối (không tự mở rộng thành hệ thống tài khoản riêng). Không hardcode credentials hay commit secrets.

## 3. Existing implementation status

Theo thông tin đã trao đổi, người phát triển từng có prototype movement/roll/dash và pillow combat hoạt động. **Chưa kiểm tra repository nên không được xem chúng là feature hoàn chỉnh, đã có multiplayer hoặc đã đạt acceptance criteria.**

Khi bắt đầu:

1. Inspect repository root, `ProjectSettings/ProjectVersion.txt`, `Packages/manifest.json`, `Packages/packages-lock.json`, `Assets/`, scenes, prefabs, input setup, asmdefs, tests, Git status và các tài liệu/hướng dẫn hiện có.
2. Xác định project trống hay đã có prototype. Nếu đã có, tái sử dụng/refactor có kiểm soát; không xóa hoặc thay thế controller, input, assets, scene hay settings đang hoạt động nếu chưa có lý do rõ ràng.
3. Ghi rõ những gì đã kiểm chứng, lỗi hiện tại, dependencies thiếu, và những gì chưa thể chạy. Không tự nhận đã chạy Unity, compile, build hoặc test nếu môi trường không hỗ trợ.
4. Kiểm tra Unity Editor/package versions, input system và cách project hiện tại xử lý movement/camera trước khi thay đổi.
5. Nếu repository chưa có Unity project, chuẩn bị project URP bằng Unity `6000.4.7f1`; nếu agent không có Editor, cung cấp các bước thao tác Editor chính xác, không dựng giả project đã chạy thành công.

## 4. Lore and world design

### Core lore

- **Somania:** Thế giới giấc mơ được hình thành từ ký ức, cảm xúc, nỗi sợ và mong muốn.
- **Etherea:** Năng lượng cho phép những biểu hiện của giấc mơ trở thành vật chất.
- **Dream Cycle:** Quy luật tự nhiên của manifestation, transformation và reformation.
- **The Fracture:** Sự biến dạng do khai thác Etherea và can thiệp vào Dream Cycle.
- **Harvesters:** Lực lượng khai thác Etherea và ký ức để thực hiện The Rewrite.
- **The Rewrite:** Kế hoạch viết lại thực tại, có thể liên quan đến việc khôi phục những điều hoặc người đã mất.
- **The Forgotten:** Nhân vật chính không có ký ức/danh tính, có Resonance bất thường, tỉnh dậy ở The Crossroads.
- **Lucent Order:** Hướng dẫn The Forgotten điều tra các Realm.
- **The Unbound / The Ancients:** Các khái niệm lore đã có; chi tiết chưa chốt.
- **Dream Echoes:** Dấu ấn của ký ức, Etherea và cuộc chiến; giải thích sự tái hiện encounter và Boss Replay. Không phải hồi sinh canon của Story Boss.

### World hierarchy

```text
SOMANIA
└── The Crossroads (Central Hub)
    ├── Realm 1: Aetherion — The Skybound Kingdom
    │   ├── The Skybound Outskirts
    │   ├── The Shattered Kingdom
    │   └── The Storm Citadel
    └── Realm 2: Sunken Memories — The Drowned City
        ├── Area 1 [TBD]
        ├── Area 2 [TBD]
        └── Area 3 [TBD]

Realm → Area → Room → Encounter
```

World geometry, routes, shortcuts và các landmark được thiết kế thủ công. Room là đơn vị gameplay/encounter và có room level; không nhất thiết là phòng kín. Không sinh toàn bộ địa hình procedural.

### Realm 1: Aetherion — The Skybound Kingdom

Vương quốc lơ lửng, duy trì bởi Etherea và bị mất ổn định do Harvesters.

| Area | Role |
|---|---|
| The Skybound Outskirts | Opening, exploration, first encounters |
| The Shattered Kingdom | Ruins, secrets, elite encounter |
| The Storm Citadel | Final route, Main Boss arena |

- 3 common enemy types, 1 Elite; tên chính thức [TBD]. Gợi ý cũ: Fractured Sentinel, Aether Guard, Rift Stalker.
- Main Boss: **The Storm Sovereign**, 2 phases, mechanics [TBD].

### Realm 2: Sunken Memories — The Drowned City

Thành phố chìm lưu giữ các ký ức bị thất lạc/biến dạng; khai thác vai trò của ký ức trong The Rewrite.

- 3 Areas, 3 common enemy types, 1 Elite, 1 Main Boss (2 phases, distinctive mechanics).
- [PROPOSED] Area names: The Forgotten Harbor, The Submerged District, The Abyssal Sanctum.
- [PROPOSED] Enemies: Drowned Wanderer, Abyssal Guardian, Memory Wraith; Elite: The Hollow Keeper; Boss: The Drowned Archivist.
- Các tên trên **chưa được xác nhận**. Dùng stable IDs và placeholder data để không phụ thuộc vào tên hiển thị.
- [PROPOSED] Môi trường ngập nước nhưng có đường đi bộ; không triển khai swimming/underwater combat nếu chưa được duyệt.

### Story progression and linkage

```text
Prologue / Tutorial: The Forgotten awakens at The Crossroads
  → Chapter I: Aetherion — investigate Etherea / The Fracture
  → Complete Realm 1 story → unlock Aetherion Replay + Boss Replay
  → Interlude at The Crossroads — discover link to lost memories
  → Chapter II: Sunken Memories — investigate Harvesters / The Rewrite
  → Complete Realm 2 story → unlock Sunken Memories Replay + Boss Replay
  → Vertical-slice ending, mystery of The Forgotten remains open
```

Hai Realm là các chương của cùng một cốt truyện, không phải hai nhiệm vụ hoàn toàn rời rạc. [PROPOSED] Memory Fragment thu được sau Storm Sovereign, Lucent Order phân tích để mở khóa Sunken Memories. Nội dung thoại, cutscene, quest steps và plot twist vẫn [TBD]. Hoàn thành Realm storyline, không chỉ riêng boss kill nếu vẫn còn objective, là điều kiện unlock Realm Replay.

## 5. Functional gameplay requirements

### 5.1 Player movement and combat

- Walk/run/sprint/jump/dodge (roll), camera third person, enemy lock-on.
- Light/heavy attacks, blocking, weapon-specific skill, combos, stamina cost khi phù hợp.
- Tối đa 2 equipped weapons; chỉ 1 active weapon tại một thời điểm, có thể switch.
- Health, stamina, level, EXP, attributes; feedback rõ khi hit, block, dodge, skill, death.
- Không tự thêm parry, magic class, poise, skill tree, invincibility frames cụ thể hoặc weapon categories nếu chưa duyệt; thiết kế extension points nếu cần.
- [PROPOSED] Tách input, movement, animation, combat actions, stats, hit detection và damage resolution. Solo và co-op sử dụng cùng gameplay rules.

### 5.2 Enemies and bosses

- Common enemy AI: movement, chase, attack, defensive behavior (block khi phù hợp), navigation.
- Elite mạnh hơn và có hành vi/đòn đánh phân biệt.
- Boss có phase 1/phase 2, special mechanics, boss health UI và encounter completion.
- [PROPOSED] State machine + reusable AI/combat modules, authored enemy/boss data, NavMesh nếu phù hợp level. Boss phase transitions authoritative, không để animation event tự quyết định kết quả gameplay trên từng client.
- Host chạy AI và xác nhận damage/death trong co-op; client hiển thị kết quả đã đồng bộ.

### 5.3 Character progression, inventory and loot

- EXP, level-up, attribute upgrades, weapon upgrades.
- Items: weapons, accessories, consumables (không có armor system trong scope hiện tại).
- Item rarity, item level dựa vào **current room level**, randomized item stats; không lấy player level làm mặc định thay cho room level.
- Loot sources: enemies, bosses, chests, exploration, quests.
- Inventory, equipment management, active weapon switching, merchants.
- [TBD] Rarity tiers, affixes, drop rate, inventory capacity, exact upgrade costs, loot ownership/shared vs individual, trade rules, replay reward policy.
- Host xác nhận pickup và reward grants; ngăn duplicate grants khi retry/reconnect/resume. Không tạo real-money economy.

### 5.4 Quests, exploration and interactions

- Main quests, side quests, Area objectives, quest tracking, NPC dialogue, merchant, quest NPC, hub NPC.
- Doors/gates, switches/mechanisms, loot pickup, interactive objects.
- Main route, side routes, secret areas/treasures, shortcuts, lore discovery, environmental hazards, checkpoints và boss arena khi phù hợp.
- Intro, tutorial, vertical-slice ending; cooperative objectives.

### 5.5 Echo Shrine, death and respawn

- Echo Shrine: save, rest, respawn/checkpoint.
- Downed player có thể được teammate revive.
- Team wipe (hoặc solo death): respawn tại checkpoint, partial resource loss và cơ hội lấy lại tài nguyên ở death location.
- [TBD] Loại/tỷ lệ resource loss, điều kiện revive, retry và retrieval. Không tự áp dụng xóa inventory, level hoặc Story Progress.
- Rest không mặc định respawn toàn bộ enemy; enemy reset on rest chưa được chọn.
- Story Boss đã bị đánh bại không hồi sinh trong canon; sử dụng Boss Replay.

## 6. Realm Replay — critical feature

### Design rules (confirmed)

1. First Story playthrough: encounters authored theo kịch bản, địa hình handcrafted.
2. Sau khi hoàn thành Story của Realm, người chơi mở khóa Realm Replay và Story Boss Replay.
3. Realm Replay giữ nguyên địa hình và routes, random enemy spawn positions/compositions từ valid authored pools. Mỗi **new replay session** dùng seed mới; không reroll khi resume.
4. Mỗi Realm có Replay Session riêng. Có thể suspend, resume, restart; không reset Realm 1 khi chuyển Realm 2.
5. Khi rời Realm hoặc thoát game bình thường, lưu session. Khi quay lại, tiếp tục checkpoint/Area, encounter state và loot state trước đó.
6. Restart chỉ xóa session Replay của Realm được chọn, tạo seed và encounters mới, không xóa Story Progress hay Player Progression.
7. Boss Replay độc lập với Realm Replay: chọn tái đấu boss đã defeated thông qua Dream Echo; không cần chạy lại cả Realm và không ghi lại Story completion/first-clear reward.
8. Co-op: Host quản lý seed, session, spawn, completion, transition và restart; client không tự random.

### Replay state model [PROPOSED]

```text
NotStarted → Active → Suspended → Active → Completed
                └──────── Restart ────────→ Active (new session ID/seed)
Suspended / Completed ── Start New ────────→ Active (new session ID/seed)
```

```text
RealmReplaySession
  realmId, replaySessionId, seed, generationVersion, status
  currentAreaId, checkpointId
  encounterPlan (stable encounter/spawn IDs + enemy definition IDs)
  encounterStates / clearedEncounterIds
  collectedLootIds / pending reward state
  savedAt, schemaVersion
```

- Dùng stable IDs và deterministic generation; không phụ thuộc thứ tự `GetHashCode()`, scene instance IDs hoặc global random state. [PROPOSED] Persist encounter plan đã sinh cùng seed/version để tránh thay đổi khi generator được cập nhật.
- Chỉ lưu các trạng thái cần phục hồi. [PROPOSED] Suspend ở checkpoint/out-of-combat hoặc encounter boundary để không phải serialize animation, projectile, AI path hay enemy health giữa trận. Exact safe transition rule [TBD]; chưa được tự khóa người chơi ở mọi trường hợp.
- Giữ cleared encounter và collected loot; không sinh lại loot đã nhận trong cùng session. Mid-encounter save behavior [TBD].
- Replay variation bắt buộc là enemy spawn/composition; randomized treasure/hazards/difficulty tiers là optional, chưa cam kết.

### Acceptance scenario — must pass

```text
Complete Aetherion Story and Sunken Memories Story
Start Aetherion Replay (seed A) → clear encounters E1/E2, collect loot L1
Host switches Party to Sunken Memories → save Aetherion session
Start Sunken Memories Replay (seed B) → clear another encounter
Host returns to Aetherion → resume seed A, same generated plan,
E1/E2 stay cleared, L1 cannot be collected again, checkpoint restored
Restart Aetherion → new session/seed; Sunken Memories remains unchanged;
Story completion + character progression remain intact
Challenge defeated Storm Sovereign in Boss Replay → story stays complete
```

## 7. Multiplayer architecture

### Confirmed behavior

- Online co-op Party size 2–4. Host creates room; others join using Room Code; lobby lists members and Ready status; only Host starts.
- Host selects destination Realm. Whole Party follows; client cannot independently switch Realm while in Party, but may leave.
- Host authoritatively manages enemy/boss AI, spawn seeds, encounter progress, critical combat outcomes, shared objectives, validated loot/revive and Realm state.
- Synchronize player movement, combat, enemies, bosses, loot, quest/world progress, revive, scene transitions; difficulty scales with participating player count.
- Graceful disconnect handling and reconnect when session is still available. Cross-host save ownership, mismatched Story unlocks and host disconnect policy remain [TBD]. Do not claim automatic host migration.

### Transition flow [PROPOSED implementation]

```text
Host requests destination
  → Validate authority, unlock eligibility and transition state
  → Prevent overlapping transitions / new actions while transitioning
  → Save outgoing replay at safe snapshot
  → Host coordinates network scene load
  → Wait for participating clients to load / handle timeout
  → Restore destination session or create new authorized session
  → Host spawns world/enemies and synchronizes snapshot
  → Party resumes gameplay
```

- Use NGO-compatible network scene management and network object lifecycle. Client input sends intent; Host validates and resolves critical changes. Separate authoritative logic from presentation.
- Avoid duplicate spawning, network object ownership errors, repeated callbacks, late-join/reconnect state mismatch and local random divergence.
- [PROPOSED test defaults, pending approval] Host owns current world/replay save; client keeps separate personal progression; do not grant locked Story completion automatically when joining another Host. For a disconnected Host, end session gracefully rather than adding migration. Implement real reconnect only while live session exists; define exact rules before shipping. These are not finalized product decisions.
- Player count scaling formula, latency thresholds, timeout, eligibility policy and personal reward/progress reconciliation [TBD]. Do not guess production rules.

## 8. Save/load architecture [PROPOSED]

No custom DB. Prefer a small, versioned local save model using Unity persistent storage path, serialization and safe writes. The storage interface should permit replacement later without changing gameplay logic. Do not save scene object references directly. ScriptableObjects hold immutable authored definitions, not mutable per-player/runtime state.

| Data boundary | Contents |
|---|---|
| Player Progression | Character level/EXP/attributes, inventory, equipped weapons, upgrades, currencies/resources as defined |
| Story Progression | Realm unlocks, completed quests/objectives, story completion, boss first clears, replay unlocks |
| Realm Replay Sessions | Map by realmId: active/suspended/completed snapshot and plan, checkpoint, loot and encounter state |
| Runtime Party Session | Host/member identities, current Realm, network/session state, readiness and transition state (not a substitute for persistent save) |
| Settings | Volume, graphics, resolution, fullscreen, keybinds |

- [PROPOSED] `ISaveRepository`, versioned DTOs, validation, temp-file + replace/backup, atomic logical reward commit; handle missing/corrupt/old save without silently deleting data. Use JSON or another simple serialization approach compatible with project dependencies.
- On ordinary quit, flush supported progress. Crash recovery limited to last valid committed snapshot; do not promise recovery of unsaved gameplay.
- Reconnect must use stable player identity and host session state; never regrant consumed rewards from a client-supplied stale save. Local files are not a secure anti-cheat backend.

## 9. Suggested Unity project structure [PROPOSED]

Follow existing conventions if the project already has them. Do not create empty files/folders for every subsystem in the first task.

```text
Assets/
  _Somania/
    Scenes/                  # Bootstrap, Hub, realm/area scenes, test scenes
    Scripts/
      Core/                  # Bootstrap, game flow, shared contracts
      Player/                # Input, locomotion, camera, lock-on
      Combat/                # Actions, stats, stamina, hit/damage, skills
      AI/                    # Enemy AI, boss behaviors
      World/                 # Realm/Area/Room, checkpoint, interaction
      Encounters/            # Spawn pools, generation, runtime state
      Progression/           # Story, quests, character, unlock rules
      Items/                 # Loot, inventory, equipment, upgrades
      Replay/                # Session lifecycle, Boss Replay
      Persistence/           # Save DTOs, repository, versioning
      Multiplayer/           # NGO adapters, lobby/relay, transitions
      UI/                    # Menus, HUD, screens
      Audio/
    Data/                    # ScriptableObject definitions
    Prefabs/
    Art/
    Animations/
    Audio/
    Tests/                   # EditMode and PlayMode
Docs/                       # GDD, SRS, architecture, test notes
HANDOFF.md
```

Suggested boundaries (not mandatory class names): `RealmDefinition`, `AreaDefinition`, `RoomDefinition`, `EnemyDefinition`, `WeaponDefinition`, `EncounterPool`, `EncounterGenerator`, `RealmReplaySession`, `RealmReplayService`, `StoryProgressService`, `SaveRepository`, `PartySessionService`, `RealmTransitionService`.

- Pure C# for deterministic generation, unlock logic, save DTO validation and inventory rules where practical; MonoBehaviours for Unity runtime; NetworkBehaviours/adapters for network-specific operations.
- Use explicit dependencies and narrow interfaces. Avoid a single giant GameManager, excessive singleton/service locator usage, unnecessary abstraction frameworks or per-frame allocations. Avoid rewriting gameplay separately for solo/co-op.
- Keep gameplay IDs stable across renames; prefer data-driven authored definitions. Preserve .meta files and asset GUIDs. Git ignore generated Unity directories (Library, Temp, Logs, Obj, build output); track Assets, Packages, ProjectSettings. Check existing Git LFS policy before adding large binary assets.

## 10. UI, audio and settings

- HUD: HP, stamina, EXP, level, active weapon, skill cooldown, boss HP, teammate status, interaction prompt.
- Menus: main, pause, room creation/join, lobby/ready, inventory, equipment, character status, quest, map, settings, game result.
- Realm selection UI: locked/story/replay availability, suspended replay progress, Resume / Restart, Boss Replay; in co-op Host-only controls, client view read-only where appropriate.
- BGM/SFX, volume, graphics settings, key binding, resolution/fullscreen. Understandable controls and tutorial.

## 11. Implementation roadmap (recommended, not current completion status)

| Milestone | Deliverable | Exit condition |
|---|---|---|
| M0 — Audit & foundation | Repo audit, Unity/URP compatibility, source control, existing prototype assessment, test scene | Project opens/compiles when Editor available; baseline documented |
| M1 — Network-ready movement | Reuse/refine controller, camera, input, health/stamina; establish minimal NGO host/client smoke test | Solo + two-player movement in test scene; ownership and authority correct |
| M2 — Combat & AI slice | Light/heavy/block/dodge/skill framework, weapon slots, one test enemy and loot | One encounter playable solo and co-op; host validates outcomes |
| M3 — World & progression | Hub/Realm/Area/Room definitions, basic quest, checkpoints, inventory, save DTOs | Two greybox Realm IDs with valid checkpoints and independent progression |
| M4 — Replay proof | Authored story encounters, seeded pools, suspend/resume/restart, Boss Replay unlock | Acceptance scenario in section 6 passes (placeholder content allowed) |
| M5 — Lobby & transitions | Lobby/Relay room code, ready/start, host-controlled transition, synchronization, reconnect handling | Two to four clients can play and switch realms; same seed/state and no duplicated rewards |
| M6 — Content | Six Areas, six common types, two elites, two 2-phase bosses, linked story/NPC/quests | Playable story end-to-end; both realms replayable |
| M7 — Polish & release | UI/audio/tutorial/settings, balancing, test matrix, optimization, Windows build and documentation | Core acceptance tests pass; performance measured on agreed target hardware |

Do not delay network validation until all gameplay content is built. Use placeholder greybox scenes and test prefabs before investing in art. Resolve high-risk save/replay/transition interactions early. Lobby/Relay integration may be started earlier if required to prove network behavior. Work in small PR-sized increments with a verifiable exit condition.

## 12. Acceptance and testing checklist

- [ ] Editor import and C# compilation with no introduced errors; existing tests still pass.
- [ ] Solo controls/camera/lock-on, combat, stamina, weapon switch (max 2 equipped), stats and death work.
- [ ] Item level is room-based; random loot and pickup validation; no duplicate reward on retry/resume.
- [ ] Story 1 completion unlocks Story 2 and Aetherion Replay; Story 2 completion unlocks its Replay; boss replay does not reset story.
- [ ] Same seed/plan resumes; new session can vary encounters; no invalid spawn points; fixed map geometry.
- [ ] Both replay sessions survive realm switch and normal quit/reload; restart affects only selected realm; cleared encounters and loot remain resolved.
- [ ] Echo Shrine save/rest/respawn, revive and team-wipe/resource recovery per approved rules.
- [ ] Two/three/four-player lobby, room code, ready/start, host-only Realm transition; non-host cannot change Party Realm independently.
- [ ] Host and clients see matching world/enemy/boss/loot/objective state; difficulty scaling tested for 2–4 players.
- [ ] Disconnect/reconnect, failed loads, invalid join codes, timeouts, duplicate messages; no accidental deletion of saved progress.
- [ ] Save versioning, missing/corrupt save handling and persistence after app restart.
- [ ] Windows standalone build, UX/settings and actual FPS measurements (target 60 FPS, hardware TBD).

Use EditMode unit tests for generation, unlock rules, inventory and save-state logic; PlayMode/integration tests for combat, scenes, checkpoint/replay; multi-instance network tests for NGO and Lobby/Relay flows. If Editor/UGS credentials/network access are unavailable, document exactly which checks were not run and supply manual test steps.

## 13. Non-functional requirements and final deliverables

- Responsive controls, readable feedback, consistent UI; stable 2–4 player gameplay, latency/error handling and validated critical state; accurate persistence; modular, readable reusable code.
- Target 60 FPS on defined Windows PC hardware (TBD); use Unity Profiler and measured results instead of claiming untested performance.
- Windows playable build, full source, GDD, SRS, system architecture, test report, installation guide, user manual, final report, demonstration video.
- Use only licensed assets and record attribution/license where needed.

## 14. Open decisions / out of scope

Do not treat unanswered details as permission to invent committed features. Proceed using reversible placeholders and explicitly log assumptions; ask project owner when a decision blocks the next implementation.

| Unresolved | Notes |
|---|---|
| Repository baseline | Actual controller/camera/combat, scenes, packages, assets, Unity patch |
| Content | Sunken Memories area/enemy/boss names; Aetherion enemy/elite names; unique boss mechanics; final quest/dialogue/story details |
| Combat & economy | Weapon categories/skills/combos, damage/stamina formulas, rarity, loot stats/drop rates, reward ownership, first-clear/replay rewards |
| Death/checkpoint | Resource loss/recovery, revive timing, mid-encounter death/respawn rules |
| Replay persistence | Exact safe snapshot boundaries, partial encounters, save format, completion criteria |
| Co-op | Save ownership across hosts, mismatched unlocks, reward reconciliation, host loss/reconnect, difficulty scaling and network thresholds |
| Performance | Target hardware and measured test conditions |
| Production | Team assignments, schedule, administrative fields, Vietnamese project title |

Not planned unless separately approved: Realm 3+, custom backend/database, persistent online economy/account shop, PvP, MMO/open world, fully procedural geography, armor system, host migration, swimming/underwater combat, complex replay difficulty tiers. Optional ideas must not expand the Capstone deliverable automatically.

## 15. Instructions for Codex — first task

**Start here; do not implement all milestones immediately.**

1. Read this file and any existing `AGENTS.md`, README and repository instructions. Inspect repo without destructive changes; identify actual project state and existing usable systems.
2. Summarize baseline: Unity version, pipeline, packages, scenes/prefabs, movement/combat/input, networking, persistence and test setup. Mark each as verified, partial, absent or unknown. Report blockers.
3. Propose a short implementation plan aligned with M0/M1, naming files to add/change and how to verify. Prefer the smallest incremental change with working gameplay or tests; reuse working prototype. If scope-changing decisions are needed, ask before implementing those changes.
4. Execute safe foundation work that is feasible in current environment: fix/prepare minimal project foundation, preserve existing assets, add appropriate tests/docs, and establish one small testable milestone. Do not introduce a dependency simply because this file proposes one.
5. Run available checks. If Unity Editor is unavailable, state that compilation/PlayMode/build are not verified and provide exact Editor steps. Do not manufacture logs or screenshots.
6. End with: changes made; files touched; tests actually run/results; remaining blockers/TBDs; next smallest task. Keep comments/identifiers in English; explanation to project owner may be Vietnamese.

**Definition of done for each task:** scoped diff, no unnecessary rewrites, documented assumptions, acceptance criteria, reproducible verification steps, and preservation of confirmed design. Do not mark a feature implemented until there is code/content and evidence appropriate to its stage.

---

Source baseline: SOMANIA_Capstone_Project_Register_Font.docx (6-page register) and confirmed project decisions in the design conversation. Technical class names, folder layout, milestone order, save schema and provisional policies in this handoff are implementation suggestions, not verified repository facts.
