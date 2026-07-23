# BasketWar Technical Architecture

**Document status:** Target architecture
**Last updated:** 2026-07-23
**Unity editor:** 6000.5.4f1
**Primary target:** Universal macOS (`arm64` + `x86_64`)

This document defines the implementation boundaries for the product contract in `Docs/GAME_DESIGN.md`. It separates current repository facts from target architecture: packages and systems described as **target** are not considered installed or complete until repository configuration and executable tests prove them.

`Docs/CARD_CATALOG.md` owns card names, parameters, tiers, and counterplay. It is subordinate to locked product rules in `Docs/GAME_DESIGN.md` and to security/authority invariants in this document.

## 1. Architectural Goals

- Use one authoritative match simulation for offline AI, online 1v1, and online 2v2.
- Keep gameplay rules independent of Unity presentation and transport details.
- Make all competitive outcomes host/server authoritative.
- Permit responsive local movement and aiming through client prediction and reconciliation.
- Represent gameplay content as validated, versioned data rather than prefab-specific constants.
- Make the visual stack replaceable without changing match rules.
- Support deterministic test inputs even though Unity physics itself is not cross-machine deterministic.
- Fail explicitly on network loss or invalid content instead of freezing or silently diverging.

## 2. Platform And Technology Decisions

| Area | Target decision | Evidence required before calling it implemented |
| --- | --- | --- |
| Editor | Unity 6000.5.4f1 | `ProjectSettings/ProjectVersion.txt` |
| Rendering | Universal Render Pipeline, 3D court, sprite-over-3D characters | Package manifest, render-pipeline asset, representative scene |
| Input | Unity Input System with generated action wrapper | Manifest, input actions asset, keyboard and DualSense tests |
| Networking | Netcode for GameObjects (NGO) | Manifest, runtime network bootstrap, multiplayer tests |
| Services | Unity Multiplayer Services sessions plus Relay | Manifest, service initialization, successful join-code playtest |
| Authentication | Anonymous Unity Authentication for first-run private sessions | Manifest and runtime sign-in test |
| Navigation | NavMesh-based 3D traversal with soft-lane costs and local steering | Package/configuration plus navigation tests |
| UI | UI Toolkit or uGUI behind presenter interfaces; choose once during prototype | Scene and assembly evidence |
| Testing | Unity Test Framework, EditMode domain tests, PlayMode integration tests | Test assemblies and passing CI reports |
| Build | Universal macOS application | Build profile and `lipo -info` verification |
| Unity MCP | Official Unity MCP if account access exists | Connected capability check; not required to build or test |

No game rule may depend directly on Relay, Authentication, scene objects, input device types, or a specific UI framework.

## 3. Runtime Topology

### 3.1 Online

The initial online release uses a listen-server topology:

- One player creates an MPS session.
- The creator starts an NGO host and allocates Relay.
- Other players join through a private code and connect as NGO clients.
- The host owns the authoritative simulation, AI, match clock, random seed, and game state.
- A session supports two clients for 1v1 or four clients for 2v2.

This topology is suitable for private play but is not cheat-proof against a malicious host. Ranked competition and dedicated authoritative servers are outside the first release.

### 3.2 Offline

Offline mode creates an in-process authoritative server without Relay or Unity service sign-in. Human input and AI commands feed the same validation, command, simulation, and event path used online. Offline mode must not maintain a second set of gameplay rules.

### 3.3 Host loss

NGO over Relay does not automatically make seamless host migration safe. For the first release:

- A non-host player disconnect begins a bounded reconnect window and immediately hands its hero slot to AI.
- Reconnection may reclaim the same authenticated slot if the match and reconnect token are valid.
- If the player does not return, AI controls that slot through match end.
- Host loss ends the live match for all remaining clients with an explicit **No Contest — Host Disconnected** result and a route back to the party.
- No client may hang indefinitely in a loading or gameplay state.

Host migration may replace this policy only after a verified, state-complete migration implementation exists.

## 4. Authority Boundaries

### 4.1 Trust model

Clients send **intent**, never results. The authority recalculates or validates every competitive consequence.

| State or action | Authoritative owner | Client responsibility |
| --- | --- | --- |
| Match phase and clock | Server | Display synchronized state |
| Team membership and readiness | Server/session host | Request a team and ready state |
| Hero movement | Server, with owner prediction | Send input samples; predict and reconcile |
| Aim and mode change | Server | Send intent; render immediate local feedback |
| Shot charge and release quality | Server | Send press/release input timestamps |
| Shot zone, block, make/miss, score, cash | Server | Predict cosmetics only |
| Ball flight and basket resolution | Server | Interpolate; render trails and feedback |
| Health, damage, knockouts, status effects | Server | Predict animation only |
| Per-hero deck order, hand, discard, cash, and costs | Server | Display the local hero's private economy and allowed team-visible summaries |
| Card purchase, deployment, upgrade | Server | Request card id and legal target/position |
| Fighter, shooter, defender, and hero AI | Server | Interpolate state |
| Randomness | Server-owned seeded stream | Never submit random outcomes |
| Match result | Server | Acknowledge and display |
| Local camera, input glyphs, accessibility visuals | Client | Full local ownership |

### 4.2 Command validation

Every gameplay command includes player slot, monotonically increasing sequence number, intended simulation tick, action id, and the minimum action payload. The server rejects commands that are:

- From an unauthenticated or wrong player slot.
- Duplicated, stale beyond tolerance, or implausibly far in the future.
- Illegal in the current match or hero state.
- Outside resource, cooldown, range, deployment, team, or fighter-cap constraints.
- Built from a content version different from the session's locked catalog hash.

Rejected commands return a machine-readable reason so UI can recover without guessing.

## 5. Simulation Model

- The target authoritative simulation rate is 30 ticks per second; rendering remains frame-rate independent.
- Match time, card durations, status effects, shot windows, and cooldowns use authoritative tick time.
- Visual tweens, camera motion, particles, and UI use presentation time and never determine outcomes.
- FixedUpdate physics can support collision and movement, but cross-client outcome agreement comes from server snapshots rather than assuming PhysX determinism.
- Random outcomes use named server-owned streams derived from the match seed, so tests can reproduce a sequence without exposing future rolls to clients.
- A late-joining or reconnecting client receives a full snapshot before incremental events.

## 6. Planned Project Layout And Assemblies

```text
Assets/BasketWar/
  Art/
    Characters/
    Court/
    Cards/
    UI/
    VFX/
  Audio/
  Content/
    Cards/
    Fighters/
    Wildcards/
    Balance/
  Input/
  Prefabs/
  Scenes/
  Scripts/
    Core/
    Gameplay/
    AI/
    Networking/
    Presentation/
    Infrastructure/
    Editor/
  Tests/
    EditMode/
    PlayMode/
```

Planned assembly dependency direction:

| Assembly | Responsibility | May depend on |
| --- | --- | --- |
| `BasketWar.Core` | IDs, ticks, commands, events, pure rules, shared data contracts | BCL and minimal Unity math types |
| `BasketWar.Gameplay` | Authoritative match model, scoring, combat, cards, balls, units | `Core` |
| `BasketWar.AI` | Legal command producers for heroes, defenders, shooters, fighters | `Core`, `Gameplay` |
| `BasketWar.Networking` | NGO replication, MPS/Relay session adapters, reconnect flow | `Core`, `Gameplay`, NGO/service packages |
| `BasketWar.Presentation` | MonoBehaviours, animation, VFX, UI, audio, camera | `Core`, read-only gameplay views |
| `BasketWar.Infrastructure` | Persistence, content loading, platform/build adapters | `Core` |
| `BasketWar.Editor` | Validators, importers, build tooling | Runtime assemblies as needed; Editor only |
| `BasketWar.Tests.EditMode` | Pure rule and content tests | Runtime assemblies |
| `BasketWar.Tests.PlayMode` | Scene, input, AI, network, and integration tests | Runtime assemblies and test framework |

Rules:

- `Core` and `Gameplay` do not reference `Presentation`, NGO, Relay, service SDKs, or Editor APIs.
- `Presentation` cannot mutate authoritative state directly.
- Editor code lives in Editor-only folders and assemblies.
- Third-party packages are referenced through a narrow adapter assembly where practical.
- Avoid a global service locator. Scene composition roots construct and bind explicit interfaces.

## 7. Scene And State Flow

Target scenes:

1. **Bootstrap** — persistent service initialization, configuration, input, logging, and transition recovery.
2. **Frontend** — profile, settings, deck builder, offline setup, online party/join code, and controller navigation.
3. **Arena** — full court and match presentation; loaded after session content validation.
4. **Results** — may be a frontend state rather than a separate scene; consumes the signed match result.

Target state machine:

```mermaid
stateDiagram-v2
    [*] --> Boot
    Boot --> Frontend
    Frontend --> OfflineSetup
    Frontend --> OnlineParty
    OfflineSetup --> LoadingMatch
    OnlineParty --> LoadingMatch: all slots ready
    LoadingMatch --> Countdown: content hashes and clients ready
    Countdown --> Playing
    Playing --> Resolving: knockout or 00:00
    Resolving --> Results
    Results --> Frontend
    Playing --> Reconnecting: non-host disconnect
    Reconnecting --> Playing: player returns or AI takes over
    Playing --> NoContest: host disconnect
    NoContest --> Frontend
```

Scene loads do not define authority. The authoritative match state machine does.

## 8. Core Domain Model

Use stable, serializable IDs instead of GameObject references in authoritative data.

- `MatchId`, `PlayerId`, `TeamId`, `HeroSlotId`, `ActorId`, `BallId`, `CardInstanceId`, `ContentId`.
- `MatchState`: ruleset/version, tick, phase, remaining ticks, seed state, teams, result.
- `TeamState`: hero slots, score, shared army, fighter count, recruited shooter count, team wildcard lockouts, and rally target.
- `HeroState`: owner slot, mode, position, aim, base/max/current health, cooldowns, statuses, personal ball, and personal economy id.
- `HeroEconomyState`: cash, twenty-card deck, four-card hand, discard pile, and hero-owned fighter/recruit upgrade links.
- `BallState`: owner actor, phase, release zone/value, path, block state, resolution id.
- `UnitState`: content id, team, lane bias, target, health, statuses, upgrade level.
- `DefenderState`: defended hoop, paired attacking actor, assignment, cooldowns.
- `CardDefinition`: immutable content, type, cost, targeting, effect parameters, art/audio references.
- `MatchEvent`: immutable, uniquely identified gameplay fact used for replication and presentation.

Money and score are integer values. Health may use fixed-point or carefully bounded integer units; base hero health is exactly 100.

## 9. Basketball Pipeline

1. Owner sends `BeginPrimaryAction` while in basketball mode.
2. Server validates ball availability, movement state, cooldown, and legal court position; it records the charge-start tick.
3. Owner sends `ReleasePrimaryAction` with input sequence and observed tick.
4. Server clamps timestamp compensation to the measured connection window and calculates timing classification.
5. Server snapshots release position, derives the 1/2/3 shot zone, samples pressure, and creates the authoritative ball flight.
6. Defender AI may issue a legal contest/block action; collision and timing resolve on the server.
7. A made basket emits one idempotent `BasketScored` event carrying team, shooter, cash beneficiary, value, and resolution id.
8. The team score system and beneficiary's personal cash system each consume that event once and add the same integer value.
9. Ball recovery returns only the shooter's personal ball.

Perfect timing sets make probability to 100 percent but does not disable block collision. Clients may preview the meter and trajectory, but server classification and resolution win.

## 10. Combat And AI Pipeline

### 10.1 Hero combat

Combat input becomes validated commands with server-owned hit tests, cooldowns, damage, knockback, and status application. Presentation may pre-play local anticipation frames but reconciles on rejection.

Hero death emits an idempotent knockout event. The victory system checks remaining live hero slots on the defeated team; presentation cannot call match end directly.

### 10.2 Fighters and soft lanes

- A lane is a navigation preference and spawn/rally concept, not a collision boundary.
- Fighters select goals through role-specific utility scores: defend, attack nearby fighter, support ally, cross lane, or pressure a hero.
- Fighters prioritize opposing armies by default, then attack reachable opposing heroes once local resistance is overpowered.
- The server owns target selection and movement destinations.
- Pathfinding runs in budgeted batches; lightweight local avoidance runs more frequently.
- The hard active summoned-fighter cap is 24 per team.

### 10.3 Hoop defenders and shooter teammates

Each attacking hero slot and recruited shooter has one paired defender at its target hoop. Pairing is explicit server state, preventing double-spawn during reconnects or simultaneous recruitment.

AI shooters receive the same movement, timing, pressure, block, score, and recovery rules as human heroes. Difficulty may change input quality, never rule outcomes.

### 10.4 Opponent hero AI

AI produces the same command types accepted from humans. A layered utility planner chooses high-level intent—score, buy, deploy, fight, retreat—while bounded state machines execute movement and actions. Tests can replace the planner clock and random source.

## 11. Card And Content Architecture

### 11.1 Definitions

ScriptableObjects are authoring assets, not the authoritative runtime format. A build-time validator converts or indexes them into immutable definitions with:

- Stable content id and schema version.
- Card category, tags, cost, target rules, and effect parameters.
- Fighter stats and behavior profile where applicable.
- Addressable or direct presentation references.
- Localization keys.
- Validation constraints.

Network messages carry content IDs and small parameters, never serialized ScriptableObjects.

### 11.2 Runtime deck

The server owns each hero's deck order, personal four-card hand, discard, cash, and shuffle stream. A play request is an atomic transaction:

1. Validate hero ownership, card instance, personal cash, target, content version, summoner upgrade rights, shared team lockouts, and team caps.
2. Reserve and deduct cash.
3. Apply or schedule the card effect exactly once.
4. Move the instance to discard.
5. Draw one replacement.
6. Emit replicated events.

Any failure before commit leaves all six states unchanged.

### 11.3 Effect model

Wildcards and fighter cards use composable effect commands rather than card-name switch statements. Core effects include spawn, heal, damage, status, attribute modifier, hand operation, cash grant, revive, and timed rule override. Timed effects contain start and end ticks and are safely canceled at match end.

The League Legend is a BasketWar-owned content definition. Validation rejects known protected league/team terms in its metadata and shipping presentation.

## 12. Presentation And Art Pipeline

- The 3D court, hoops, collision, navigation, lights, decals, and shadow receivers live in world space.
- Characters use multidirectional sprite rigs or layered sprite renderers that select orientation relative to camera and aim.
- Sorting uses world position and explicit render layers; it must remain stable at lane crossings.
- Character art supports idle, move, attack/shot anticipation, release, hit, defeat, and signature states with readable timing.
- Normal/depth support, blob/contact shadows, rim lighting, particles, and decals integrate sprites into the 3D court.
- Procedural secondary motion may drive capes, accessories, weapon follow-through, and impacts, but authoritative hit timing comes from gameplay data.
- Generated source art, prompts/seeds where available, cleanup files, sprite sheets, licenses, and attribution are recorded in an asset provenance manifest.
- VFX budgets prioritize local hero, live shots, hero-threatening attacks, and wildcard telegraphs.

Camera, animation, and VFX subscribe to match events and read views. They never mutate score, damage, cash, or card state.

## 13. Input Architecture

One logical gameplay action map supports keyboard/mouse and DualSense. Code consumes actions such as `Move`, `Aim`, `Primary`, `Secondary`, `Dash`, `ToggleMode`, `Signature`, `Interact`, `Card1`–`Card4`, `Rally`, `Zoom`, and `Pause`; gameplay code never checks raw keys or controller button names.

- Device changes update glyph and aim-mode presentation without changing bindings.
- Rebindings persist per local profile.
- UI and gameplay maps are enabled explicitly by state.
- Input samples carry sequence and tick metadata before becoming online commands.
- Controller tests cover dead zones, simultaneous trigger/stick input, menu focus, disconnect/reconnect, and glyph switching.

## 14. Persistence And Versioning

Local persistence may store settings, bindings, accessibility preferences, deck lists, and cosmetic choices. It never stores authoritative online match cash, health, score, or result.

Every saved deck records a content catalog version. On load, missing or migrated content produces a repair screen rather than a null reference. Network sessions require matching gameplay catalog and protocol hashes before countdown.

No service credentials, signing certificates, private keys, or secrets belong in the repository.

## 15. Observability

Structured local logs should include session id, match id, tick, actor id, command sequence, event id, and rejection reason without including authentication tokens or personal data.

Development builds expose:

- Network RTT, packet loss, snapshot age, and reconciliation count.
- Simulation tick and frame rate.
- Active fighters, AI decision budget, and pathfinding budget.
- Shot timing classification, pressure sample, block resolution, and idempotency id.
- Card transaction and cap-rejection counters.

Release telemetry is opt-in where required and must be documented before collection.

## 16. Testing Strategy

### 16.1 EditMode

- Shot timing classification boundaries.
- Release-zone classification and 1/2/3 award mapping.
- Perfect-release and block precedence.
- Idempotent basket, damage, cash, knockout, and card events.
- Hero 100 HP initialization and health upgrades.
- Per-hero deck legality, four-card hand and cash isolation, transaction rollback, reshuffle, and summoner-owned duplicate upgrade rules.
- Fighter cap under simultaneous purchase commands.
- Defender pairing in 1v1, 2v2, recruitment, knockout, and reconnect cases.
- Ten-minute tiebreaker order.
- Every fighter and wildcard definition passes schema and reference validation.

### 16.2 PlayMode

- Full offline 1v1 and 2v2 match smoke tests.
- Four-client 2v2 join-code flow and complete match.
- Simultaneous personal-ball shots and independent recovery.
- Hero prediction/reconciliation under latency and packet loss.
- AI navigation across all three soft lanes and cross-lane pursuit.
- Non-host disconnect, AI takeover, reconnect, and host-loss no-contest flow.
- Keyboard-only, mouse, and DualSense gameplay/menu navigation.
- Scene transitions, repeated rematches, and teardown without leaked network objects.

### 16.3 Build and release

- Batch-mode compilation with zero errors.
- EditMode and PlayMode test reports stored as CI artifacts.
- macOS build launches on Apple Silicon.
- `lipo -info` proves both `arm64` and `x86_64`.
- Clean-user smoke test reaches frontend, plays an AI match, and exits safely.
- Online smoke test uses a release-like Relay environment.
- Provenance, third-party notices, MIT license, and content-count audits pass.

## 17. Performance Budgets

Initial targets, subject to evidence-based adjustment:

- 60 rendered frames per second at 1920×1080 on the agreed minimum supported Mac.
- No sustained authoritative tick overrun at 30 Hz.
- 24 summoned fighters per team plus heroes, up to three recruited shooters per team, and paired defenders.
- No managed allocations in steady-state per-tick fighter, shot, or snapshot loops.
- Bounded pooled VFX, projectiles, floating text, and audio voices.
- Peak memory and minimum Mac specification are set during the content-complete alpha after representative art is integrated.

Changing a target is allowed only with captured profiler evidence and no violation of the product contract.

## 18. Release And Repository

- The repository is licensed under MIT.
- Source, content manifests, notices, tests, and build configuration are versioned.
- Generated caches, local user settings, secrets, and build output are ignored.
- A tagged commit is the source of every public build.
- GitHub Releases hosts the universal macOS artifact and checksums.
- The release notes state signing/notarization status. A Developer ID certificate is required for a frictionless notarized public build; without it, the build must be labeled unsigned/ad-hoc and include honest launch guidance.

## 19. Architecture Acceptance Gates

- **AR-001:** `Core` and `Gameplay` compile without references to Presentation, NGO, Relay, Authentication, or Editor assemblies.
- **AR-002:** Offline and online modes pass the same authoritative rule test suite.
- **AR-003:** Modified clients cannot directly set score, cash, health, card result, shot quality, AI outcome, clock, or victory state through any public network message.
- **AR-004:** Duplicate or replayed shot, basket, card, damage, and knockout messages are idempotent.
- **AR-005:** One host and three clients complete a 2v2 match with a single agreed result under the supported latency envelope.
- **AR-006:** A late snapshot or reconnect restores heroes, balls, units, defenders, decks, effects, tick, and clock without double-spawning actors or replaying rewards.
- **AR-007:** Host loss reaches a no-contest screen on every remaining client within a bounded timeout.
- **AR-008:** Every shipping card and fighter has a stable content ID, valid schema, presentation references, and automated behavior coverage.
- **AR-009:** Gameplay remains fully operable when presentation-only VFX, camera shake, or audio is disabled.
- **AR-010:** The universal macOS build and tagged Git source pass the release checks in section 16.3.

## 20. Change Authority

Product-owner locked decisions are listed in `Docs/GAME_DESIGN.md` and cannot be weakened by an architecture shortcut. In particular, network difficulty, package availability, or build complexity is not authority to remove 2v2, AI, content minimums, supported inputs, or the universal macOS target.

Engineering owns implementation details that preserve the contract, including assembly granularity, serialization format, UI framework choice, tick rate after profiling, prediction strategy, pooling, and CI layout.

The following require a written architecture decision record and product-owner approval because they change product risk or behavior:

- Replacing private join-code Relay sessions with another service.
- Moving from listen server to dedicated server or peer-to-peer authority.
- Removing client prediction or accepting client-authoritative competitive outcomes.
- Changing host-loss policy in a way that assigns a win or loss.
- Adding tracking, accounts beyond service necessity, monetization, or licensed content.
- Dropping a target architecture, input scheme, mode, or first-release feature.
