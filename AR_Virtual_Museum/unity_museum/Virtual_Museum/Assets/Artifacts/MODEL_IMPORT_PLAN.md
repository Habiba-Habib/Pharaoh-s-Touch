# Stage 3 Licensed Model Import Plan

No artifact model is currently present in this project. Sketchfab's download API returned HTTP 401 without an authenticated account, so the project contains professional display cases and empty import slots only. Do not replace these slots with primitives.

## Recommended verified candidates

### Tutankhamun's Golden Mask

- Model: **Tutankhamun Gold Mask** by amirfiala1
- Page: https://sketchfab.com/3d-models/tutankhamun-gold-mask-992c57047cdf4412b970ad798d5ad0c9
- License: Creative Commons Attribution (CC BY)
- Suggested download: FBX or OBJ if offered; otherwise download glTF and convert to FBX in Blender before Unity import.
- Important: This is an artist reconstruction based on another model and photographic textures, not a verified museum scan.

### Golden Throne

- Model: **Reproduction of the Throne of King Tutankhamun** by Peter Der Manuelian
- Page: https://sketchfab.com/3d-models/reproduction-of-the-throne-of-king-tutankhamun-5253bc094adb4ce7bb68f370d1f56301
- License: CC Attribution-NonCommercial-ShareAlike (CC BY-NC-SA)
- Suggested download: FBX or OBJ if offered; otherwise glTF converted to FBX.
- Restriction: Non-commercial study use only; attribution and ShareAlike are required.
- Important: This is a photogrammetry model of a 1929 reproduction in Harvard's collection, not the ancient original.

### Royal Jewelry and Amulets

- Model: **Ancient Egyptian Jewelry** by Mayantique
- Page: https://sketchfab.com/3d-models/ancient-egyptian-jewelry-7fc4496e06b74293b23b24afc28b46e6
- License: Creative Commons Attribution (CC BY)
- Suggested download: FBX or OBJ; preserve texture files beside the model.
- Important: The creator describes it as a low-poly reconstruction of a Tutankhamun scarab pectoral, not a museum scan.
- Additional museum model: **Amulet of Isis and Horus | NCMA Explore**
- Page: https://sketchfab.com/3d-models/amulet-of-isis-and-horus-ncma-explore-dae262f0dc5247f5a37be09ce4f17a1b
- License: Creative Commons Attribution (CC BY)

### Ushabti Figures

- Model: **Overseer Ushabti | NCMA Explore**
- Page: https://sketchfab.com/3d-models/overseer-ushabti-ncma-explore-e8cae22da5564423b7991beb8f84c9bd
- License: Creative Commons Attribution (CC BY)
- Suggested download: FBX or OBJ if offered; otherwise glTF converted to FBX.
- Important: This is a genuine museum object from Dynasty 21, circa 1069–945 BCE, not one of Tutankhamun's own ushabti figures. The in-gallery label therefore marks its period for verification.

## Still requiring a suitable exact model

### Royal Chariot

No complete, downloadable, well-documented Tutankhamun chariot model was verified. A downloadable photogrammetry model exists only for an **Egyptian Chariot Wheel, 18th Dynasty**, which is not a complete chariot and must not be substituted as one.

- Related wheel model: https://sketchfab.com/3d-models/edc7f1fc2d574d5ca65f362717bc2b49
- License: Creative Commons Attribution (CC BY)

### Canopic Shrine

No exact downloadable model of Tutankhamun's full canopic shrine was verified. The NCMA canopic jar below is a different artifact and must not be presented as Tutankhamun's shrine.

- Related museum reference model: **Canopic Jar | NCMA Explore**
- Page: https://sketchfab.com/3d-models/canopic-jar-ncma-explore-58768265e9a44bb78d0cab5bd66192db
- License: Creative Commons Attribution (CC BY)

## Import workflow

1. Sign in to Sketchfab and download the chosen model under its stated license.
2. Prefer FBX or OBJ for direct Unity 6 import. Keep OBJ, MTL, and textures together.
3. If only GLB/glTF is offered, open it in Blender and export FBX. The project intentionally does not add a glTF package yet.
4. Place each model and its textures in the matching folder under `Assets/Artifacts`.
5. Drag the imported prefab under the scene object named `ARTIFACT MODEL SLOT - PENDING LICENSED IMPORT`.
6. Record creator, source URL, license, and attribution text beside the imported asset.
7. Adjust scale and position only after checking the source object's real dimensions.
