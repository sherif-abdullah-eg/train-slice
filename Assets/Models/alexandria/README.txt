ALEXANDRIA MISR RAILWAY STATION - game-ready model
=================================================

CONTENTS
  alexandria_misr_station.obj      the whole station, one mesh, split into OBJ groups
  alexandria_misr_station.mtl      materials (18)
  textures/*.png    512x512 tiling textures, referenced by the MTL
  README.txt        this file

UNITS AND AXES
  One unit = one metre. Y is up. The model is in the standard OBJ
  right-handed frame with Y up, which is also Unity's convention, so it
  imports with no rotation.
    +X  = east, across the station (the shed is 52 m wide, the head
          building 96 m)
    +Z  = along the tracks, away from the forecourt: into the trainshed
          and out toward the track throat
    -Z  = out through the facade into the forecourt / Saad Zaghloul square
    +Y  = up
  ORIGIN: the centre of the main entrance, on the forecourt facade, at
  ground level (y = 0). So the facade plane is z = 0, the trainshed runs
  z = 22 to z = 132, the track throat ends at z = 190, and the forecourt
  paving runs back to z = -78.
  The ground is one continuous flat surface at y = 0.00, with no
  trackbed and no trench. Rail top on every road should sit at y = 0.00,
  so the platform surface (y = 0.95) stands 0.95 m above the rails.
  Shed eaves y = 12.8,
  ridge y = 18.6. The lattice girder across the concourse end of the shed
  leaves 6.6 m clear above the rails, and the lowest truss underside is
  11.8 m, so a 4.3 m coach passes with room to spare.

OBJ GROUPS (you can delete or hide any of these)
  building            head building: forecourt facade, platform facade, roof
  trainshed           columns, trusses, roof, glazed ridge, gable, and the
                      long masonry wall down the east side of the platforms
  platforms           three island platforms under the shed, one side platform outside it
  throat              catenary masts and boundary walls beyond the shed
  platform_furniture  benches, bins, lamp posts, name boards, fire
                      extinguisher cabinets, hose reels on the columns
  forecourt           paving, palms, lamp posts

TRACK COORDINATES - lay your own track
  No track geometry is in the file. The ground is flat at y = 0.00
  everywhere the trackbed used to be. Seven parallel roads, standard
  gauge 1.435 m (rails at centreline +/- 0.7175 m), all running along Z
  from z = 0 to z = 300. Set the rail top of each road at y = 0.00:

    road   centreline x (m)   rail top y (m)   runs between
      1        -38.60             0.00        outside the side platform, west of it
      2        -23.35             0.00        side platform and first island platform
      3        -10.85             0.00        first and second island platforms
      4         -6.25             0.00        first and second island platforms
      5         +6.25             0.00        second and third island platforms
      6        +10.85             0.00        second and third island platforms
      7        +23.35             0.00        third island platform and the east wall

  Platform footprints, top surface y = 0.95:
    side platform (outside the shed)   x -36.50 .. -25.90,  z  22 .. 144
    first island platform              x -21.60 .. -12.60,  z  22 .. 144
    second island platform             x  -4.50 ..   4.50,  z  22 .. 144
    third island platform              x  12.60 ..  21.60,  z  22 .. 144
  Platform edge to the nearest rail face is 1.03 m on the island
  platforms. If your own track is deeper than 0 m below the rail head,
  either drop it into the ground or lift the whole station by that
  amount; nothing in the model depends on the trackbed.

MATERIALS (18)
  stone, render, brick, steel, glass_roof, glass_win, glass_blue,
  glass_yellow, paving, paving_red, white, red_dark, ballast, rail, dark,
  roof, foliage, red
  ballast.png and rail.png are included even though the model carries no
  track, in case you want them for your own trackwork.
  One material per kind of surface, not one per object. All opaque: the
  glazing is a bright opaque colour on purpose, so no alpha cutout, no
  transparency sorting and nothing to go wrong in a Unity import.
  Textures are 512x512 and tile; UVs are in metres divided by the tile
  size of each material, so texel density stays even.

TRIANGLE COUNT
  53398 triangles, 37183 vertices. Quads are written as quads; Unity
  triangulates them on import.

WHAT IS FAITHFUL TO THE PHOTOGRAPHS
  - The forecourt facade: projecting centre block with three tall glazed
    arches in a brick field and two round medallions, the stone archivolts
    and keystones, the clock towers with their pointed caps flanking the
    attic, the wings with their glazed arcade, brick panels, upper windows,
    dentilled cornice and openwork parapet.
  - The platform facade: two storeys of cream render with red brick
    panels, big round-arched glazed openings at platform level, upper
    windows, and the central pediment with its clock.
  - The trainshed: slender steel lattice columns standing on the island
    platform surfaces at their edges, at 11 m centres along the platforms,
    bowstring trusses with a curved bottom chord, glazing bars, three runs
    of glazing in each roof slope, the raised glazed ridge monitor and the
    rows of pendant lamps.
  - The track-end gable: blue glazed field with the wide yellow ribs, the
    horizontal transoms, the big semicircular fan of glazing over the
    concourse end, the clock in the gable head, the row of rosettes, the
    lattice girder across the bottom, and the crest at the apex.
  - The long wall down the east side of the platforms: cream render with
    repeated groups of three tall round-arched glazed openings, white
    framed doors and fanlights with radiating glazing bars, stone
    archivolts and keystones, a red brick band above them, a row of tall
    white framed windows above that, and the red hose reel cabinets on the
    piers between the groups, as in the photograph. The shed roof springs
    from the top of this wall.
  - The platforms: flat terracotta paving, flush stone edge stones along
    both edges and a narrow painted yellow safety line set in from them.
    One side platform outside the shed on the west side, the other three
    under it.
  - Platform furniture at regular intervals: benches, bins, lamp posts,
    name boards, red fire extinguisher cabinets and hose reels on the
    columns.

ASSUMPTIONS AND PLACEHOLDERS - please read
  Dimensions that are not visible in the photographs were chosen to look
  right and to fit the known overall length of the station. This is NOT a
  survey and not photogrammetry; do not scale anything off it.
  - Overall sizes: 96 m facade, 22 m deep head building, 52 m wide shed,
    110 m long shed, 13.4 m cornice on the centre block and 11.4 m on the
    wings, 12.8 m eaves, 18.6 m ridge, 0.95 m platforms, 11 m column bays.
  - Platforms are 122 m long, running from the head building 12 m past
    the end of the shed. The arcade rhythm of the side wall (16 groups of
    three arches at 6.9 m centres) and the window sizes are a plausible
    reconstruction, not measured.
  - Clear height above the rails is 6.6 m at the shed ends and 11.8 m
    under the trusses. An Egyptian National Railways coach is about 4.2 m
    from rail to roof, so it clears with roughly 2.4 m to spare.
  - The arch rhythm, window sizes and the exact number of bays in each
    wing are a plausible reconstruction from the photographs, not measured.
  - The centre block is 24 m wide with three 4 m arches; the wings are
    five bays each and sit lower than the centre block, as in the photos.
  - Window and arch glazing is opaque mid blue-grey (glass_win) with white
    frames and mullions on the side wall and stone frames on the facades;
    it is not transparent and has no reflections. The glazing bars are
    thin single quads, not modelled profiles.
  - The forecourt, the palms, the lamp posts and the platform furniture
    are placeholders: correct in character, generic in detail.
  - There is no track in the model at all: no rails, no sleepers, no
    ballast, no trackbed. The ground where the trackbed used to be is one
    continuous flat surface at y = 0.00, level with the forecourt, so you
    have a clean surface to lay your own track on. The seven road
    centrelines are listed under TRACK COORDINATES below. The catenary
    masts beyond the shed are kept as scenery.
  - Fire extinguisher cabinets, hose reels, benches, bins and name boards
    are simple equipment, right in placement, colour and proportion: the
    cabinets have a stand, a framed door and a label band, the reels are
    drums on brackets, the benches have end frames and slats, and the name
    boards are framed white panels on two posts. No lettering on the
    boards.
  - Overhead catenary inside the shed is not modelled (only the masts
    outside it).
  - The interior of the head building is not modelled: the arches are
    glazed a short way behind the facade, so nothing is visible inside.
  - No lettering anywhere: the name boards are blank panels, because text
    in a texture would need its own material and would not survive a
    re-export. Add your own signage.
  - Roof glazing and the gable are opaque, bright colours rather than real
    glass, as requested.
  - Not modelled: trains, people, ticket machines, signage text, the
    decorative ironwork inside the concourse, the minaret-like detail on
    the towers' caps.

LIGHTING NOTE
  The model has no lights, no emissive materials and no baked lighting.
  The roof glazing and the gable are bright opaque colours, so they read
  as daylight from inside, but a scene lit only by a directional light
  will leave the platforms in shadow. Set an ambient light or bake a
  lightmap for the interior to read the way it does in the preview
  renders.

HOW IT WAS BUILT
  Procedurally generated, one mesh, quads preserved, normals outward,
  no n-gons, no degenerate faces, no missing textures.
