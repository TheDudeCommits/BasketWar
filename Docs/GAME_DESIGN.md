# BasketWar Game Design

**Document status:** Approved product contract
**Last updated:** 2026-07-23
**Target release:** First polished macOS release
**Audience:** Design, engineering, art, audio, QA, and future AI-assisted development

`Docs/CARD_CATALOG.md` is the canonical detailed content and launch-balance catalog. This document owns product intent and locked behavior; if the catalog conflicts with a locked rule here, this document wins until the conflict is explicitly resolved.

## 1. High Concept

BasketWar is a real-time 2.5D fantasy-sports arena game in which basketball scoring funds an army. Human-controlled heroes shoot on the opponent's hoop, summon fighters from a constructed deck, switch into direct combat, and try to eliminate the opposing team's heroes before the ten-minute clock expires.

The game supports:

- Offline matches against AI.
- Online private matches using join codes.
- One-versus-one and two-versus-two team formats.
- Keyboard and mouse and DualSense/PlayStation-style controllers.

The first release is a polished, complete match experience rather than a ranked live-service game.

## 2. Creative Direction

### 2.1 Visual identity

The locked visual direction is an original, dramatic retro fantasy-sports look:

- Painterly, inked characters with bold silhouettes and expressive poses.
- High contrast, saturated team colors, theatrical arena lights, and magical sports spectacle.
- Slightly gritty but energetic; no gore.
- Multidirectional 2D character sprites presented in a real 3D court.
- Dynamic 3D lighting, shadows, particles, camera depth, and procedural secondary animation.
- A landscape, player-following isometric camera with tactical zoom and a minimap.

The work may evoke the intensity and readability of modern isometric action games, but it must not reproduce Hades characters, compositions, UI, logos, environments, or its exact visual language. The reference video informs the red-versus-blue arena framing, full-court battlefield, card-choice energy, and autonomous army clashes only. Its portrait layout, fixed top-down camera, chibi treatment, and modal two-card draft are not part of BasketWar.

### 2.2 Asset provenance

- Every character, court element, card illustration, icon, effect, and animation is original to BasketWar.
- Image-generation output may be used as source artwork, then cleaned, separated, rigged, animated, and integrated by the project team.
- Procedural meshes, materials, shaders, particles, and camera effects authored inside the project are permitted.
- Third-party visual asset packs are not permitted.
- An open-license UI font and properly licensed or CC0 sound effects and music are permitted, with attribution and license records.
- Real leagues, teams, athletes, jerseys, logos, names, and likenesses are prohibited unless separately licensed.
- The special scorer is the fictional **League Legend**, never an NBA player or recognizable real athlete.

## 3. Design Pillars

1. **Score to command.** Basketball skill creates the cash that powers the army.
2. **Fight or shoot.** Switching modes is a meaningful real-time choice, not a menu transition.
3. **Readable chaos.** Large army clashes remain legible through silhouettes, team colors, soft lanes, and restrained effects.
4. **Counterplay everywhere.** A strong shot can be contested, a strong army can be flanked, and a wildcard has a clear answer or expiry.
5. **Fast competitive stories.** Every match resolves in ten minutes or sooner and creates visible momentum swings.

## 4. Match Formats

### 4.1 One-versus-one

- One human hero per team online, or one human versus one AI hero offline.
- Each attacking side is opposed by one baseline hoop defender.
- Each hero owns a deck, hand, and cash pool; with one hero per team these are also the team's only economy.

### 4.2 Two-versus-two

- Two human heroes per team online.
- For an offline 2v2 practice match, the local human may fill open hero slots with AI.
- Team heroes share score, army, fighter cap, wildcard lockouts, and win state.
- Each human or AI hero slot owns its own twenty-card deck, four-card hand, and cash pool. A teammate cannot spend or redraw another hero's cash or hand.
- Each human hero has an independent basketball.
- Each attacking side is opposed by one hoop defender per human hero, so a 2v2 match begins with two defenders guarding each target hoop.
- A team is eliminated only when all of its human or hero-slot occupants have been knocked out.

### 4.3 AI shooter teammates and defender scaling

- A team may recruit up to three AI shooter teammates in addition to its hero slots.
- Each recruited shooter has an independent basketball and can earn team score and cash.
- Cash earned by a recruited shooter is credited to the hero who purchased that recruit.
- Each recruited shooter immediately adds one AI defender to the opposing hoop that the recruiting team attacks.
- Defender count against a team is therefore:

  `active hero slots on the attacking team + recruited AI shooters on that team`

- Losing or dismissing a recruited shooter removes its paired defender only after neither actor is involved in a live shot sequence.

## 5. Arena And Camera

- The arena is one complete regulation-inspired basketball court with two hoops.
- Each team attacks the opponent's guarded basket and protects the basket behind its own baseline.
- Fighters spawn from their team's sideline deployment area.
- Three soft navigation lanes—left, center, and right—guide army flow without creating invisible walls. Fighters may cross lanes to pursue targets, avoid hazards, heal allies, or obey rally orders.
- The camera follows the local hero from an isometric angle, preserves the attacking direction on screen, supports bounded tactical zoom, and never hides a live shot meter.
- A minimap shows heroes, hoops, defenders, major fighter groups, and urgent objectives without revealing hidden information.

## 6. Core Match Loop

1. Enter a lobby or choose an offline AI difficulty.
2. Select a legal twenty-card constructed deck.
3. Load into the full court with four cards in hand, base heroes, and base defenders.
4. Move, create a shooting opportunity, and hold/release the shot input.
5. Earn team score and the same amount of personal cash for a made basket.
6. Spend personal cash from the live four-card hand to deploy fighters, recruit shooters, develop the hero, or activate wildcards.
7. Toggle into fighting mode to attack enemy troops or heroes directly.
8. Destroy the enemy army's momentum and knock out every opposing hero, or win on the clock tiebreakers.

Cards, deck inspection, and deployment never pause an online match.

## 7. Basketball System

### 7.1 Personal basketballs

- Every hero and recruited AI shooter owns an independent ball.
- Multiple actors may dribble, shoot, and score simultaneously.
- A ball cannot be stolen into another actor's possession in the first release.
- Basketball-mode movement automatically dribbles while the ball is available.
- After a made, missed, or blocked shot resolves, the owner's ball returns through a short, readable recovery sequence.

### 7.2 Shot input

- Hold the primary action to start the timing meter.
- Release to lock timing and attempt the shot.
- The authoritative shot evaluation considers timing, shot zone, movement, distance, defender pressure, line of sight, and a server-owned random roll.
- A perfect release is a guaranteed make unless the shot is physically blocked or invalidated before the ball reaches the hoop.
- Less accurate releases have progressively lower make probability.
- The UI must distinguish early, slightly early, perfect, slightly late, and late releases.

### 7.3 Shot zones and rewards

| Shot | Spatial rule | Team score | Shooter/purchaser cash |
| --- | --- | ---: | ---: |
| Layup or dunk | Valid close-range finish volume | 1 | 1 |
| Mid-range | Inside the three-point boundary and outside the finish volume | 2 | 2 |
| Three-pointer | Valid release beyond the three-point boundary | 3 | 3 |

The release position determines the value. Landing position, animation drift, or a later collision must not change it.

### 7.4 Defenders

- Defenders are AI-controlled basketball specialists assigned to a hoop.
- They position between a shooter and the rim, close space, contest releases, and attempt readable blocks.
- Defender reaction and reach have telegraphs and cooldowns; defenders must not create unavoidable blocks.
- Defenders are not part of either team's fighter cap.
- Exact collision, vulnerability, and crowding values are tuning variables; the one-for-one scaling rule is locked.

## 8. Hero Combat

- Every hero starts with **100 maximum health** and one life.
- A hero can toggle instantly between basketball mode and fighting mode, subject only to short anti-cancel recovery windows.
- The launch hero has one competitively identical kit on both teams:
  - Light attack.
  - Heavy attack.
  - Dash with brief defensive utility.
  - Signature ability.
  - Mode switch.
- Heroes may damage enemy fighters and opposing heroes while in fighting mode.
- A hero at zero health is knocked out and cannot respawn during that match.
- Hero development cards increase both current and maximum health for the remainder of the match. The initial catalog provides **Captain's Conditioning** and **Ironheart Contract**, with a tuning-default hard cap of 160.
- Cosmetic presentation may differ by team, but hitboxes, frame data, movement, health, and abilities remain symmetrical.

## 9. Win, Loss, And Match Clock

- A match lasts ten minutes.
- A team wins immediately when every opposing hero is knocked out.
- In 1v1, one hero knockout ends the match.
- In 2v2, a knocked-out hero spectates while the surviving teammate may continue.
- At `00:00`, the server resolves the result in this order:
  1. Greater aggregate remaining hero health.
  2. Greater basketball score.
  3. If both remain exactly tied, a draw.
- Cash, army size, damage dealt, and card value are not tiebreakers.

## 10. Cards And Economy

### 10.1 Deck rules

- Each hero brings a constructed twenty-card deck.
- Each hero has a personal four-card hand and personal cash pool.
- Playing a card spends its listed cash cost and immediately draws the next card.
- A played card enters the discard pile. When the draw pile is empty, the server shuffles the discard pile using a server-owned seed.
- Card play is real time and does not pause gameplay.
- There is no modal two-card draft.
- Fighter cards are deployed from valid locations along the team's sideline.
- Fighters join the shared team army, but only their summoner may spend a duplicate fighter card to upgrade the matching live unit or formation.
- Fighters prioritize and must clear opposing fighters before targeting a hero. A bare hero becomes a valid troop target only when the attacking team controls at least four living fighter slots, preventing a single opening card from causing an immediate knockout.
- A team may have at most 24 active summoned fighters. Cards that would exceed the cap remain in hand and show a clear reason they cannot be played.
- A rally command can retarget the team's fighters without direct unit-by-unit control.
- Team-wide wildcards use a short shared activation lockout in 2v2 so teammates cannot create an unreadable unanswerable chain.

Cash values, card costs, cooldowns, unit statistics, copy limits, and shuffle details are balancing data rather than fixed product decisions.

### 10.2 Fighter catalog

The first complete content set contains at least the following 18 original fighter types:

| Fighter | Primary battlefield role |
| --- | --- |
| Swordsman — Hardwood Vanguard | Reliable melee frontline |
| Archer — Pennant Longbow | Long-range single-target pressure |
| Mage — Neon Sigil Caster | Ranged area damage |
| Healer — Rosewater Physic | Sustained allied recovery |
| Giant — Backboard Colossus | Slow, high-health tank and formation breaker |
| Rimguard Sentinel | Directional shield protection |
| Fastbreak Lancer | Mobile dive and backline pressure |
| Baseline Shade | Fragile phasing assassin |
| Glassboard Alchemist | Armor and healing debuffs |
| Shotclock Artificer | Long-range siege with a vulnerable minimum range |
| Chain Netter | Single-target control |
| Victory Drummer | Mobile tempo support |
| Lantern Monk | Anti-control and anti-magic support |
| Cinder Hound Pack | Fast multi-body swarm |
| Backcourt Falconer | Reveal and focus-fire support |
| Paintshaper | Terrain and zone control |
| Overtime Revenant | Attrition bruiser with one telegraphed revival |
| Rune Referee | Anti-ability controller |

Every fighter needs a readable silhouette, at least one counter, a team-color treatment, and distinct attack, hit, movement, defeat, and ability tells.

### 10.3 Wildcard catalog

The first complete content set contains at least the following 18 original wildcards:

| Wildcard | Locked intent |
| --- | --- |
| Ironwall Call-Up | Adds one temporary extra defender to the allied hoop |
| Gold-Rim Rhythm | The purchaser's valid shots cannot miss for at least 10 seconds; legal blocks still work |
| Halftime Hymn | Heals all living allied fighters |
| The League Legend | Summons an original fictional superstar scorer for a tuned duration |
| Thunderclap Timeout | Stuns all enemy fighters after a global warning |
| Lead-Laced Sneakers | Slows one opposing hero for exactly 5 seconds |
| Double-Purse Pennant | Doubles the cash, but not score, from the purchaser's next timely made basket |
| Brass Tempo | Temporarily increases allied fighter movement and attack speed |
| Crooked-Rim Hex | Temporarily narrows enemy human shooters' perfect-release windows |
| Bench Bell | Replaces the purchaser's four-card hand |
| Chalkline Gate | Repositions a bounded allied fighter group on the team's half |
| Backboard Bastion | Creates a temporary projectile-blocking barrier that does not affect basketballs |
| Clean Sweep | Cleanses negative effects from allied fighters |
| Last-Second Substitution | Saves one selected allied fighter from its next defeat |
| Mascot Stampede | Sends a telegraphed damaging knockback charge down a soft lane |
| Coach's Challenge | Cancels the next hostile wildcard that directly affects the allied team |
| Glass-Floor Wager | Risks personal cash on a made basket within a short window |
| Neon Blackout | Temporarily reduces enemy fighter acquisition and projectile range without obscuring the screen |

The League Legend must remain fictional and visually original. Wildcards must communicate scope, duration, and affected team before purchase. Shooter recruits and hero health development are persistent card categories defined separately in `Docs/CARD_CATALOG.md`; they count toward the same twenty-card decks but do not reduce the minimum of 18 fighter types and 18 wildcard types.

## 11. AI

Three AI responsibilities share the same legal actions as human-controlled equivalents:

- **Opponent hero AI:** chooses when to shoot, fight, retreat, spend cash, deploy cards, and rally.
- **Hoop defender AI:** maintains guarding position, predicts legal shot paths, contests, and blocks with cooldown-governed actions.
- **Team actor AI:** runs recruited shooters and autonomous fighters.

Offline AI may use server-visible world state for navigation and tactical planning, but it may not alter outcomes, create cash, ignore cooldowns, see private future deck order, or use actions unavailable to a human team.

Difficulty changes decision delay, aim/timing consistency, positioning quality, and planning depth. It does not change health, damage, cash rewards, shot values, or hidden probability.

## 12. Controls And Accessibility

### 12.1 Default action map

| Action | Keyboard/mouse | DualSense |
| --- | --- | --- |
| Move | WASD | Left stick |
| Aim | Mouse | Right stick |
| Primary / hold-release shot / light attack | Left mouse | R2 |
| Secondary finish / heavy attack | Right mouse | L2 |
| Dash | Left Shift | Circle |
| Toggle basketball/fighting mode | Q | Triangle |
| Signature ability | E | R1 |
| Interact / confirm | F / Enter | Cross |
| Hand slots 1–4 | Number keys 1–4 | D-pad directions |
| Rally | R | L1 |
| Tactical zoom | Mouse wheel | L1 + right stick |
| Pause / menu | Escape | Options |

Bindings are defaults, not hard-coded assumptions. Both schemes must be fully rebindable, menu navigation must work without a mouse, and displayed glyphs must switch to the most recently used device.

### 12.2 Minimum accessibility

- Independent sliders for master, music, sound effects, voice, and ambience.
- Screen shake and flash intensity controls.
- Colorblind-safe team identifiers that do not rely on hue alone.
- Timing-meter audio and visual cues.
- Adjustable aim assist for offline play; competitive online settings remain symmetrical.
- Subtitles for voiced or informational callouts.

## 13. Scope Boundaries

### 13.1 Required for the first complete release

- One polished full-court arena.
- 1v1 and 2v2 online private matches.
- Offline play against AI.
- All basketball, combat, deck, army, wildcard, and victory systems described above.
- At least 18 fighter types and 18 wildcards.
- Keyboard/mouse and DualSense support.
- Universal Apple Silicon and Intel macOS build.
- Original visual identity, complete feedback, sound, onboarding, and settings.

### 13.2 Deliberately outside the first release

- Ranked matchmaking, seasonal ladders, and dedicated servers.
- Licensed NBA content.
- More than four human players.
- Mobile controls, console certification, and Windows release.
- Player trading, paid currency, loot boxes, or blockchain systems.
- A modal two-card drafting phase.

## 14. Delivery Checkpoints

Development prioritizes polish and iterative playtesting:

1. **Art-direction prototype:** final camera language, court composition, one hero, one fighter, card UI, and target lighting.
2. **Core AI vertical slice:** one complete 1v1 offline match with shooting, combat, cards, defenders, score/cash, and a win state.
3. **Network slice:** authoritative private 1v1 and 2v2 through Relay using the same match rules.
4. **Content-complete alpha:** all fighter and wildcard types, AI teammates, deck construction, controller flow, and complete arena.
5. **Polish beta:** balancing, animation, VFX, audio, accessibility, performance, disconnect handling, onboarding, and repeated playtests.
6. **Release candidate:** verified universal macOS build, GitHub Release, licenses, source publication under MIT, and play instructions.

Each checkpoint must remain playable; placeholder content may exist before content-complete alpha but cannot survive release candidate.

## 15. Acceptance Criteria

These criteria are the release-level behavioral contract.

### Match and arena

- **GD-001:** A player can start and finish offline 1v1, offline 2v2 practice, online private 1v1, and online private 2v2 matches.
- **GD-002:** Every match uses a complete two-hoop court, opposing attack directions, three traversable soft lanes, and a player-following isometric camera.
- **GD-003:** The authoritative match clock starts at 10:00, cannot be extended by clients, and resolves knockout, health, score, or draw results exactly as specified.
- **GD-004:** In a 2v2 match, knocking out one hero does not end the match while its teammate remains alive.

### Basketball and economy

- **GD-010:** Two or more actors can dribble and resolve independent ball flights at the same time without sharing possession state.
- **GD-011:** The release meter produces early, slightly early, perfect, slightly late, and late classifications from authoritative timing.
- **GD-012:** Across automated shot tests, an unblocked valid perfect release always scores; a physically blocked perfect release does not bypass the block.
- **GD-013:** Valid layups/dunks, mid-range shots, and three-pointers award exactly 1, 2, and 3 team score and personal shooter/purchaser cash respectively, once per made basket.
- **GD-014:** Release-zone value is preserved even if the shooter or ball later crosses a line.
- **GD-015:** Recruiting each of up to three AI shooters produces exactly one paired defender at the opposing hoop and no fourth recruit can be purchased.

### Hero and army combat

- **GD-020:** Every unupgraded hero begins with 100/100 health, reaches knockout at zero, and never respawns during the match.
- **GD-021:** Each hero can buy health development that increases current and maximum health without exceeding the configured cap or changing a teammate's health.
- **GD-022:** The player can switch modes and use the complete launch hero attack kit with either supported input scheme.
- **GD-023:** The game exposes at least 18 distinct fighter definitions, including every fighter named in section 10.2, and each can be deployed and complete its intended combat behavior.
- **GD-024:** A team cannot exceed 24 active summoned fighters, including simultaneous purchases.

### Cards and wildcards

- **GD-030:** Each hero's valid deck contains exactly 20 cards and begins a match with exactly four cards in that hero's personal hand.
- **GD-031:** A successful card play deducts its authoritative cash cost once, resolves once, discards once, and draws one replacement without pausing the match.
- **GD-032:** The game never presents a modal two-card draft in the match flow.
- **GD-033:** The game exposes at least the 18 wildcard definitions in section 10.3, with server-validated effects and visible durations where applicable.
- **GD-034:** Gold-Rim Rhythm provides at least its locked 10 authoritative seconds of guaranteed makes and Lead-Laced Sneakers lasts exactly 5 authoritative seconds.
- **GD-035:** No asset or text identifies the League Legend as a real athlete or uses protected league/team branding.

### Multiplayer, input, art, and release

- **GD-040:** Four remote human clients can join one private 2v2 session, select teams, ready, play a complete match, and receive the same authoritative result.
- **GD-041:** Disconnects and host loss produce an explicit recoverable result or documented no-contest flow rather than a frozen match.
- **GD-042:** All gameplay and menus are operable using either keyboard/mouse or DualSense, with correct glyph switching and persisted rebindings.
- **GD-043:** A provenance audit finds no third-party visual pack or unlicensed athlete, league, team, music, font, or sound asset.
- **GD-044:** The camera, arena, character treatment, UI, and effects match the original retro fantasy-sports direction at every shipping quality preset.
- **GD-045:** The shipped macOS application contains both `arm64` and `x86_64` executable architectures and completes a clean-machine smoke test.
- **GD-046:** The source repository carries the MIT license, a tagged source revision matches the release build, and the downloadable build includes play instructions and third-party notices.

## 16. Decision Authority

The following are **product-owner locked** and require explicit owner approval to change:

- Core basketball-plus-army-plus-direct-combat premise.
- 1v1, 2v2, and AI modes.
- Personal balls, timing-based shots, and 1/2/3 score-and-cash awards.
- Full court, two hoops, defender scaling, soft lanes, isometric follow camera, and minimap.
- Base 100 hero health, upgradeability, one life, ten-minute clock, and tiebreaker order.
- Per-hero twenty-card deck, personal four-card real-time hand and cash, no modal draft, 24-fighter team cap, and minimum content counts.
- Fictional League Legend and original visual/IP policy.
- Keyboard/mouse and DualSense support.
- Unity 6000.5.4f1, online service direction, universal macOS target, and MIT license.

The following are **design-owned tuning variables** and may change through playtesting without product-owner approval, provided the acceptance criteria and locked intent remain true:

- Movement speeds, damage, cooldowns, ranges, hitboxes, timing-window widths, non-perfect shot curves, defender reaction values, card costs, effect magnitude, unit caps below the team hard cap, animation timing, camera damping, and AI decision weights.
- The health-upgrade cap, currently 160, if balance testing shows a better value while health remains meaningfully upgradeable.
- Exact deck copy limits and discard shuffle rules.

Any proposal that removes a locked mode, content minimum, input scheme, platform, or core interaction requires a documented decision change and product-owner approval before implementation.
