# BasketWar

BasketWar is an original 2.5D fantasy-sports arena game built with Unity
6000.5.4f1. Score timing-based basketball shots to earn cash, deploy a
real-time card army, switch into direct combat, and knock out the rival
captain.

![BasketWar key art](Assets/BasketWar/Art/UI/Generated/BasketWar_KeyArt.png)

## v0.1 alpha

The current release is a playable offline 1v1 vertical slice. It includes:

- A full two-hoop court with a player-following three-quarter isometric camera.
- Layup/dunk, mid-range, and three-point zones worth 1/2/3 score and cash.
- A five-band timing meter, shot trajectories, AI rival, and hoop defenders.
- Basketball and fighting modes, 100 HP captains, and upgrades up to 160 HP.
- A 20-card deck, four-card real-time hand, 18 fighter archetypes, 18
  wildcards, three shooter recruits, and two development cards.
- Original generated key art, logo, mode art, and 41 card paintings.
- Keyboard/mouse and DualSense-compatible Input System bindings.

Private session/Relay flows and 2v2 setup are present as experimental
groundwork. Authoritative replicated gameplay, complete 2v2 actor spawning,
and multi-client balance are not release-ready yet.

## Play on macOS

Download `BasketWar-macOS-universal.zip` from the
[latest GitHub Release](https://github.com/TheDudeCommits/BasketWar/releases/latest),
unzip it, and open `BasketWar.app`.

The build supports Apple Silicon (`arm64`) and Intel (`x86_64`) Macs. It is
ad-hoc signed but not Apple-notarized, so macOS may block the first launch.
Control-click the app and choose **Open**. If it is still blocked, attempt one
launch, then use **System Settings → Privacy & Security → Open Anyway**.

Verify the download from Terminal:

```bash
shasum -a 256 -c BasketWar-macOS-universal.zip.sha256
```

## Controls

| Action | Keyboard / mouse | DualSense / gamepad |
| --- | --- | --- |
| Move | WASD or arrows | Left stick |
| Shoot / strike | Hold and release Space or left mouse | R2 |
| Toggle basketball / fighting | Q | Triangle |
| Play cards 1–4 | 1, 2, 3, 4 | D-pad up, right, down, left |
| Ranged skill | E | R1 |
| Zoom | Mouse wheel | L1 + right-stick vertical |
| Menu submit | Enter | Cross |

## Open and validate the project

Install Unity 6000.5.4f1 with macOS Build Support, then open the repository
root as a Unity project.

```bash
./Scripts/ci-static-check.sh
./Scripts/validate-unity.sh all
./Scripts/build-macos.sh
```

The local release gate currently covers 46 EditMode/domain tests, a functional
generated-Arena PlayMode smoke test, a GPU visual/stability smoke test, strict
post-extraction signature verification, SHA-256 generation, and universal
Mach-O architecture checks.

## Known alpha limitations

- Online gameplay synchronization and true 2v2 matches are incomplete.
- Fighter, defender, and captain bodies use stylized primitive stand-ins.
- Several recruit/card presentations remain simplified.
- Character animation, audio, settings, rebinding UI, and accessibility
  options are not complete.
- The macOS build is ad-hoc signed and not notarized.
- DualSense hardware, four-client multiplayer, and Intel hardware still need
  dedicated device-lab validation.

The locked game rules live in [GAME_DESIGN.md](Docs/GAME_DESIGN.md), technical
boundaries in [ARCHITECTURE.md](Docs/ARCHITECTURE.md), the content roster in
[CARD_CATALOG.md](Docs/CARD_CATALOG.md), and generated-art provenance in
[ART_PROVENANCE.md](Docs/ART_PROVENANCE.md).

## License

BasketWar source code is available under the MIT License. See [LICENSE](LICENSE).
