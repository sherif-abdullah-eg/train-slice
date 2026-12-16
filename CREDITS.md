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
