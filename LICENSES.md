# Third-party assets

The repository is public while this game is being built, so every asset brought in from outside is
recorded here with its source and its licence. Everything below is CC0 (public domain): no
attribution is required, and nothing here restricts commercial use or redistribution.

## Textures — ambientCG (https://ambientcg.com), CC0

| File in the repo | Source asset | Licence |
| --- | --- | --- |
| `Assets/Textures/pbr/mud/Color.jpg`, `NormalGL.jpg`, `Roughness.jpg` | ambientCG `Ground109` (1K JPG) — https://ambientcg.com/view?id=Ground109 | CC0 |
| `Assets/Textures/pbr/drygrass/Color.jpg`, `NormalGL.jpg`, `Roughness.jpg` | ambientCG `Grass005` (1K JPG) — https://ambientcg.com/view?id=Grass005 | CC0 |
| `Assets/Textures/pbr/cracked/Color.jpg`, `NormalGL.jpg`, `Roughness.jpg` | ambientCG `Ground048` (1K JPG) — https://ambientcg.com/view?id=Ground048 | CC0 |

ambientCG's licence text: https://ambientcg.com/license — all assets are CC0 1.0 Universal.

## Sky — Poly Haven (https://polyhaven.com), CC0

| File in the repo | Source asset | Licence |
| --- | --- | --- |
| `Assets/Textures/sky/dawn_field.hdr` | Poly Haven HDRI `bloem_field_sunrise` (1K HDR) — https://polyhaven.com/a/bloem_field_sunrise | CC0 |

Poly Haven's licence text: https://polyhaven.com/license — all assets are CC0.

## Previously in the project

The train scene's textures under `Assets/Textures/` were fetched earlier from ambientCG by
`scripts/fetch-textures.sh` and are CC0 for the same reason. The locomotive model and its textures
came from the user's friend and are not covered by this file; they are not part of the farm scene.

## Town facade tiles (2 Jan 2027)

`Assets/Textures/town/facade_tile_1..4.png` are our own work, drawn by `tools/facade_tiles.py`: a
window, a balcony railing, an air-conditioning unit, a satellite dish and a storey line on the sand and
beige walls Egyptian blocks are painted. One tile is one bay by one storey (3.5 m by 3.0 m) and the
town's building boxes are clad in them. No third-party texture is cut up to make them: an earlier build
did cut them out of the facade atlas, and that version is replaced.
