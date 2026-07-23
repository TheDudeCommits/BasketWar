# Unity Project Context

This file records the verified state of the BasketWar repository. Re-check it
after material package, scene, assembly, networking, or release changes.

<!-- unity-onboarding:generated:start -->

## Project summary

- Root: `/Users/amir/Documents/BasketWar`
- Unity: **6000.5.4f1** (`d550df8bd089`)
- Product version: **0.1.0 alpha**
- License: MIT
- Primary release: universal macOS (`arm64` + `x86_64`)
- Build scenes: `Boot` → `MainMenu` → `Arena`
- Product contract: `Docs/GAME_DESIGN.md`
- Architecture contract: `Docs/ARCHITECTURE.md`

## Verified implementation

- URP 17.5.0 is configured in Graphics and the active Quality tier.
- The new Input System is active. Runtime-created bindings cover
  keyboard/mouse and DualSense-style gamepad controls.
- `Assets/BasketWar` contains first-party Core, Gameplay, Runtime,
  Networking, Presentation, Bootstrap, Build, Editor, and test assemblies.
- The generated Arena contains a full court, two hoops, spawn markers, three
  soft lanes, defenders, lighting, a follow camera, and an offline match
  composition root.
- Offline 1v1 composes deterministic match/team/deck state, shooting,
  scoring/cash, combat, AI, fighter spawning, wildcards, recruits, hero
  progression, and the live four-card HUD.
- The runtime catalog includes 18 fighters, 18 wildcards, three recruits, and
  two hero developments. The generated card-art library indexes 41 paintings.
- Local and rival motors are constrained to the court and recover below-floor
  bodies to their team spawn.
- NGO, Unity Transport, Authentication, Multiplayer Services Sessions, and
  Relay are integrated in `BasketWarSessionCoordinator`.
- Private online session creation/join and 1v1/2v2 capacity selection are
  implemented as experimental infrastructure. Arena gameplay is not yet a
  complete authoritative replicated simulation, and true 2v2 actor spawning
  is not complete.

## Packages of note

| Package | Version | Current use |
| --- | --- | --- |
| URP | 17.5.0 | Configured renderer, materials, cameras, and lighting |
| Input System | 1.20.0 | Runtime keyboard/mouse/gamepad actions |
| Netcode for GameObjects | 2.13.0 | Session/network manager groundwork |
| Multiplayer Services | 2.3.0 | Authentication, Sessions, Relay flows |
| Multiplayer Play Mode | 2.0.2 | Multi-client development tooling |
| Multiplayer Tools | 2.2.9 | Network diagnostics dependency |
| AI Navigation | 2.0.14 | Available; current prototype uses soft lanes |
| Cinemachine | 3.1.7 | Available; current follow camera is first-party |
| Unity Test Framework | resolved 1.7.0 | EditMode and PlayMode suites |
| Unity AI Assistant | 2.11.0-pre.2 | Official MCP package installed |

The official Unity AI/MCP relay package is installed and Codex is configured
with this project path. Batch-mode editor launches can emit relay connection
warnings when another local relay owns the expected port; command-line
generation, tests, and builds remain the release authority.

## Assemblies and ownership

- `BasketWar.Core`: deterministic domain state and rules; no Unity runtime
  dependency.
- `BasketWar.Gameplay`: shot/economy orchestration over Core.
- `BasketWar.Runtime`: player, camera, basketball, combat, cards, and AI
  MonoBehaviours.
- `BasketWar.Networking`: Unity Services, Sessions/Relay, NGO lifecycle.
- `BasketWar.Presentation` and `BasketWar.Presentation.Arena`: frontend and
  live match HUD/composition.
- `BasketWar.Bootstrap`: scene contracts and persistent startup.
- Editor/build assemblies own disposable scene, prefab, material, art-library,
  and universal macOS generation.
- EditMode and PlayMode test assemblies own regression coverage.

Keep authoritative rules in Core/Gameplay. Presentation reads state and emits
intent. Network clients must never submit authoritative outcomes.

## Validation evidence

Verified locally on 2026-07-23:

- 46 EditMode/domain tests passed.
- Functional generated-Arena PlayMode smoke passed, including card hand,
  shot lifecycle, camera frustum, floor support, court clamp, and fall recovery.
- GPU-backed Arena opening/five-second visual stability smoke passed.
- Universal macOS player build succeeded.
- The app executable and four shipped dylibs contain both `arm64` and `x86_64`.
- The release ZIP passed SHA-256 verification.
- The ad-hoc app signature passed strict verification after clean extraction.

Not yet proven:

- Production-authoritative online gameplay.
- True four-client 2v2 gameplay.
- DualSense hardware-specific behavior.
- Intel Mac hardware execution.
- Developer ID signing and Apple notarization.

## Important constraints

- Preserve locked rules in `Docs/GAME_DESIGN.md`.
- Use Unity 6000.5.4f1.
- Keep all visual identity original; do not imitate protected characters,
  athletes, teams, leagues, or another game's exact style.
- Keep generated-art provenance and any third-party font/audio notices.
- The guest scoring hero is the fictional **League Legend**.
- Do not version `Library/`, `Logs/`, `Temp/`, `obj/`, `UserSettings/`,
  artifacts, credentials, or signing material.
- Treat online and 2v2 as incomplete until authoritative multi-client tests
  prove them.

<!-- unity-onboarding:generated:end -->
