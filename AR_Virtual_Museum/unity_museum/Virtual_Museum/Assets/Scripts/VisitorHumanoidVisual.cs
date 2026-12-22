using System.Collections.Generic;
using UnityEngine;

namespace PharaohsTouch
{
    // The downloaded model has a skeleton without motion clips. Animate its
    // humanoid bones from the same speed used by the existing visitor motor.
    public sealed class VisitorHumanoidVisual : MonoBehaviour
    {
        private AvatarGestureMotor motor;
        private Animator animator;
        private readonly List<Object> owned = new List<Object>();
        private readonly Dictionary<HumanBodyBones, Transform> bones = new Dictionary<HumanBodyBones, Transform>();
        private readonly Dictionary<HumanBodyBones, Quaternion> rest = new Dictionary<HumanBodyBones, Quaternion>();
        private float phase, speed;

        public static bool Install(AvatarGestureMotor motor)
        {
            if (motor == null) return false;
            var prefab = Resources.Load<GameObject>("Visitors/Georg/Georg");
            if (prefab == null) return false;
            var source = prefab.GetComponent<Animator>();
            if (source == null || source.avatar == null || !source.avatar.isValid || !source.avatar.isHuman)
                return false;
            var model = Instantiate(prefab, motor.transform, false);
            model.name = "Georg - visitor";
            var visual = model.AddComponent<VisitorHumanoidVisual>();
            visual.motor = motor;
            visual.animator = model.GetComponent<Animator>();
            visual.ApplyMaterials();
            var old = motor.GetComponentInChildren<TemporaryAvatarVisualAnimator>(true);
            if (old != null) old.gameObject.SetActive(false);
            return true;
        }

        private void Start()
        {
            // Start runs when the optional third-person visitor is activated.
            var required = new[] {
                HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm,
                HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm,
                HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg,
                HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg
            };
            foreach (var id in required)
            {
                var bone = animator.GetBoneTransform(id);
                if (bone != null) bones[id] = bone;
            }
            Quaternion leftPalm = LowerArm(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, -1);
            Quaternion rightPalm = LowerArm(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, 1);
            RelaxFingers(true, leftPalm * -motor.transform.up);
            RelaxFingers(false, rightPalm * -motor.transform.up);
            foreach (var pair in bones) rest[pair.Key] = pair.Value.localRotation;
            animator.enabled = false;
            var renderers = GetComponentsInChildren<Renderer>(true);
            if (renderers.Length > 0)
            {
                Bounds bounds = renderers[0].bounds;
                foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                float height = bounds.size.y;
                if (height > .01f)
                {
                    transform.localScale *= 1.8f / height;
                    Bounds scaled = renderers[0].bounds;
                    foreach (var r in renderers) scaled.Encapsulate(r.bounds);
                    transform.position += motor.transform.position - new Vector3(
                        scaled.center.x, scaled.min.y, scaled.center.z);
                }
            }
        }

        private Quaternion LowerArm(HumanBodyBones upper, HumanBodyBones lower, float side)
        {
            if (!bones.TryGetValue(upper, out var arm) || !bones.TryGetValue(lower, out var elbow)) return Quaternion.identity;
            Vector3 direction = elbow.position - arm.position;
            if (direction.sqrMagnitude < .00001f) return Quaternion.identity;
            Vector3 down = -motor.transform.up + motor.transform.right * side * .16f;
            Quaternion turn = Quaternion.FromToRotation(direction, down);
            arm.rotation = turn * arm.rotation;
            return turn;
        }

        private void RelaxFingers(bool left, Vector3 palmNormal)
        {
            string side = left ? "Left" : "Right";
            foreach (string finger in new[] { "Index", "Middle", "Ring", "Little" })
            {
                if (!System.Enum.TryParse(side + finger + "Proximal", out HumanBodyBones first) ||
                    !System.Enum.TryParse(side + finger + "Intermediate", out HumanBodyBones second) ||
                    !System.Enum.TryParse(side + finger + "Distal", out HumanBodyBones third)) continue;
                BendFinger(first, second, palmNormal, 12f);
                BendFinger(second, third, palmNormal, 10f);
            }
        }

        private void BendFinger(HumanBodyBones joint, HumanBodyBones child, Vector3 normal, float angle)
        {
            var a = animator.GetBoneTransform(joint);
            var b = animator.GetBoneTransform(child);
            if (a == null || b == null) return;
            Vector3 axis = Vector3.Cross(b.position - a.position, normal);
            if (axis.sqrMagnitude > .000001f)
                a.rotation = Quaternion.AngleAxis(angle, axis.normalized) * a.rotation;
        }

        private void LateUpdate()
        {
            if (motor == null || rest.Count == 0) return;
            speed = Mathf.MoveTowards(speed, motor.NormalizedSpeed, 3f * Time.deltaTime);
            phase += Time.deltaTime * Mathf.Lerp(1.5f, 7f, Mathf.Abs(speed));
            float swing = Mathf.Sin(phase) * speed;
            Rotate(HumanBodyBones.LeftUpperArm, -swing * 25f);
            Rotate(HumanBodyBones.RightUpperArm, swing * 25f);
            Rotate(HumanBodyBones.LeftLowerArm, -9f);
            Rotate(HumanBodyBones.RightLowerArm, -9f);
            Rotate(HumanBodyBones.LeftUpperLeg, swing * 23f);
            Rotate(HumanBodyBones.RightUpperLeg, -swing * 23f);
            Rotate(HumanBodyBones.LeftLowerLeg, Mathf.Max(0, Mathf.Cos(phase) * speed) * 20f);
            Rotate(HumanBodyBones.RightLowerLeg, Mathf.Max(0, -Mathf.Cos(phase) * speed) * 20f);
        }

        private void Rotate(HumanBodyBones id, float degrees)
        {
            if (!bones.TryGetValue(id, out var bone) || !rest.TryGetValue(id, out var rotation)) return;
            var parent = bone.parent;
            if (parent == null) return;
            bone.localRotation = Quaternion.Inverse(parent.rotation) *
                Quaternion.AngleAxis(degrees, motor.transform.right) * parent.rotation * rotation;
        }

        private void ApplyMaterials()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            {
                string name = renderer.name.ToLowerInvariant();
                if (name.Contains("cornea")) { renderer.enabled = false; continue; }
                string texture = name.Contains("outfit") ? "SEVAN" :
                    name.Contains("head") ? "AvatarHeadMale" :
                    name.Contains("body") ? "AvatarBodyMale" :
                    name.Contains("eyeball") ? "AvatarEyes" :
                    name.Contains("teeth") ? "AvatarTeeth" : null;
                if (texture == null) continue;
                var color = Resources.Load<Texture2D>("Visitors/Georg/" + texture + "_Color_" +
                    (texture == "AvatarEyes" ? "512" : "1K"));
                var normal = Resources.Load<Texture2D>("Visitors/Georg/" + texture +
                    (texture == "SEVAN" ? "_Normal_1K" : texture == "AvatarEyes" ? "_Normal_512" : "_Normal1_1K"));
                var material = new Material(shader);
                if (color != null) material.mainTexture = color;
                if (material.HasProperty("_BaseMap") && color != null) material.SetTexture("_BaseMap", color);
                if (normal != null)
                {
                    material.SetTexture("_BumpMap", normal);
                    material.EnableKeyword("_NORMALMAP");
                }
                owned.Add(material);
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++) materials[i] = material;
                renderer.sharedMaterials = materials;
            }
        }

        private void OnDestroy()
        {
            foreach (var item in owned) if (item != null) Destroy(item);
        }
    }
}
