# Credits

## Third-party assets in this project

| Asset | Author / source | Licence | Where it is used |
| --- | --- | --- | --- |
| Railway track kit: 8 m straight module (`Assets/Models/rail_straight.fbx`) | vinish.dev, https://vinish.dev/free-3d-models/railway-track-kit | CC BY 4.0 | Real rails, sleepers and base plates along the stretches the camera looks at closely |
| PBR textures: Concrete034, Gravel023, Gravel043, Metal027, PaintedMetal004, Planks009, Plaster001, Ground037, Rust004 | ambientCG, https://ambientcg.com | CC0 | Ballast, sleepers, concrete, steel, rust, ground |
| Painted wooden bench | Poly Haven, https://polyhaven.com | CC0 | Platform furniture |
| ENR-style diesel and coach | Poly Haven / project source, see `Assets/ThirdParty/RollingStock` | CC0 | Rolling stock in the scene |
| Terrain tiles (SRTM 1 arc second, tile N30E031) | AWS Terrain Tiles, https://s3.amazonaws.com/elevation-tiles-prod/skadi/ | Public domain | Ground elevation along the corridor |
| Railway alignment | OpenStreetMap contributors, via the Overpass API | ODbL | The corridor's path, sampled into `Assets/Editor/OsmPath.cs` |

CC BY 4.0 requires attribution: the credit above must stay with any published render or build.

## Data

- The alignment is OpenStreetMap data, © OpenStreetMap contributors, available under the
  Open Database Licence.
- Ground elevation is SRTM, public domain, distributed through the AWS Terrain Tiles bucket.

## Railway Track Module Kit (concrete straight, PCC parts)
- Source: https://3d.freegameui.net/en/models/railway-track-module-kit (Free Game 3D Assets)
- Licence: CC0 1.0 Universal (public domain), commercial use allowed, no attribution required
- Files used: Assets/Models/trackkit/track_kit.obj (11,240 tris, 10 m straight module) and
  kit_basecolor.png / kit_normal.png / kit_orm.png, extracted from the published GLB and
  downscaled to 1024 px. Used for a side-by-side comparison beside the corridor.

## Trainz assets supplied by the user (Dec 2026)

Imported on the user's instruction and on his assertion that he knows the authors. Recorded
here because the terms are the original authors', not ours, and this list is the only record.

| Asset | kuid | Author in config | Licence field | Used for |
| --- | --- | --- | --- | --- |
| RZD Kupe (017-10506) passenger coach, Egyptian repaint | kuid2:686850:8506:1 | Dimokus93; model and textures by Anton Ivanyuta and Dimitriy Goloshevskiy | yes - "Producted by Dimokus93. Copyright 2016. All rights reserved." | Assets/Models/user_coach.fbx |
| 68-4095 passenger bogie | kuid:482329:100252 and kuid:482329:100250 | Vyacheslav Sukharev (model) | none | part of user_coach.fbx |
| genral_Mostafa diesel locomotive | kuid:-2:211348963 | description "Mostafa Essam"; no author field | none | converted, not yet in the scene |
| AGe__-0 diesel locomotive with its bogie | kuid2:252:21090:1, bogey kuid2:292:21041:1 | description "by hossam hassan"; bogie author "GM 22 W", organisation "FAROUK ELMALAH" | none | Assets/Models/ge - the primary locomotive |

The locomotive's own bogey, kuid:473973:100646, is declared in its config but is not in the
archive the user sent, so the locomotive has no running gear yet.

The user says hossam hassan is a friend of his, so permission to use the locomotive rests on the
user's assertion, not on any document held here. Same basis as the coach.
