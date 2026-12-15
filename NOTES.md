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
