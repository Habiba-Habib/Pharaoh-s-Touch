using System.Collections.Generic;
using UnityEngine;

namespace PharaohsTouch
{
    // Lightweight, rig-compatible visitor details. No external model or runtime animation package.
    public sealed class VisitorAppearance : MonoBehaviour
    {
        private readonly List<Object> owned = new List<Object>();
        private Material skin, hair, jacket, trousers, shoes, eye, white, lip, trim;
        private bool built;

        public void Build(Transform visitor)
        {
            if (built || visitor == null) return;
            built = true;
            Transform head = Find(visitor, "Head"), hairCap = Find(visitor, "Hair");
            Transform torso = Find(visitor, "Tailored Jacket");
            if (head == null || torso == null) return;
            skin = Copy(head, new Color(.55f, .32f, .20f));
            hair = Copy(hairCap, new Color(.045f, .028f, .022f));
            jacket = Copy(torso, new Color(.055f, .10f, .15f));
            trousers = Copy(Find(visitor, "Pelvis"), new Color(.075f, .085f, .10f));
            shoes = Copy(Find(visitor, "Left Shoe"), new Color(.045f, .033f, .026f));
            eye = Copy(head, new Color(.075f, .045f, .025f));
            white = Copy(head, new Color(.76f, .70f, .61f));
            lip = Copy(head, new Color(.36f, .16f, .11f));
            trim = Copy(torso, new Color(.095f, .15f, .20f));

            head.GetComponent<Renderer>().sharedMaterial = skin;
            head.localScale = new Vector3(.27f, .34f, .26f);
            SetProfile(head, new Vector2[] { new Vector2(0,0), new Vector2(.25f,.12f),
                new Vector2(.41f,.28f), new Vector2(.46f,.51f), new Vector2(.49f,.74f),
                new Vector2(.38f,.91f), new Vector2(0,1) }, 1f);
            torso.GetComponent<MeshRenderer>().sharedMaterial = jacket;
            AddFabric(jacket);
            SetProfile(torso, new Vector2[] { new Vector2(.40f,0), new Vector2(.44f,.12f),
                new Vector2(.36f,.42f), new Vector2(.43f,.72f), new Vector2(.50f,.83f),
                new Vector2(.30f,.94f), new Vector2(.22f,1) }, 1f);
            foreach (string name in new[] { "Left Eye", "Right Eye", "Nose", "Hair" })
            {
                Transform old = Find(visitor, name);
                if (old != null && old.TryGetComponent<Renderer>(out var renderer)) renderer.enabled = false;
            }
            foreach (float side in new[] { -1f, 1f })
            {
                Ellipsoid(head, "Ear", new Vector3(side * .48f, -.01f, -.01f), new Vector3(.14f,.25f,.15f), skin);
                Ellipsoid(head, "Eye white", new Vector3(side*.19f,.10f,.444f), new Vector3(.20f,.087f,.055f), white);
                Ellipsoid(head, "Iris", new Vector3(side*.19f,.10f,.473f), new Vector3(.076f,.078f,.036f), eye);
                var brow = Ellipsoid(head, "Eyebrow", new Vector3(side*.20f,.215f,.445f),
                    new Vector3(.23f,.052f,.052f), hair);
                brow.localRotation = Quaternion.Euler(0, 0, side * -8);
            }
            Ellipsoid(head, "Nose bridge", new Vector3(0,.025f,.47f), new Vector3(.12f,.26f,.17f), skin);
            Ellipsoid(head, "Nose tip", new Vector3(0,-.07f,.53f), new Vector3(.16f,.12f,.16f), skin);
            Ellipsoid(head, "Mouth", new Vector3(0,-.23f,.40f), new Vector3(.23f,.035f,.07f), lip);
            BuildHair(head);

            Transform visual = torso.parent;
            if (visual != null)
            {
                for (int i = 0; i < 3; i++)
                    Ellipsoid(visual, "Jacket button", new Vector3(0, 1.11f+i*.13f, .108f),
                        new Vector3(.022f,.022f,.016f), hair);
                foreach (float side in new[] { -1f, 1f })
                {
                    var lapel = Ellipsoid(visual, "Jacket lapel", new Vector3(side*.095f,1.49f,.105f),
                        new Vector3(.095f,.23f,.035f), trim);
                    lapel.localRotation = Quaternion.Euler(0, 0, side * 22);
                    Ellipsoid(visual, "Pocket seam", new Vector3(side*.12f,1.17f,.105f),
                        new Vector3(.105f,.019f,.025f), trim);
                }
            }
            foreach (string name in new[] { "Left Hand", "Right Hand" })
            {
                Transform hand = Find(visitor, name);
                if (hand == null) continue;
                hand.GetComponent<Renderer>().sharedMaterial = skin;
                for (int i = 0; i < 4; i++)
                    Ellipsoid(hand, "Finger", new Vector3(-.30f+i*.20f,-.47f,.04f),
                        new Vector3(.18f,.75f-i*.05f,.22f), skin);
                Ellipsoid(hand, "Thumb", new Vector3(name == "Left Hand" ? .48f : -.48f,-.13f,.15f),
                    new Vector3(.25f,.53f,.27f), skin);
            }
            Transform left = BuildLeg(visitor, "Left"), right = BuildLeg(visitor, "Right");
            visitor.GetComponentInChildren<TemporaryAvatarVisualAnimator>(true)?.ConfigureKnees(left, right);
        }

        private Transform BuildLeg(Transform visitor, string side)
        {
            Transform pivot = Find(visitor, side + " Leg Pivot");
            if (pivot == null) return null;
            Transform old = Find(pivot, side + " Leg Pivot Mesh");
            if (old != null && old.TryGetComponent<Renderer>(out var r)) r.enabled = false;
            var thigh = Ellipsoid(pivot, "Trouser thigh", new Vector3(0,-.22f,0),
                new Vector3(.24f,.53f,.26f), trousers);
            var knee = new GameObject(side + " knee").transform;
            knee.SetParent(pivot, false);
            knee.localPosition = new Vector3(0,-.44f,0);
            Ellipsoid(knee, "Trouser shin", new Vector3(0,-.21f,0), new Vector3(.20f,.51f,.22f), trousers);
            Transform shoe = Find(pivot, side + " Shoe");
            if (shoe != null)
            {
                shoe.SetParent(knee, true);
                shoe.GetComponent<Renderer>().sharedMaterial = shoes;
                Ellipsoid(shoe, "Shoe sole", new Vector3(0,-.42f,0), new Vector3(1.04f,.18f,1.03f), hair);
            }
            return knee;
        }

        private void BuildHair(Transform head)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            const int rings = 9, segments = 24;
            for (int row = 0; row <= rings; row++)
            for (int col = 0; col <= segments; col++)
            {
                float angle = col * Mathf.PI * 2 / segments;
                float front = Mathf.Sin(angle);
                float limit = Mathf.Lerp(2.05f, 1.12f, (front + 1) * .5f);
                float t = limit * row / rings;
                vertices.Add(new Vector3(.51f*Mathf.Sin(t)*Mathf.Cos(angle),
                    .53f*Mathf.Cos(t), .52f*Mathf.Sin(t)*Mathf.Sin(angle)));
                if (row < rings && col < segments)
                {
                    int n = row * (segments+1) + col;
                    triangles.AddRange(new[] { n,n+1,n+segments+1, n+1,n+segments+2,n+segments+1 });
                }
            }
            Mesh mesh = new Mesh { name = "Visitor hair cap" };
            mesh.SetVertices(vertices); mesh.SetTriangles(triangles, 0); mesh.RecalculateNormals();
            owned.Add(mesh);
            var obj = new GameObject("Hair cap", typeof(MeshFilter), typeof(MeshRenderer));
            obj.transform.SetParent(head, false);
            obj.GetComponent<MeshFilter>().sharedMesh = mesh;
            obj.GetComponent<MeshRenderer>().sharedMaterial = hair;
        }

        private void SetProfile(Transform target, Vector2[] profile, float depth)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var uv = new List<Vector2>();
            const int segments = 24;
            for (int row = 0; row < profile.Length; row++)
            for (int col = 0; col <= segments; col++)
            {
                float a = col * 2 * Mathf.PI / segments;
                vertices.Add(new Vector3(profile[row].x*Mathf.Cos(a), profile[row].y-.5f,
                    profile[row].x*Mathf.Sin(a)*depth));
                uv.Add(new Vector2(col / (float)segments, profile[row].y));
                if (row < profile.Length-1 && col < segments)
                {
                    int n = row * (segments+1) + col;
                    triangles.AddRange(new[] { n,n+segments+1,n+1, n+1,n+segments+1,n+segments+2 });
                }
            }
            // Torso's original capsule spans two units; head's sphere spans one.
            if (target.name == "Tailored Jacket")
                for (int i = 0; i < vertices.Count; i++)
                    vertices[i] = new Vector3(vertices[i].x, vertices[i].y * 2, vertices[i].z * .9f);
            Mesh mesh = new Mesh { name = "Visitor tailored surface" };
            mesh.SetVertices(vertices); mesh.SetUVs(0, uv); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            owned.Add(mesh);
            target.GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        private void AddFabric(Material material)
        {
            if (!material.HasProperty("_BaseMap")) return;
            var texture = new Texture2D(64, 64, TextureFormat.RGBA32, true) {
                name = "Visitor fabric weave", wrapMode = TextureWrapMode.Repeat };
            var pixels = new Color[64 * 64];
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float value = .89f + .045f * Mathf.Sin(x * Mathf.PI / 2) + .035f * Mathf.Cos(y * Mathf.PI / 2);
                pixels[y * 64 + x] = new Color(value, value, value, 1);
            }
            texture.SetPixels(pixels); texture.Apply();
            material.SetTexture("_BaseMap", texture);
            material.SetTextureScale("_BaseMap", new Vector2(8, 8));
            owned.Add(texture);
        }

        private Material Copy(Transform source, Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var material = new Material(shader);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            else material.color = color;
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", .28f);
            owned.Add(material);
            return material;
        }

        private Transform Ellipsoid(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            obj.transform.localScale = scale;
            Destroy(obj.GetComponent<Collider>());
            obj.GetComponent<Renderer>().sharedMaterial = material;
            return obj.transform;
        }

        private static Transform Find(Transform root, string name)
        {
            if (root == null) return null;
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
                if (child.name == name) return child;
            return null;
        }

        private void OnDestroy()
        {
            foreach (var item in owned) if (item != null) Destroy(item);
        }
    }
}
