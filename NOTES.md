# Notes for the next session

## Rolling stock: where trains actually come from

The trains in the scene do not come from `SceneBuilder.BuildTrains`. That method and the
`BuildTrain` it calls are dead code: nothing calls `BuildTrains()`, so nothing inside it
ever runs.

What places rolling stock is `RollingStockProps.Build(TrackX(3))`, called from
`SceneBuilder.Build`. It loads the CC0 models under `Assets/ThirdParty/RollingStock/`
(`ENRStyleDiesel`, 20.5 m long, and `ENRStyleCoach`, 25.4 m long) and lays them out along
the tracks.

What follows from that, so nobody repeats the work:

- The scanned loco (`Assets/Models/loco_final.fbx`, `Assets/Models/loco_final.obj` and the
  loader `Assets/Editor/LocoObjLoader.cs`) is never loaded, because the only code that
  refers to it is the dead `BuildTrain`. Three separate import fixes were made chasing a
  model that was never asked for. None of them could have worked.
- The red body seen from inside the cab in the platform frames is `ENRStyleDiesel`, not a
  fallback box.
- To change the locomotive in the scene, change `RollingStockProps`, not
  `SceneBuilder.BuildTrain`.

## The alignment

The corridor follows the real OpenStreetMap alignment of the Ramses to Shubra El Kheima
line, 7,663 m, sampled at 5 m into `Assets/Editor/OsmPath.cs`. Everything outdoors is
generated from position and heading along that table, so replacing the table replaces the
line. The Ramses station block is built in its own straight frame and is anchored to the
start of the table.

Only two railway stations exist on this stretch: Ramses and Shubra El Kheima. The stations
between them (Massara, Al-Mezallat, Al-Khalafawy, Sainte Teresa, Koliet El-Zeraa) are Cairo
Metro Line 2, about a kilometre west of the railway.

## Art rules from the user, in his words

Two rules govern every build from now on. They are his, not ours.

1. Realistic 3D, never cartoon. Stylised low-poly packs are out, however convenient.
2. Legibility. "قصدي الجرفيك و وضوح السكه": the graphics, and the track reading clearly.
   The rail, the sleeper and the ballast must each be clearly separated and readable at cab
   height, not three shades of the same grey blending into one mass.

What rule 2 means in practice, as a checklist for the look pass:

- Haze and fog stay light and far. Heavy haze is what made earlier frames read as a wash.
  The horizon may fade; the track must stay crisp.
- Tonal separation on the track: bright polished rail head, dark web, rusted foot, sleepers
  clearly darker than the ballast, ballast stones readable as stones at eye level.
- No noisy textures that turn to mush at distance. Detail at the scale the camera sees,
  mip-mapped so it stays clean rather than sparkling.
- Directional light with real shadows. Shadow is what gives the track its shape and stops
  it reading flat.
- The same rule everywhere: station, buildings, ground. Clean shapes, clear separation.

## The rolling-stock contract

Every vehicle in the scene goes through one contract, so replacing a model is an asset change
and not a rebuild.

- `Assets/Scripts/RollingStockView.cs` is the contract the game talks to. It holds the wheel
  list and turns each wheel by the distance it would roll. Nothing in game code refers to a
  model by name.
- `Assets/Editor/RollingStock.cs` is the builder. `Fit` puts the body at a known length along
  Z with its bottom on the rail; `Attach` finds the wheels and attaches the contract.
- A model drops in cleanly when it has a single root, any scale and up-axis, and wheel nodes
  whose names start with `wheel` (the loco's are `wheel_00` ... `wheel_11`, one per wheel).
  A wheel's axle is its thinnest axis; the other two sides give the radius.
- A model with no wheel nodes is still accepted: wheels are built to the spec (two bogies, two
  axles each, cylinders whose axle is X) and hung under the body. That is what the scanned loco
  uses, because a scan has no separate wheels.
- `Assets/Editor/UserLoco.cs` is the user's vehicle: `Assets/Models/user_loco.(fbx|obj|glb)`
  when it exists, otherwise the scanned loco already in the project. It rides the line a fixed
  distance ahead of the cab camera (`Assets/Scripts/LocoRide.cs`), so the player watches their
  own vehicle on the rails.

Provenance, recorded because it decides what we may ship: the scanned loco
(`Assets/Models/loco_final.*`) came from the user as a GLB on 15 Dec 2026, exported by trimesh
with no materials, no rig and no licence attached. It is in the project on his say-so and its
terms are unconfirmed. Anything that replaces it must carry a source and a licence in
CREDITS.md before it ships.

## Settled: the headlights (closed by him 30 Dec 2026, 02:21)

He looked at the two configurations and closed it in his own words: "خلي عاكس الزجاج وخلاص لحد
ما نخلص" - keep the glass reflection, and that is it until we are finished.

So this is the frozen configuration and no later build may drift from it:

- the model's own two lamps in its two recesses, plus the upper pair on the red band at
  `UpperLampLateral 0.42`, `UpperLampHeight 3.85`, `UpperLampDiameter 0.20` in
  `Assets/Scripts/NightMode.cs` (`SetUpperLamps`, switchable, both on in the night frames);
- the windscreen glass keeps its reflection. Do not make it matte, do not swap the material,
  do not remove the reflection to "clean up" a frame.

Not to be reopened: the lamp count, the lens size, the glass, or the upper pair's position.
If a change would alter any of them, say so before pushing, not after.

## The line to Kafr El-Dawwar: real data, the offset, and how it is cut

Measured from OpenStreetMap on 30 Dec 2026, by building a graph of the railway ways and taking the
shortest path between the station nodes, not from a timetable:

- Misr to Sidi Gaber: 4,517 m on the OSM running line. Our built track is 4,935 m for the same two
  stations, because our path runs through the platform loops, which is real track but is not the
  running line. Both are correct; they measure different paths.
- Sidi Gaber to Kafr El-Dauwar: 21,504 m of plain line, with no intermediate station of any kind
  between them (checked against every railway=station node in the bbox).
- Misr to Kafr El-Dauwar: 26,017 m, which matches the published 26 km.

The reconciliation, approved by Main at 04:54:

- The built geometry does not move. XS/ZS are the world, and s stays the arc length along the built
  track, so everything placed by chainage stays exactly where it is.
- The 418 m difference (4,935 - 4,517) is carried as a constant offset into the extension and logged
  here. Kafr El-Dawwar therefore lands at about 26.0 km on our chainage.
- The offset is constant only because there is no station with loops between Sidi Gaber and Kafr
  El-Dauwar. At any future station, the drift is measured as (built arc length between two stations)
  minus (OSM running-line distance between the same two) and logged, never assumed.

How the line is cut (approved as a technical call, Main 04:54):

- Sectors of about 2.5 km, eight of them from Misr to Kafr El-Dawwar.
- Boundaries in open ground: never inside a station, never on a turnout.
- What the phone holds at once: the sector the train is in and the one ahead, about 5 km of
  geometry, which is the load it carries today at 6.4 km.
- The next sector loads 1 km before its boundary, with 200 m of overlap, so no seam shows.
- One path table for the whole line (about 7,000 samples, 56 KB), not one per sector.

Nothing of the extension is built. This is the record of the numbers and the plan.
