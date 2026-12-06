# Tiptoe Tricks — design

Top-down remake of Prank Next Door's rules in a bright, realistic painted house. Mobile landscape, tap to walk, English UI.

## Cast (original)
- **Pip Quill** (player) — ginger curly bun, mustard hoodie, red sneakers. Tiptoe toggle = slower, quieter, smaller detection range.
- **Mr. Horace Crabtree** (neighbour) — bald, grey horseshoe fringe and moustache, moss-green cardigan, tartan slippers. Follows a daily routine room to room.
- **Biscuit** (bulldog) — sleeps in his basket; running near him or noisy pranks wake him and he barks (alerts Crabtree).

## Same logic as Prank Next Door
Routine through rooms; facing + vision cone (walls block sight, tiptoe shrinks it); hotspots (`!` prank spots, `?` search for items, `~` hide spots); inventory; rage meter; combos (prank chain while he's still angry); audience rating with 3 star marks; caught = fail; stars per level.

## Architecture (patterns from stealth-top)
- `tools/build_art.py`: painted part sheets (tools/src, magenta key) -> atlas + art.json (+ soft drop-shadow variants) and tileable procedural floors.
- `Rig.cs`: cutout rig, distance-driven gait (planted feet), spring turning + head lead, counter-swinging arms, crossfaded state weights, stop squash; `DogRig` 4-paw trot / sleep.
- `House.cs`: data -> floors, thick merged walls (exterior/interior), doors with open leaves, windows with sunlight, AO, props + shadows, garden; walk grid + A* + string pulling; wall LOS / ray casts for the cone.
- `Level.cs`: data-driven levels; `Game.cs`: actors, routine AI, cone, camera (SmoothDamp), HUD, `Cmd` test hook (`level n`, `tap x,y`, `pos`, `zoom`, `speed 0` + `adv dt` frame stepping).
- `build.sh`, `tools/shot.py`, `tools/motion.py` (deterministic frame-stepped capture).

## Levels (rooms grow 2 -> 5)
| # | Title | Rooms |
|---|---|---|
| 1 | Breakfast Ambush | Kitchen, Living room |
| 2 | Bubble Trouble | Bathroom, Bedroom |
| 3 | Movie Night | Living room, Kitchen, Dining room |
| 4 | Laundry Day | Laundry, Kitchen, Backyard |
| 5 | Nap Attack | Bedroom, Bathroom, Hallway, Kids' room |
| 6 | Garage Grumbles | Garage, Kitchen, Living room, Laundry |
| 7 | Dinner Party Disaster | Dining room, Kitchen, Living room, Hallway |
| 8 | Gnome Wars | Backyard, Kitchen, Living room, Bathroom, Garage |
| 9 | Midnight Snack | Bedroom, Kids' room, Hallway, Kitchen, Bathroom |
| 10 | Grand Finale | Living room, Kitchen, Dining room, Bathroom, Bedroom |

## Pranks (hotspot + item)
Whoopee cushion in the armchair · mustard in the milk (fridge) · pepper in the kettle (stove) · glue on the chair · hide the TV remote batteries ·
soap on the bathroom floor · cling film on the toilet · blue dye in the shower head · toothpaste swap (hot sauce) · rubber spider in the bed ·
alarm clock set to 4 AM · marbles on the hallway floor · bucket of water over the door · pink sock in the white wash · bubble bath in the washer ·
loosen the lawnmower bolts · garden sprinkler under the lounger · garden gnome army · dog treats in his slipper (Biscuit chases him) · fake mouse in the cereal ·
shaving foam in the slippers · drum kit hidden in the kids' room.

## Rules as built
- 100 pts per prank, +50 combo if within 15 s of the previous one. Audience = score / (100 x pranks). Stars: finish = 1, audience >= 60% = 2, >= 90% = 3. Saved in PlayerPrefs `tt_stars_<i>`; next level unlocks once the previous has a star; `?unlock=1` unlocks all.
- After `need` pranks the EXIT badge appears at the front door; all pranks = auto win; time up wins only if `need` is met; caught = fail.
- Detection: suspicion builds in the cone (tiptoe 0.6x range, sitting 2.8 range, night 0.82x, rage widens/speeds), >0.3 alert, 1.0 chase. Hidden Pip is invisible.
- Biscuit: sleeps, wakes on running/noise nearby, barks (Crabtree searches the spot); dog-treat prank makes him chase Crabtree.
- Screens: menu -> level select (stars/locks) -> intro card -> play (HUD: prank checklist, audience bar, rage bar, tiptoe, inventory) -> pause (resume/restart/levels/sound) -> results (stars, retry/levels/next).
- Audio: `tools/build_audio.py` synthesises all SFX + a 16-bar music loop into Assets/Resources/sfx.

## Testing
- `tools/play.py URL OUT levels speed`: runs `check` (reachability, triggers, items) then an autoplay bot (predicts Crabtree's cone along his route, hides while waiting) on each level; prints `RESULT ...` lines + console errors. `BOTLOG=1` dumps bot decisions. `TIP_DEV=1 ./build.sh` = development build with full stack traces.
- `tools/shots.py URL OUT`: menu/levels/intro/play/pause/night/results screenshots.
- `tools/portal_deploy.py`: scoped digest deploy of /tiptoe/* + one home card (run under `flock /workspace/atallah-games-deploy.lock`).
