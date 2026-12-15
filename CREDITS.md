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
