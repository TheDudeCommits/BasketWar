# BasketWar Card Catalog

**Production balance specification — v0.1**

This roster is built for BasketWar's retro fantasy-sports world: brass shot clocks, lacquered hardwood, neon spell paint, varsity pennants, and larger-than-life arena legends. All names, silhouettes, lore, and mechanics below are original to BasketWar. Numbers are launch balance targets and should be tuned from telemetry rather than treated as immutable constants.

## Economy and card rules

- A made layup or dunk awards **1 point and 1 cash**.
- A made mid-range shot awards **2 points and 2 cash**.
- A made three-pointer awards **3 points and 3 cash**.
- Cash is never sold, purchased, or carried between matches. It exists only inside the current match.
- Each hero brings a constructed **20-card deck** and holds **4 cards** at a time. Playing a card draws the next card. Online play never pauses for card selection.
- Recommended deck guardrails are at least 10 fighter cards, no more than 5 wildcard cards, and no more than 3 development/recruit cards. A named card may appear up to 3 times unless marked unique.
- Costs deliberately make a basic fighter attainable after one sound scoring play, a specialist after two or three plays, and a match-shaping anchor after several baskets.
- In 2v2, cash and hands are personal. Fighters join a shared team army, but only the summoner may spend a duplicate to upgrade that fighter. This keeps scoring ownership legible and prevents a teammate from consuming another player's economy.

### Upgrade model

A fighter card may create a new Tier I instance or be played onto its matching living instance to advance it to Tier II, then Tier III. Each play costs the full listed cash amount. A squad, such as the Cinder Hound Pack, counts as one upgradeable instance. Losing an upgraded unit loses the investment.

Wildcards use a team-shared familiarity tier: the first activation of a named wildcard in a match is Tier I, the second is Tier II, and the third and later activations are Tier III. Every activation still consumes its card and listed cash. Identical effects do not stack; a stronger application replaces a weaker one, while an equal application refreshes duration.

Recruit cards create persistent AI shooters. Replaying a matching recruit upgrades that recruit instead of consuming another roster slot. Hero development cards permanently improve the purchaser for that match and use the rank rules printed on the card.

### Shared combat language

- **HP** is health. Heroes begin at **100 HP**.
- **DPS** is sustained damage before armor and situational bonuses.
- **Range** and **speed** are measured in Unity world meters.
- **Hard control** means stun or root. After hard control ends, a unit receives 50% hard-control duration resistance for 4 seconds.
- Fighter AI prioritizes hostile fighters blocking its advance, then recruited shooters and defenders, and finally the enemy hero. Explicit card traits can override that order.
- The hard active fighter cap is 24 per team in both 1v1 and 2v2. A multi-body card consumes one slot per body. A summon that would exceed the cap is rejected, remains in hand, and shows a clear reason it cannot be played.
- In 2v2, team-wide wildcards share a 2.5-second activation lockout. This prevents two coordinated players from chaining global effects without a response window.

## Fighter cards

### 1. Swordsman — Hardwood Vanguard

- **Role:** Reliable melee generalist and the baseline against which other fighters are tuned.
- **Cost:** 3 cash.
- **Tier I:** 170 HP, 25 DPS, 1.5 range, 4.0 speed, 10% physical guard. Advances in the center of its chosen soft lane and protects fragile backliners.
- **Tier II:** +20% max HP and +16% DPS; the first hit received after 4 seconds out of combat is parried for 50% damage.
- **Tier III:** +15% max HP and DPS; every fourth strike cleaves in a 1.8-meter arc for 60% damage.
- **Counterplay:** Archers kite it, Mages punish grouped Vanguards, and roots prevent it from reaching a backline. It has no gap closer.
- **2v2:** A cheap way to fill both lanes, but its guard does not stack with teammate auras. Multiple Vanguards remain vulnerable to coordinated area damage.

### 2. Archer — Pennant Longbow

- **Role:** Sustained ranged damage and safe pressure against slow frontliners.
- **Cost:** 3 cash.
- **Tier I:** 90 HP, 24 DPS, 8.5 range, 3.8 speed. Prefers the nearest enemy that is not already dying to incoming projectiles.
- **Tier II:** +18% HP and DPS; arrows pierce one additional target for 35% damage.
- **Tier III:** +15% DPS; every sixth attack fires a three-arrow fan, with secondary arrows dealing 55% damage.
- **Counterplay:** Baseline Shades, Fastbreak Lancers, and Cinder Hounds collapse on its low health. Frontal shields blunt its pressure.
- **2v2:** Target de-duplication prevents two allied Archer groups from wasting volleys on the same nearly defeated unit. It gains no extra range from duplicate team buffs.

### 3. Mage — Neon Sigil Caster

- **Role:** Burst area damage that breaks dense formations.
- **Cost:** 5 cash.
- **Tier I:** 105 HP, a 46-damage blast every 1.8 seconds, 7.0 range, 3.4 speed, 2.1-meter blast radius.
- **Tier II:** +20% HP; blast radius becomes 2.5 meters and leaves a 3-second ember mark dealing 12 total damage.
- **Tier III:** +18% damage; every fourth blast briefly pulls non-Giant fighters 0.8 meters toward its center.
- **Counterplay:** Spread formation, quick assassins, magic resistance from a Lantern Monk, and interruption during its bright 0.45-second wind-up.
- **2v2:** Pull strength does not combine across simultaneous blasts. Shared formation spacing gives an attentive duo meaningful counterplay.

### 4. Healer — Rosewater Physic

- **Role:** Sustain support for an established formation.
- **Cost:** 5 cash.
- **Tier I:** 120 HP, 22 healing per second at 6.0 range, 3.5 speed, and a weak 8-DPS staff attack when no ally is injured. Healing on heroes is 35% effective.
- **Tier II:** +20% HP; each heal chains to a second fighter for 35% of the amount.
- **Tier III:** Once every 12 seconds, an ally below 25% HP receives an immediate 55 heal. The trigger is visibly announced by a blooming rose sigil.
- **Counterplay:** Burst damage, healing reduction from a Glassboard Alchemist, a Baseline Shade dive, or displacement away from its formation.
- **2v2:** Two allied Healers can heal the same target, but healing beyond 35% of that target's max HP per second is softened by 50%. This blocks invulnerable duo deathballs.

### 5. Giant — Backboard Colossus

- **Role:** Expensive siege tank that opens a route to the opposing hero.
- **Cost:** 9 cash.
- **Tier I:** 650 HP, 42 damage every 1.4 seconds in a 2.2-meter arc, 2.5 speed, 25% control resistance, and immunity to small knockbacks. Occupies 3 body slots.
- **Tier II:** +18% HP; every fifth step braces for 2 seconds, reducing frontal damage by 25%.
- **Tier III:** +15% damage; every fourth swing cracks the floor, slowing struck enemies by 20% for 2.5 seconds.
- **Counterplay:** Percent-health effects, sustained Archers, armor reduction, and kiting. It is too slow to catch a hero who abandons the lane.
- **2v2:** Only two allied Colossi may be active. The cap is team-wide, so teammates must coordinate rather than each creating an unmanageable wall.

### 6. Rimguard Sentinel

- **Role:** Frontal shield tank that escorts ranged troops through contested paint.
- **Cost:** 4 cash.
- **Tier I:** 320 HP, 14 DPS, 3.0 speed. Its raised shield reduces damage from the forward 140-degree arc by 40%; it lowers the shield while attacking.
- **Tier II:** Shield reduction rises to 50%, and nearby allies receive 10% projectile reduction.
- **Tier III:** +20% HP; once every 10 seconds it plants the shield for 2.5 seconds, taunting nearby non-hero fighters.
- **Counterplay:** Flanks, rear attacks, Mage blasts, armor reduction, and waiting for its attack opening. Taunt never affects player heroes.
- **2v2:** Projectile protection is non-stacking and uses the strongest Sentinel. Two Sentinels can cover different approach angles, rewarding positioning rather than raw stacking.

### 7. Fastbreak Lancer

- **Role:** Mobile diver that punishes exposed ranged and support units.
- **Cost:** 4 cash.
- **Tier I:** 145 HP, 23 DPS, 5.2 speed. Charges the first target acquired from at least 5 meters away for 65 damage; 8-second cooldown.
- **Tier II:** +18% HP; charge cooldown becomes 6.5 seconds and grants a 30-point shield for 2 seconds.
- **Tier III:** +16% DPS; charge carries the Lancer through its target and briefly knocks adjacent small units aside.
- **Counterplay:** Body-block with Swordsmen, root it during the obvious pennant-trail charge, or bait it into a Giant or Sentinel.
- **2v2:** Allied Lancers reserve separate priority targets when possible. Repeated charges on one target still obey hard-control resistance.

### 8. Baseline Shade

- **Role:** Fragile assassin that slips past a frontline to pressure support units.
- **Cost:** 5 cash.
- **Tier I:** 110 HP, 42 DPS, 4.8 speed. Every 7 seconds it phases for 1.2 seconds, becoming untargetable while moving toward the lowest-HP ranged enemy. It cannot attack while phased.
- **Tier II:** +20% HP; the first strike after phasing deals 35 bonus damage.
- **Tier III:** Phase cooldown becomes 5.5 seconds; a takedown refreshes half the remaining cooldown.
- **Counterplay:** Area damage when it reappears, Cinder Hounds, a nearby Swordsman, reveal marks from a Backcourt Falconer, and direct hero intervention.
- **2v2:** A team may field no more than three Shades. Both opponents see the destination shimmer, so coordinated protection remains possible.

### 9. Glassboard Alchemist

- **Role:** Formation debuffer that exposes tanks and suppresses healing.
- **Cost:** 5 cash.
- **Tier I:** 130 HP, 18 DPS, 6.5 range, 3.5 speed. Every 5 seconds throws a 2.3-meter vial that reduces armor by 20% and healing received by 30% for 4 seconds.
- **Tier II:** +20% HP; vial radius becomes 2.7 meters and affected units deal 8% less damage.
- **Tier III:** Debuff duration becomes 5.5 seconds; the impact also strips up to 40 points of barrier.
- **Counterplay:** Lantern Monk cleanse, Clean Sweep wildcard, spreading, or diving the low-damage Alchemist.
- **2v2:** Debuffs from multiple allied Alchemists do not stack; the strongest duration refreshes. Coordinating the vial with a teammate's burst is its intended value.

### 10. Shotclock Artificer

- **Role:** Long-range siege attacker with a vulnerable minimum range.
- **Cost:** 6 cash.
- **Tier I:** 150 HP, 70 damage every 3 seconds, 10.0 range, 3.0 speed, and a 3.0-meter minimum firing range. Its clockwork bolt has a visible 0.8-second aim beam.
- **Tier II:** +18% HP; bolt deals 35% splash damage in a 1.6-meter radius.
- **Tier III:** Attack interval becomes 2.5 seconds; every third bolt deals +40 damage to barriers and Giants.
- **Counterplay:** Dive inside its minimum range, interrupt the aim, hide a valuable unit behind a moving tank, or force lane movement.
- **2v2:** At most three Artificers may be active per team. Aim beams choose distinct high-value targets when available and never gain damage from both copies of the same aura.

### 11. Chain Netter

- **Role:** Single-target control specialist that catches fast divers.
- **Cost:** 4 cash.
- **Tier I:** 180 HP, 14 DPS, 6.0 range, 3.7 speed. Every 6 seconds throws a visible chain net that roots one non-Giant fighter for 1.2 seconds.
- **Tier II:** +18% HP; root becomes 1.5 seconds and applies a 15% slow for 2 seconds afterward.
- **Tier III:** Net bounces to a second target within 2.5 meters for 60% duration.
- **Counterplay:** Cinder Hound swarms waste its single-target control, Lantern Monk cleanses it, and the slow projectile can be intercepted by a frontliner.
- **2v2:** Team Netters share a 1-second per-target net immunity in addition to normal control resistance, preventing coordinated permanent roots.

### 12. Victory Drummer

- **Role:** Mobile tempo support that accelerates an army without dealing meaningful damage.
- **Cost:** 4 cash.
- **Tier I:** 160 HP, 8 DPS, 3.6 speed. Allies within 5 meters gain 15% attack speed and 10% move speed.
- **Tier II:** +20% HP; aura radius becomes 6 meters and grants 10% control resistance.
- **Tier III:** Every 10 seconds, a downbeat grants nearby allies a 25-point barrier for 3 seconds.
- **Counterplay:** Focus the conspicuous drummer, scatter its formation, use silence, or force allies beyond the aura.
- **2v2:** Victory Drummer auras never stack. Two can cover separate lanes, but overlapping them provides only redundancy.

### 13. Lantern Monk

- **Role:** Anti-control and anti-magic bodyguard.
- **Cost:** 4 cash.
- **Tier I:** 190 HP, 20 DPS, 3.8 speed. Every 8 seconds cleanses one negative effect from up to three nearby allied fighters; nearby allies take 12% less spell damage.
- **Tier II:** +18% HP; cleanse reaches five fighters and spell reduction becomes 18%.
- **Tier III:** A cleanse grants affected fighters 1.5 seconds of control immunity; cooldown becomes 7 seconds.
- **Counterplay:** Physical damage, baiting the cleanse with a minor debuff, separating the Monk, or silencing it before a major control play.
- **2v2:** Spell reduction is non-stacking. All allied Monks share a 2-second team cleanse lockout, so alternating casts cannot erase every coordinated debuff.

### 14. Cinder Hound Pack

- **Role:** Three-body swarm that surrounds ranged units and wastes single-target attacks.
- **Cost:** 3 cash.
- **Tier I:** Three hounds, each with 55 HP, 10 DPS, 5.6 speed, and a 3-meter opening pounce. The pack consumes 3 body slots.
- **Tier II:** Each hound gains +20% HP; pounce deals 15 bonus damage.
- **Tier III:** +15% DPS; when one hound falls, the survivors gain 20% attack speed for 4 seconds.
- **Counterplay:** Mage blasts, Paintshaper zones, Giant cleaves, and compact defensive formations.
- **2v2:** The body cap naturally limits pack spam. Pack frenzy from multiple deaths refreshes rather than stacks.

### 15. Backcourt Falconer

- **Role:** Scout and focus-fire enabler that exposes elusive or high-value targets.
- **Cost:** 5 cash.
- **Tier I:** 135 HP, 18 DPS, 7.0 range, 3.8 speed. Every 5 seconds its brass falcon marks the farthest visible enemy fighter for 4 seconds; marked targets are revealed and take 12% more fighter damage.
- **Tier II:** +20% HP; mark increases damage by 15% and prioritizes hidden Shades or supports when present.
- **Tier III:** Mark lasts 5 seconds; the first allied projectile to hit the marked target ricochets for 40% damage to a nearby enemy.
- **Counterplay:** Rush the Falconer, break line of sight, cleanse the mark, or present a durable far target to manipulate its selection.
- **2v2:** Only one allied Falconer mark may amplify a target. Both teammates see a clear reticle, enabling intentional focus fire without multiplicative damage.

### 16. Paintshaper

- **Role:** Terrain controller that creates favorable hardwood zones.
- **Cost:** 6 cash.
- **Tier I:** 220 HP, 22 DPS, 5.5 range, 3.3 speed. Every 7 seconds paints a 3-meter rune patch for 5 seconds; enemies inside are slowed 18%, while allied fighters gain 10% armor.
- **Tier II:** +18% HP; patch radius becomes 3.5 meters and allied armor becomes 15%.
- **Tier III:** Patch duration becomes 6.5 seconds; enemies crossing its edge take 18 damage once per patch.
- **Counterplay:** Fight outside the bright boundary, displace the Paintshaper, cleanse the slow, or pressure another lane.
- **2v2:** Overlapping allied patches do not stack. A maximum of three team patches may exist, with the oldest disappearing when a fourth is created.

### 17. Overtime Revenant

- **Role:** Attrition bruiser that demands a deliberate finish.
- **Cost:** 6 cash.
- **Tier I:** 230 HP, 30 DPS, 3.7 speed. On its first defeat, a visible spirit circle forms for 2.5 seconds; if not sealed by an enemy standing in it for 1 second, the Revenant returns with 45% HP. Occupies 2 body slots.
- **Tier II:** +18% HP and returns with 55% HP.
- **Tier III:** +15% DPS; revival takes 2 seconds and releases a harmless warning pulse before completion.
- **Counterplay:** Hold the spirit circle, knock it down away from its allies, or save area denial for the revival point. It can revive only once.
- **2v2:** Either opponent may seal it, and sealing progress is shared. A team may have at most three active Revenants.

### 18. Rune Referee

- **Role:** Anti-ability controller that keeps exotic formations honest.
- **Cost:** 5 cash.
- **Tier I:** 150 HP, 17 DPS, 6.0 range, 3.5 speed. Every 8 seconds blows a 3-meter rune whistle, silencing fighter special abilities for 2 seconds; basic movement and attacks continue.
- **Tier II:** +20% HP; silence radius becomes 3.5 meters and duration becomes 2.4 seconds.
- **Tier III:** Cooldown becomes 6.5 seconds; silenced enemies also lose 10% attack speed for the silence duration.
- **Counterplay:** Basic-attack armies, a Lantern Monk, ranged focus fire, spacing, or interrupting the bright whistle wind-up.
- **2v2:** Allied Rune Referees share a 3-second team whistle lockout. Silence never affects human hero inputs or basketball shooting.

## Wildcard cards

### 1. Ironwall Call-Up

- **Role/effect:** Adds the user-requested extra hoop defender. A reserve defender runs on for **20 seconds**, using the normal defender AI and a 160-HP knockout bar.
- **Cost:** 5 cash.
- **Tier upgrades:** Tier II lasts 24 seconds and has 190 HP. Tier III lasts 28 seconds, has 220 HP, and gains one additional contest dash.
- **Counterplay:** Read the animated substitution board, switch to fighting pressure, attack the reserve, draw it away with footwork, or wait out the duration.
- **2v2:** One reserve defender may be active per team. A new call-up refreshes duration at the current tier rather than creating an unreadable defender swarm.

### 2. Gold-Rim Rhythm

- **Role/effect:** Delivers the user-requested **no missed shots for 10 seconds**. Every shot by the caster that reaches the rim scores regardless of release quality. Legal steals, body blocks, and defender blocks can still prevent the ball from reaching the rim.
- **Cost:** 7 cash.
- **Tier upgrades:** Tier I lasts 10 seconds. Tier II lasts 12 seconds. Tier III lasts 14 seconds and grants 10% movement speed while in basketball mode.
- **Counterplay:** A golden aura and arena sting announce the window. Crowd the shooter before release, block the attempt, force combat, or deny a clean path to a valuable three-pointer.
- **2v2:** Applies only to the purchasing human hero, not the teammate or AI recruits. Two allies may activate separate copies, but the team wildcard lockout leaves a response beat.

### 3. Halftime Hymn

- **Role/effect:** Delivers the user-requested heal-all effect. Restores 30% of every living allied fighter's max HP over 2 seconds. It does not revive fighters or heal heroes and recruits.
- **Cost:** 8 cash.
- **Tier upgrades:** Tier II restores 36%. Tier III restores 42% and cleanses one damage-over-time effect.
- **Counterplay:** The arena lights turn rose for a 1-second cast tell. Burst low units before the first heal tick, apply healing reduction, or disengage and preserve a counter-push.
- **2v2:** Team-wide and non-stacking. One purchase heals the shared army, so the second player should save their copy for a later fight.

### 4. The League Legend

- **Role/effect:** Summons BasketWar's fictional hardwood icon for 20 seconds. The Legend uses an original identity and likeness, takes up to three smart shot attempts, and earns normal 1/2/3 cash for the purchaser. Base unpressured timing quality is 78%.
- **Cost:** 9 cash.
- **Tier upgrades:** Tier II allows up to four attempts and 84% timing quality. Tier III allows four attempts, 90% timing quality, and one evasive crossover per appearance.
- **Counterplay:** The entrance tunnel and crowd chant give 2 seconds of warning. Existing defenders can contest or block the Legend, and enemy heroes may pressure them in fighting mode.
- **2v2:** Unique per team; only one Legend can be present. Cash goes to the purchaser, while both opponents can defend. The temporary Legend does not add a parity defender.

### 5. Thunderclap Timeout

- **Role/effect:** Delivers the user-requested global enemy-troop stun. After a 1-second thunderboard warning, all living enemy fighters are stunned for 1.25 seconds. Heroes, defenders, and shooters are unaffected.
- **Cost:** 8 cash.
- **Tier upgrades:** Tier II stuns for 1.5 seconds. Tier III stuns for 1.75 seconds and removes 20 points of barrier.
- **Counterplay:** Lantern Monk control immunity, Coach's Challenge, spreading before the follow-up, or retreating during the obvious pre-cast warning. Normal hard-control resistance applies.
- **2v2:** Team-global and subject to the wildcard lockout. A second copy cannot extend an existing stun; it must wait until the effect and resistance window end.

### 6. Lead-Laced Sneakers

- **Role/effect:** Delivers the user-requested opposing-player slow. Select one enemy hero; after a visible shoelace hex travels to them, their movement is slowed 25% for **5 seconds**. Attacks, mode switching, and aim remain responsive.
- **Cost:** 4 cash.
- **Tier upgrades:** Tier II slows 30%. Tier III slows 30% and reduces dash distance 20%; duration remains 5 seconds at all tiers.
- **Counterplay:** Sidestep the slow hex, cleanse it, use cover before it arrives, or switch to ranged combat. It never disables controls.
- **2v2:** Targets one chosen opponent, not both. A recently slowed hero is immune to this card for 8 seconds, even if the second teammate owns a copy.

### 7. Double-Purse Pennant

- **Role/effect:** The purchaser's next made basket within 12 seconds awards bonus cash equal to its normal value; score points are not doubled.
- **Cost:** 3 cash.
- **Tier upgrades:** Tier II window is 15 seconds. Tier III window is 15 seconds and refunds 1 cash if the window expires unused.
- **Counterplay:** The glowing pennant marks the purchaser. Force a low-value attempt, contest them, or keep them in fighting mode until the window closes.
- **2v2:** Personal effect and personal reward. It cannot amplify cash earned by a teammate or recruit.

### 8. Brass Tempo

- **Role/effect:** All allied fighters gain 18% attack speed and 12% move speed for 7 seconds.
- **Cost:** 6 cash.
- **Tier upgrades:** Tier II grants 22% attack speed for 8 seconds. Tier III grants 25% attack speed, 15% move speed, and 15% slow resistance for 8 seconds.
- **Counterplay:** The arena band announces the surge. Kite, deploy control zones, stun the army, or eliminate its support units before engaging.
- **2v2:** Team-wide and non-stacking. It shares no multiplicative interaction with a Victory Drummer; bonuses combine additively under a 40% total attack-speed cap.

### 9. Crooked-Rim Hex

- **Role/effect:** For 8 seconds, opposing human shooters have a 35% narrower perfect-release zone and slightly faster timing-meter travel. It never turns a perfect input into a miss after the release is registered.
- **Cost:** 5 cash.
- **Tier upgrades:** Tier II narrows the zone 40% for 9 seconds. Tier III narrows it 45% for 10 seconds.
- **Counterplay:** A purple rim shimmer warns the target team. Take layups, delay the attempt, pressure the caster, or answer with Gold-Rim Rhythm.
- **2v2:** Team-wide, but each opposing player's timing meter preserves their accessibility speed setting. Duplicate hexes refresh and never multiply.

### 10. Bench Bell

- **Role/effect:** Discard the purchaser's current hand and immediately draw four new cards. Newly drawn cards are revealed only to the purchaser.
- **Cost:** 2 cash.
- **Tier upgrades:** Tier II discounts the first newly drawn fighter by 1 cash. Tier III discounts the first newly drawn card of any type by 1 cash; minimum cost is 1.
- **Counterplay:** The user spends cash and a card without adding immediate board strength. Push during the redraw beat and track which threats have cycled out.
- **2v2:** Personal hand only. A player cannot redraw or reveal a teammate's cards.

### 11. Chalkline Gate

- **Role/effect:** Select up to five allied fighters within a 3-meter baseline circle, then select a legal point on the team's half of the court. After 1.2 seconds, those fighters teleport there.
- **Cost:** 6 cash.
- **Tier upgrades:** Tier II moves up to seven fighters. Tier III moves up to eight and gives them a 30-point barrier for 2 seconds.
- **Counterplay:** Both gate circles are visible. Move away from the arrival point, place an area spell there, interrupt the setup by forcing the player to dodge, or attack the abandoned lane.
- **2v2:** Either teammate may use the gate on shared troops, but not on a fighter currently selected for upgrade by its owner. It may never cross midfield or teleport heroes.

### 12. Backboard Bastion

- **Role/effect:** Creates a 280-HP spectral backboard for 8 seconds at a selected point on the team's half. It blocks fighter projectiles but is transparent to basketballs and movement.
- **Cost:** 5 cash.
- **Tier upgrades:** Tier II has 350 HP and lasts 9 seconds. Tier III has 420 HP, lasts 10 seconds, and reflects 15% of absorbed projectile damage to the attacker.
- **Counterplay:** Walk around it, use melee or area damage, destroy it, or pressure the other side of the open court. Its placement preview is visible to opponents.
- **2v2:** A team may have one Bastion. Recasting relocates it after a 1-second dissolve rather than forming an impenetrable corridor.

### 13. Clean Sweep

- **Role/effect:** Removes all slows, roots, silences, marks, damage-over-time effects, and healing reduction from allied fighters, then grants 1 second of control immunity.
- **Cost:** 6 cash.
- **Tier upgrades:** Tier II grants 1.5 seconds of immunity. Tier III grants 2 seconds and a 15% move-speed burst for 3 seconds.
- **Counterplay:** Bait it with a minor effect, then apply the important control after the immunity flashes out. It supplies no healing or damage protection.
- **2v2:** Team-wide with a clear broom-trail cue. Multiple copies cannot extend immunity until 4 seconds after the previous immunity ends.

### 14. Last-Second Substitution

- **Role/effect:** For 8 seconds, marks the next allied fighter that would be defeated. Instead, that fighter vanishes and returns at its baseline 3 seconds later with 45% HP. Unique summons and recruits are ineligible.
- **Cost:** 6 cash.
- **Tier upgrades:** Tier II returns the fighter with 55% HP. Tier III returns it with 65% HP and 20% move speed for 3 seconds.
- **Counterplay:** Hold damage until the marking window expires, deliberately trigger it on a cheap unit, or use the temporary numerical advantage while the saved unit is off-court.
- **2v2:** Team-wide and saves only one fighter total. Its bright substitution arrow shows both teams which unit was chosen.

### 15. Mascot Stampede

- **Role/effect:** Three original brass-and-cloth spirit mascots charge down a selected soft lane after a 1.3-second warning, dealing 45 damage and knocking non-Giant fighters 2 meters sideways. They do not affect heroes or basketball play.
- **Cost:** 6 cash.
- **Tier upgrades:** Tier II deals 55 damage. Tier III deals 65 damage and leaves a 3-second confetti trail that slows fighters 15%.
- **Counterplay:** Leave the painted lane, use a Giant to anchor the formation, shield the hit, or exploit the caster's cash expenditure in another lane.
- **2v2:** One stampede may exist per team. Parallel teammate casts are queued rather than overlapped, preserving readable play.

### 16. Coach's Challenge

- **Role/effect:** Raises a challenge ward over the allied team for 6 seconds. The next hostile wildcard that would directly affect an allied hero or fighter is canceled, consuming the ward and the hostile card.
- **Cost:** 7 cash.
- **Tier upgrades:** Tier II ward lasts 8 seconds. Tier III lasts 9 seconds and refunds 2 cash to the purchaser when it successfully cancels a card.
- **Counterplay:** Wait out the ward, bait it with a cheaper wildcard, or use board pressure that is not a wildcard. Summons already on court are not removed.
- **2v2:** One ward protects the team and cancels only one hostile activation. The challenge icon is public, so both opponents can coordinate the bait.

### 17. Glass-Floor Wager

- **Role/effect:** The purchaser wagers 2 additional cash, then has 10 seconds to shoot. A made basket returns the wager plus bonus cash equal to the basket's normal cash; a miss or timeout loses the wager. Cash cannot fall below zero.
- **Cost:** 2 cash, plus the 2-cash wager reserved on activation.
- **Tier upgrades:** Tier II allows 12 seconds. Tier III allows 12 seconds and returns 1 of the wagered cash on a blocked attempt, but not on a mistimed miss.
- **Counterplay:** The floor beneath the shooter turns glass-blue. Contest aggressively, force a rushed low-value shot, or deny the shooting lane until time expires.
- **2v2:** Personal risk and reward. A teammate cannot take the wagered shot or fund the reserved cash.

### 18. Neon Blackout

- **Role/effect:** For 6 seconds, enemy fighter AI acquisition range and projectile range are reduced by 25%. The screen itself is never darkened; accessible neon outlines communicate the mechanical haze.
- **Cost:** 6 cash.
- **Tier upgrades:** Tier II reduction is 30% for 7 seconds. Tier III reduction is 35% for 8 seconds and reveals Baseline Shades to the casting team.
- **Counterplay:** Close to melee range, retreat until the haze ends, use area attacks that were already aimed, or protect ranged units behind a Sentinel.
- **2v2:** Team-wide and non-stacking. Human camera visibility, aiming, controller feedback, and shot timing are never impaired.

## Shooter recruit cards

AI recruits have their own basketballs, so no possession deadlock can stop multiple shooters from contributing. They avoid the central troop clash, can be knocked out, and respawn at their baseline after 12 seconds. Their card remains active through a knockout. Every persistent recruit immediately adds one parity defender to the opposing hoop, exactly preserving the user's defender-per-teammate rule.

The team may field **three recruits total** in both 1v1 and 2v2. At the cap, a recruit card must upgrade its matching living or knocked-out recruit. Recruit baskets award normal points to the team and normal cash to that recruit's purchaser.

### 1. Street Spark

- **Role:** Low-cost layup and dunk specialist who converts open cuts into steady 1-cash income.
- **Cost:** 5 cash.
- **Tier I:** 100 HP, one drive cycle every 8 seconds, 72% unpressured make expectation, strong dodge tendency, and no three-point attempts.
- **Tier II:** 120 HP, cycle every 7.4 seconds, and one protected gather per cycle that resists light troop bumps.
- **Tier III:** 140 HP, 80% unpressured expectation, and dunks when the lane is fully open.
- **Counterplay:** The added parity defender follows the drive. Enemy heroes can body up, block, or temporarily knock the Spark out; lane-control fighters make its route longer.
- **2v2:** Income belongs to the purchaser. Only one Street Spark may be active per team, and it will not select the same driving lane as a human teammate who has already begun a gather.

### 2. Elbow Virtuoso

- **Role:** Measured mid-range specialist with a dependable 2-cash ceiling.
- **Cost:** 7 cash.
- **Tier I:** 105 HP, one shot cycle every 9.5 seconds, 66% unpressured make expectation, and a preference for open elbow and short-corner spots.
- **Tier II:** 125 HP, 71% expectation, and a sidestep that reduces the first defender contest each cycle.
- **Tier III:** 145 HP, cycle every 8.5 seconds, 76% expectation, and improved relocation away from fighter zones.
- **Counterplay:** Deny its favored marked spots, contest after the sidestep, use an extra defender, or knock it out before release.
- **2v2:** One per team. Its spot reservation system yields to a human hero and visibly calls the alternate elbow instead of colliding with a teammate.

### 3. Arc Oracle

- **Role:** Expensive, high-variance three-point recruit for players willing to defend an investment.
- **Cost:** 9 cash.
- **Tier I:** 90 HP, one shot cycle every 12 seconds, 52% unpressured make expectation, and strict preference for the arc.
- **Tier II:** 110 HP, 58% expectation, and a single retreat dribble when a defender closes.
- **Tier III:** 130 HP, cycle every 10.8 seconds, 64% expectation, and a 15% larger personal perfect-release band.
- **Counterplay:** Pressure the fragile Oracle early, chase the retreat dribble, add a reserve defender, or force it inside the arc where it resets rather than earning easy cash.
- **2v2:** One per team. The long cycle and team recruit cap prevent two human scorers from creating runaway passive income.

## Hero health development cards

Hero health starts at **100** and may reach a hard match cap of **160**. Health upgrades are deliberately expensive tempo choices: buying durability means not immediately adding troops. Max-HP gains also heal the same amount so the purchase never lowers the hero's displayed health percentage.

### 1. Captain's Conditioning

- **Role/effect:** Permanent match-long max-health training for the purchaser.
- **Cost:** 5 cash per rank.
- **Tier upgrades:** Tier I adds +10 max/current HP; Tier II adds another +10; Tier III adds another +10. Fully ranked health is 130 before other upgrades.
- **Counterplay:** Punish the 15-cash tempo investment with army pressure, deny baskets, and use burst before the next rank is purchased. It grants no armor or damage.
- **2v2:** Personal only. Each hero starts at 100 HP and must fund their own conditioning; one teammate cannot create a single oversized shared health pool.

### 2. Ironheart Contract

- **Role/effect:** A second durability route that can complete the requested upgradable 100-point health bar without mandatory early investment.
- **Cost:** 8 cash per rank.
- **Tier upgrades:** Each tier adds +10 max/current HP and +3% resistance to fighter damage, for a cumulative +30 HP and +9% fighter resistance at Tier III. The universal 160-HP cap still applies.
- **Counterplay:** Each rank is nearly the price of a Giant and offers no offensive tempo. Basketball pressure, hero-sourced damage, and control are unaffected by its fighter-damage resistance.
- **2v2:** Personal only, with one active Contract track per hero. The resistance applies to fighter damage only so coordinated enemy heroes remain a valid answer to a tank build.

## Initial balance targets

- A 3-cash Swordsman should survive roughly one uncontested mid-range scoring cycle but should not defeat a 5-cash specialist at that specialist's intended job.
- A fighter card should repay its cost through territory and hero pressure, never by directly generating cash.
- Passive recruit economy should become positive only after the opponent has had multiple chances to contest it. Added parity defenders are permanent while their matching recruit card remains active.
- Global wildcards require unmistakable audio, color, controller rumble, and floor telegraphs. A player should understand what changed without reading a tooltip mid-fight.
- Gold-Rim Rhythm guarantees makes, not immunity from basketball defense. Thunderclap Timeout controls fighters, not human players. These boundaries preserve the requested fantasy without removing counterplay.
- No wildcard may create a true input lock, obscure the player's screen, alter accessibility timing settings, or make a hero untargetable.
- In 2v2, team caps, non-stacking auras, shared wildcard lockouts, and target immunities are balance rules rather than optional polish. They should be implemented before public matchmaking.
- First playtest telemetry should record cash earned per minute, card purchase timing, unit survival by tier, hero time-to-defeat, recruit return-on-investment, wildcard conversion rate, and 1v1 versus 2v2 win-rate deltas.
