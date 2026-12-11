# Burger ingredient visual contract

- **Purpose:** replace the blockout sphere/cylinder render meshes for buns and the raw patty while keeping Unity physics and cooking components untouched.
- **Required parts:** a rounded top bun with sesame seeds, a flatter bottom bun with a pale cut face, and a thick patty with a softly irregular edge and sparse seasoning.
- **Relations:** all three fit inside the current grabbable collider silhouettes; their meshes are centered on the existing Unity pivots. Sesame and seasoning are separate render meshes so the cooking color property block only tints the bread/meat body.
- **Style:** warm, friendly café food with smooth silhouettes and restrained detail. Low-poly was not requested.
- **Scale:** each source mesh is about 1 Unity unit across before the existing ingredient root scale is applied. The existing colliders define gameplay contacts and remain unchanged.
- **Runtime use:** Unity imports three body meshes plus sesame/seasoning detail meshes from one FBX. The body meshes reuse existing cooking materials.
- **Review views:** front three-quarter and top; check half shapes, flat assembly faces, seed distribution, patty thickness, and game-scale readability.
- **Export:** reproducible Blender Python source, editable `.blend`, Unity FBX, and one review render.

