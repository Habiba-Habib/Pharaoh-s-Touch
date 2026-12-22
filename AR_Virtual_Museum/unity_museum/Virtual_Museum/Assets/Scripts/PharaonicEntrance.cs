using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

namespace PharaohsTouch
{
    // Decorative additions to the existing entrance. The open passage stays walkable.
    public sealed class PharaonicEntrance : MonoBehaviour
    {
        private readonly List<Object> owned = new List<Object>();
        private Material sandstone, gold, lapis, turquoise, wood;
        private readonly Transform[] doors = new Transform[2];
        private AvatarModeManager visitorMode;
        private FirstPersonGalleryController visitor;
        private bool opening;
        private float doorAngle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (SceneManager.GetActiveScene().name != "TutankhamunGallery") return;
            var frame = GameObject.Find("Main Entrance Frame");
            if (frame == null || frame.GetComponentInChildren<PharaonicEntrance>() != null) return;
            var root = new GameObject("Pharaonic Entrance Decoration");
            root.transform.SetParent(frame.transform, false);
            root.transform.localPosition = new Vector3(0, 0, -13.15f);
            root.AddComponent<PharaonicEntrance>().Build();
        }

        private Material Stone(Color color, float metallic, float smoothness)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var material = new Material(shader) { hideFlags = HideFlags.DontSave };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            else material.color = color;
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            owned.Add(material);
            return material;
        }

        private void Build()
        {
            sandstone = Stone(new Color(.55f, .39f, .22f), .03f, .35f);
            gold = Stone(new Color(.83f, .57f, .20f), .72f, .62f);
            lapis = Stone(new Color(.025f, .10f, .23f), .20f, .48f);
            turquoise = Stone(new Color(.035f, .38f, .40f), .22f, .43f);
            wood = Stone(new Color(.16f, .065f, .028f), .05f, .42f);
            DecorateFace(false);
            DecorateFace(true);
            DoorLeaf(-1);
            DoorLeaf(1);
            BuildCourtyard();
            visitorMode = FindFirstObjectByType<AvatarModeManager>();
            visitor = FindFirstObjectByType<FirstPersonGalleryController>();
        }

        private Transform Group(string name, Transform parent, Vector3 position, Quaternion rotation)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            group.localPosition = position;
            group.localRotation = rotation;
            return group;
        }

        private Transform Shape(PrimitiveType type, string name, Transform parent, Vector3 pos,
            Vector3 scale, Material material, Quaternion rotation)
        {
            var obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = pos;
            obj.transform.localRotation = rotation;
            obj.transform.localScale = scale;
            var collider = obj.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            obj.GetComponent<Renderer>().sharedMaterial = material;
            return obj.transform;
        }

        private void Block(Transform parent, string name, Vector3 pos, Vector3 size, Material material, float angle = 0)
        {
            Shape(PrimitiveType.Cube, name, parent, pos, size, material, Quaternion.Euler(0, 0, angle));
        }

        private void Disk(Transform parent, Vector3 pos, float diameter, float thickness, Material material)
        {
            Shape(PrimitiveType.Cylinder, "Carved disk", parent, pos,
                new Vector3(diameter, thickness / 2, diameter), material, Quaternion.Euler(90, 0, 0));
        }

        private void DecorateFace(bool reverse)
        {
            var face = Group(reverse ? "Outer portal relief" : "Gallery portal relief", transform,
                Vector3.zero, Quaternion.Euler(0, reverse ? 180 : 0, 0));
            foreach (float side in new[] { -1f, 1f })
            {
                float x = side * 3.68f;
                TaperedPier(face, x);
                Block(face, "Pier foot", new Vector3(x, .18f, .58f), new Vector3(1.43f, .32f, .65f), sandstone);
                Block(face, "Gold foot molding", new Vector3(x, .39f, .64f), new Vector3(1.36f, .10f, .62f), gold);
                Block(face, "Lapis pier inset", new Vector3(x, 2.70f, .84f), new Vector3(.49f, 4.34f, .07f), lapis);
                foreach (float edge in new[] { -.27f, .27f })
                    Block(face, "Gold inset border", new Vector3(x + edge, 2.70f, .89f),
                        new Vector3(.045f, 4.42f, .045f), gold);
                for (int i = 0; i < 7; i++)
                {
                    float y = .83f + i * .61f;
                    Block(face, "Diamond relief", new Vector3(x, y, .90f), new Vector3(.23f, .23f, .045f), gold, 45);
                    Block(face, "Stone inset", new Vector3(x, y, .93f), new Vector3(.12f, .12f, .035f), turquoise, 45);
                }
                Block(face, "Pier capital", new Vector3(x, 5.18f, .60f), new Vector3(1.08f, .23f, .64f), gold);
                // Repeated colored bands follow the existing jambs.
                Block(face, "Jamb enamel", new Vector3(side * 2.85f, 2.55f, .61f),
                    new Vector3(.16f, 4.95f, .12f), lapis);
                for (int i = 0; i < 12; i++)
                    Block(face, "Jamb bead", new Vector3(side * 2.85f, .38f + i * .39f, .69f),
                        new Vector3(.11f, .07f, .055f), gold);
            }
            Block(face, "Cavetto cornice", new Vector3(0, 6.81f, .49f), new Vector3(8.65f, .22f, .54f), sandstone);
            Block(face, "Cornice gold edge", new Vector3(0, 6.68f, .75f), new Vector3(8.5f, .07f, .12f), gold);
            // Winged sun disk above the doorway.
            Disk(face, new Vector3(0, 6.35f, .75f), .51f, .13f, gold);
            Disk(face, new Vector3(0, 6.35f, .83f), .35f, .06f, turquoise);
            foreach (float side in new[] { -1f, 1f })
            {
                Block(face, "Wing spine", new Vector3(side * 1.34f, 6.47f, .73f),
                    new Vector3(2.15f, .12f, .12f), gold, side * 2);
                for (int i = 0; i < 9; i++)
                {
                    float x = side * (.43f + i * .22f);
                    Block(face, "Lapis feather", new Vector3(x, 6.28f + i * .012f, .76f),
                        new Vector3(.14f, .29f - i * .012f, .07f), lapis, side * 24);
                    Block(face, "Feather edge", new Vector3(x + side * .06f, 6.28f + i * .012f, .80f),
                        new Vector3(.035f, .27f - i * .012f, .045f), gold, side * 24);
                }
            }
        }

        private void TaperedPier(Transform parent, float x)
        {
            var mesh = new Mesh { name = "Tapered sandstone pier" };
            float b = .62f, t = .42f, low = .38f, high = 5.12f, back = .18f, front = .81f;
            Vector3[] p = {
                new Vector3(x-b,low,back), new Vector3(x+b,low,back),
                new Vector3(x+t,high,back), new Vector3(x-t,high,back),
                new Vector3(x-b,low,front), new Vector3(x+b,low,front),
                new Vector3(x+t,high,front), new Vector3(x-t,high,front) };
            int[][] faces = { new[]{4,5,6,7}, new[]{1,0,3,2}, new[]{0,4,7,3},
                new[]{5,1,2,6}, new[]{3,7,6,2}, new[]{0,1,5,4} };
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            foreach (var f in faces)
            {
                int n = vertices.Count;
                foreach (int i in f) vertices.Add(p[i]);
                triangles.AddRange(new[]{ n, n+1, n+2, n, n+2, n+3 });
            }
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            owned.Add(mesh);
            var obj = new GameObject("Battered sandstone pylon", typeof(MeshFilter), typeof(MeshRenderer));
            obj.transform.SetParent(parent, false);
            obj.GetComponent<MeshFilter>().sharedMesh = mesh;
            obj.GetComponent<MeshRenderer>().sharedMaterial = sandstone;
        }

        private void DoorLeaf(float side)
        {
            var leaf = Group("Closed carved door leaf", transform, new Vector3(side * 2.60f, 0, -.20f),
                Quaternion.identity);
            float inward = -side;
            doors[side < 0 ? 0 : 1] = leaf;
            var collider = leaf.gameObject.AddComponent<BoxCollider>();
            collider.center = new Vector3(inward * 1.30f, 2.52f, 0);
            collider.size = new Vector3(2.60f, 5.04f, .20f);
            Block(leaf, "Door timber", new Vector3(inward * 1.30f, 2.52f, 0),
                new Vector3(2.60f, 5.04f, .16f), wood);
            foreach (float face in new[] { -1f, 1f })
            {
                float z = face * .10f;
                foreach (float u in new[] { .10f, 2.50f })
                    Block(leaf, "Door gold stile", new Vector3(inward*u, 2.52f, z), new Vector3(.075f,4.90f,.045f), gold);
                for (int row = 0; row < 5; row++)
                {
                    float y = .18f + row * 1.10f;
                    Block(leaf, "Door cross rail", new Vector3(inward*1.30f, y, z),
                        new Vector3(2.43f,.07f,.045f), gold);
                    if (row == 4) continue;
                    for (int col = 0; col < 3; col++)
                    {
                        float u = .48f + col * .81f;
                        Block(leaf, "Enamel panel", new Vector3(inward*u, y+.55f, z),
                            new Vector3(.52f,.83f,.035f), lapis);
                        Block(leaf, "Inlaid lozenge", new Vector3(inward*u, y+.55f, z+face*.035f),
                            new Vector3(.24f,.24f,.035f), gold, 45);
                    }
                }
                Disk(leaf, new Vector3(inward * 2.28f, 2.48f, z + face * .075f), .20f, .08f, gold);
            }
        }

        private void SolidArea(string name, Vector3 center, Vector3 size)
        {
            var obj = new GameObject(name, typeof(BoxCollider));
            obj.transform.SetParent(transform, false);
            obj.transform.localPosition = center;
            obj.GetComponent<BoxCollider>().size = size;
        }

        private void BuildCourtyard()
        {
            Block(transform, "Courtyard foundation", new Vector3(0, -.23f, -5.35f),
                new Vector3(15, .46f, 10.9f), sandstone);
            SolidArea("Courtyard floor", new Vector3(0, -.23f, -5.35f), new Vector3(15, .46f, 10.9f));
            Block(transform, "Processional path", new Vector3(0, .008f, -5.35f),
                new Vector3(4.3f, .016f, 10.5f), lapis);
            foreach (float side in new[] { -1f, 1f })
            {
                Block(transform, "Path gold border", new Vector3(side * 2.18f, .02f, -5.35f),
                    new Vector3(.08f, .025f, 10.5f), gold);
                Block(transform, "Courtyard parapet", new Vector3(side * 7.27f, .39f, -5.35f),
                    new Vector3(.44f, .78f, 10.9f), sandstone);
                Block(transform, "Parapet cap", new Vector3(side * 7.27f, .80f, -5.35f),
                    new Vector3(.52f, .09f, 10.9f), gold);
                SolidArea("Courtyard side boundary", new Vector3(side * 7.27f, 1.1f, -5.35f),
                    new Vector3(.50f, 2.2f, 10.9f));
                for (int i = 0; i < 9; i++)
                    Block(transform, "Path inlay", new Vector3(side * 1.90f, .025f, -.65f - i * 1.15f),
                        new Vector3(.15f, .025f, .15f), turquoise, 45);
            }
            Block(transform, "Courtyard end wall", new Vector3(0, .39f, -10.65f),
                new Vector3(15, .78f, .42f), sandstone);
            SolidArea("Courtyard end boundary", new Vector3(0, 1.1f, -10.65f), new Vector3(15, 2.2f, .45f));

            var facade = Group("Exterior temple facade", transform, Vector3.zero, Quaternion.Euler(0, 180, 0));
            foreach (float side in new[] { -1f, 1f })
            {
                Block(facade, "Sandstone facade wing", new Vector3(side * 6.1f, 3.35f, .30f),
                    new Vector3(3.7f, 6.7f, .35f), sandstone);
                for (int i = 0; i < 2; i++)
                {
                    float x = side * (5.15f + i * 1.65f);
                    Block(facade, "Exterior pilaster", new Vector3(x, 3.25f, .57f),
                        new Vector3(.48f, 6.1f, .35f), sandstone);
                    Block(facade, "Pilaster lapis inlay", new Vector3(x, 3.25f, .77f),
                        new Vector3(.17f, 5.5f, .06f), lapis);
                    Block(facade, "Pilaster capital", new Vector3(x, 6.30f, .62f),
                        new Vector3(.82f, .24f, .47f), gold);
                }
            }
            Block(facade, "Exterior cornice", new Vector3(0, 7.12f, .35f), new Vector3(16.2f, .45f, .7f), sandstone);
            Block(facade, "Cornice trim", new Vector3(0, 7.38f, .48f), new Vector3(16.4f, .12f, .75f), gold);
            for (int i = -12; i <= 12; i++)
                Block(facade, "Cornice enamel", new Vector3(i * .62f, 7.08f, .73f),
                    new Vector3(.28f, .20f, .06f), i % 2 == 0 ? lapis : turquoise);
            foreach (float side in new[] { -1f, 1f })
            {
                var lightObject = new GameObject("Courtyard warm light", typeof(Light));
                lightObject.transform.SetParent(transform, false);
                lightObject.transform.localPosition = new Vector3(side * 3.8f, 4.7f, -2.1f);
                var light = lightObject.GetComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, .73f, .42f);
                light.intensity = 38;
                light.range = 10;
            }
        }

        private void Update()
        {
            if (!opening && !MuseumVisitorMenu.IsOpen)
            {
                if (visitorMode == null) visitorMode = FindFirstObjectByType<AvatarModeManager>();
                Transform person = visitorMode != null ? visitorMode.ActiveVisitor :
                    visitor != null ? visitor.transform : null;
                if (person != null)
                {
                    Vector3 local = transform.InverseTransformPoint(person.position);
                    bool near = Mathf.Abs(local.x) < 3.1f && Mathf.Abs(local.z) < 3.2f && local.y > -1 && local.y < 3;
                    if (near && ((Keyboard.current?.fKey.wasPressedThisFrame ?? false) ||
                        (MuseumVisitorMenu.MouseLookActive && (Mouse.current?.leftButton.wasPressedThisFrame ?? false))))
                        opening = true;
                }
            }
            if (!opening) return;
            doorAngle = Mathf.MoveTowards(doorAngle, 88f, 75f * Time.deltaTime);
            if (doors[0] != null) doors[0].localRotation = Quaternion.Euler(0, -doorAngle, 0);
            if (doors[1] != null) doors[1].localRotation = Quaternion.Euler(0, doorAngle, 0);
        }

        private void OnGUI()
        {
            if (opening || MuseumVisitorMenu.IsOpen) return;
            Transform person = visitorMode != null ? visitorMode.ActiveVisitor :
                visitor != null ? visitor.transform : null;
            if (person == null) return;
            Vector3 local = transform.InverseTransformPoint(person.position);
            if (Mathf.Abs(local.x) >= 3.1f || Mathf.Abs(local.z) >= 3.2f || local.y <= -1 || local.y >= 3) return;
            var style = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter };
            style.normal.textColor = new Color(1f, .83f, .48f);
            GUI.Label(new Rect(Screen.width / 2f - 180, Screen.height * .72f, 360, 40), "Press F to open the museum doors", style);
        }

        private void OnDestroy()
        {
            foreach (var item in owned) if (item != null) Destroy(item);
        }
    }
}
