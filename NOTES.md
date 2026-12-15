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
