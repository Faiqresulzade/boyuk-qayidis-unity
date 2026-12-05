# View-model hands

- `vm_hands.py` — the gloves and sleeves fitted round the AK-74M (gun space: grip at the origin, +z to the muzzle) →
  `data/export/viewmodel/ak74m_hands.json` (`left`, `right`; submesh glove / sleeve). PlayerSetup turns it into meshes.
- `render.py`, `views.py`, `reload.py` — a small software renderer to check them without Unity: the player's view,
  four views round the gun, and the reload (ViewmodelRig + ViewmodelReload) frame by frame.
  Needs the licensed rifle: `BQ_ASSETS=/path/to/boyuk-qayidis-assets`, numpy, Pillow, scipy; the camo preview texture
  `Ch49_1002_Diffuse.jpg` (512 px copy of the soldier's second atlas) in the working folder.
