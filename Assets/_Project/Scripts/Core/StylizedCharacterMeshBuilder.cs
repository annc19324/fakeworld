using System.Collections.Generic;
using FakeWorld.Data;
using UnityEngine;

namespace FakeWorld.Core
{
    /// <summary>
    /// Stores references to articulated stylized 3D character pivots and materials
    /// so ProceduralCharacterAnimator and NetworkPlayerAvatar can animate and recolor avatars cleanly.
    /// </summary>
    public sealed class CharacterVisualRig : MonoBehaviour
    {
        public Transform VisualRoot;
        public Transform TorsoPivot;
        public Transform HeadPivot;
        public Transform LeftArmPivot;
        public Transform RightArmPivot;
        public Transform LeftLegPivot;
        public Transform RightLegPivot;
        public TextMesh OverheadLabel;
        public List<Renderer> OutfitRenderers = new List<Renderer>();

        public void SetOutfitColor(Color color)
        {
            Material mat = StylizedMaterialFactory.GetColor(color, 0.28f);
            for (int i = 0; i < OutfitRenderers.Count; i++)
            {
                if (OutfitRenderers[i] != null)
                {
                    OutfitRenderers[i].sharedMaterial = mat;
                }
            }
        }

        public void SetOverheadText(string text, Color color)
        {
            if (OverheadLabel == null)
            {
                return;
            }

            OverheadLabel.text = text;
            OverheadLabel.color = color;
        }
    }

    /// <summary>
    /// Simple camera-facing billboard helper for floating 3D character nameplates.
    /// </summary>
    public sealed class BillboardToCamera : MonoBehaviour
    {
        private void LateUpdate()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                return;
            }

            Vector3 forward = cam.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(forward.normalized, Vector3.up);
            }
        }
    }

    /// <summary>
    /// Procedurally constructs cute, expressive, stylized 3D cartoon avatars for players and NPCs
    /// using real Unity MeshFilter/MeshRenderer primitives with zero external copyright assets.
    /// </summary>
    public static class StylizedCharacterMeshBuilder
    {
        public static CharacterVisualRig BuildAvatar(
            Transform parent,
            NpcAppearanceData appearance,
            string overheadTitle,
            Color overheadColor,
            bool addBackpack)
        {
            appearance ??= new NpcAppearanceData();

            CharacterVisualRig existing = parent.GetComponent<CharacterVisualRig>();
            if (existing != null && existing.VisualRoot != null)
            {
                SafeDestroy(existing.VisualRoot.gameObject);
            }

            CharacterVisualRig rig = existing != null ? existing : parent.gameObject.AddComponent<CharacterVisualRig>();
            rig.OutfitRenderers.Clear();

            Color skinColor = StylizedMaterialFactory.ParseHex(appearance.skinColorHex, new Color(1.0f, 0.84f, 0.72f));
            Color hairColor = StylizedMaterialFactory.ParseHex(appearance.hairColorHex, new Color(0.15f, 0.12f, 0.13f));
            Color topColor = StylizedMaterialFactory.ParseHex(appearance.topColorHex, new Color(0.22f, 0.71f, 1.0f));
            Color bottomColor = StylizedMaterialFactory.ParseHex(appearance.bottomColorHex, new Color(0.19f, 0.25f, 0.36f));
            Color accentColor = StylizedMaterialFactory.ParseHex(appearance.accentColorHex, new Color(1.0f, 0.82f, 0.4f));

            Material skinMat = StylizedMaterialFactory.GetColor(skinColor, 0.22f);
            Material hairMat = StylizedMaterialFactory.GetColor(hairColor, 0.35f);
            Material topMat = StylizedMaterialFactory.GetColor(topColor, 0.28f);
            Material bottomMat = StylizedMaterialFactory.GetColor(bottomColor, 0.22f);
            Material accentMat = StylizedMaterialFactory.GetColor(accentColor, 0.35f);
            Material whiteMat = StylizedMaterialFactory.GetColor(new Color(0.97f, 0.97f, 0.98f), 0.3f);
            Material darkMat = StylizedMaterialFactory.GetColor(new Color(0.09f, 0.09f, 0.12f), 0.65f);
            Material blushMat = StylizedMaterialFactory.GetColor(new Color(1.0f, 0.58f, 0.62f), 0.15f);

            GameObject visualRootGo = new GameObject("StylizedVisualRoot");
            visualRootGo.transform.SetParent(parent, false);
            float scale = Mathf.Clamp(appearance.heightScale <= 0f ? 1f : appearance.heightScale, 0.8f, 1.2f);
            visualRootGo.transform.localScale = Vector3.one * scale;
            rig.VisualRoot = visualRootGo.transform;

            // --- LEGS ---
            rig.LeftLegPivot = CreatePivot("LeftLegPivot", visualRootGo.transform, new Vector3(-0.14f, 0.56f, 0f));
            rig.RightLegPivot = CreatePivot("RightLegPivot", visualRootGo.transform, new Vector3(0.14f, 0.56f, 0f));
            BuildLeg(rig.LeftLegPivot, bottomMat, whiteMat, accentMat);
            BuildLeg(rig.RightLegPivot, bottomMat, whiteMat, accentMat);

            // --- TORSO ---
            rig.TorsoPivot = CreatePivot("TorsoPivot", visualRootGo.transform, new Vector3(0f, 0.88f, 0f));
            Renderer torsoBody = CreatePart("Jacket", PrimitiveType.Capsule, rig.TorsoPivot, Vector3.zero, new Vector3(0.46f, 0.36f, 0.34f), topMat);
            rig.OutfitRenderers.Add(torsoBody);

            // Inner shirt front detail & collar
            CreatePart("ShirtFront", PrimitiveType.Cube, rig.TorsoPivot, new Vector3(0f, 0.02f, 0.145f), new Vector3(0.15f, 0.38f, 0.06f), whiteMat);
            CreatePart("Collar", PrimitiveType.Cylinder, rig.TorsoPivot, new Vector3(0f, 0.29f, 0f), new Vector3(0.24f, 0.05f, 0.24f), accentMat);
            CreatePart("Belt", PrimitiveType.Cylinder, rig.TorsoPivot, new Vector3(0f, -0.22f, 0f), new Vector3(0.44f, 0.045f, 0.33f), bottomMat);

            if (addBackpack)
            {
                CreatePart("BackpackMain", PrimitiveType.Cube, rig.TorsoPivot, new Vector3(0f, 0.02f, -0.22f), new Vector3(0.32f, 0.38f, 0.16f), accentMat);
                CreatePart("BackpackPocket", PrimitiveType.Cube, rig.TorsoPivot, new Vector3(0f, -0.06f, -0.30f), new Vector3(0.24f, 0.16f, 0.06f), whiteMat);
            }

            // --- ARMS ---
            rig.LeftArmPivot = CreatePivot("LeftArmPivot", rig.TorsoPivot, new Vector3(-0.30f, 0.18f, 0f));
            rig.RightArmPivot = CreatePivot("RightArmPivot", rig.TorsoPivot, new Vector3(0.30f, 0.18f, 0f));
            rig.OutfitRenderers.Add(BuildArm(rig.LeftArmPivot, topMat, skinMat));
            rig.OutfitRenderers.Add(BuildArm(rig.RightArmPivot, topMat, skinMat));

            // Optional held prop on right hand
            BuildHeldProp(rig.RightArmPivot, appearance.heldProp, accentMat, darkMat, whiteMat);

            // --- HEAD ---
            rig.HeadPivot = CreatePivot("HeadPivot", rig.TorsoPivot, new Vector3(0f, 0.56f, 0f));
            CreatePart("HeadSphere", PrimitiveType.Sphere, rig.HeadPivot, Vector3.zero, new Vector3(0.54f, 0.52f, 0.52f), skinMat);

            // Cute expressive eyes + white catchlights + rosy cheeks + smile
            CreatePart("LeftEye", PrimitiveType.Sphere, rig.HeadPivot, new Vector3(-0.11f, 0.03f, 0.23f), new Vector3(0.085f, 0.10f, 0.05f), darkMat);
            CreatePart("RightEye", PrimitiveType.Sphere, rig.HeadPivot, new Vector3(0.11f, 0.03f, 0.23f), new Vector3(0.085f, 0.10f, 0.05f), darkMat);
            CreatePart("LeftSparkle", PrimitiveType.Sphere, rig.HeadPivot, new Vector3(-0.095f, 0.055f, 0.258f), new Vector3(0.026f, 0.026f, 0.02f), whiteMat);
            CreatePart("RightSparkle", PrimitiveType.Sphere, rig.HeadPivot, new Vector3(0.125f, 0.055f, 0.258f), new Vector3(0.026f, 0.026f, 0.02f), whiteMat);
            CreatePart("LeftBlush", PrimitiveType.Sphere, rig.HeadPivot, new Vector3(-0.17f, -0.05f, 0.21f), new Vector3(0.075f, 0.045f, 0.03f), blushMat);
            CreatePart("RightBlush", PrimitiveType.Sphere, rig.HeadPivot, new Vector3(0.17f, -0.05f, 0.21f), new Vector3(0.075f, 0.045f, 0.03f), blushMat);
            CreatePart("Smile", PrimitiveType.Cube, rig.HeadPivot, new Vector3(0f, -0.095f, 0.24f), new Vector3(0.11f, 0.024f, 0.025f), darkMat);

            // Stylized layered hair
            CreatePart("HairCrown", PrimitiveType.Sphere, rig.HeadPivot, new Vector3(0f, 0.09f, -0.03f), new Vector3(0.57f, 0.44f, 0.55f), hairMat);
            CreatePart("HairBangsL", PrimitiveType.Sphere, rig.HeadPivot, new Vector3(-0.12f, 0.18f, 0.17f), new Vector3(0.24f, 0.16f, 0.18f), hairMat);
            CreatePart("HairBangsR", PrimitiveType.Sphere, rig.HeadPivot, new Vector3(0.11f, 0.19f, 0.17f), new Vector3(0.26f, 0.16f, 0.18f), hairMat);
            CreatePart("HairBack", PrimitiveType.Capsule, rig.HeadPivot, new Vector3(0f, -0.02f, -0.19f), new Vector3(0.46f, 0.20f, 0.22f), hairMat);

            // Sunglasses
            if (appearance.hasSunglasses)
            {
                CreatePart("LensL", PrimitiveType.Cube, rig.HeadPivot, new Vector3(-0.11f, 0.03f, 0.265f), new Vector3(0.14f, 0.09f, 0.03f), darkMat);
                CreatePart("LensR", PrimitiveType.Cube, rig.HeadPivot, new Vector3(0.11f, 0.03f, 0.265f), new Vector3(0.14f, 0.09f, 0.03f), darkMat);
                CreatePart("Bridge", PrimitiveType.Cube, rig.HeadPivot, new Vector3(0f, 0.04f, 0.265f), new Vector3(0.09f, 0.025f, 0.025f), accentMat);
            }

            // Headwear (Vietnamese Conical Hat, Cap, or Beanie)
            BuildHeadwear(rig.HeadPivot, appearance.headwear, accentMat, topMat, whiteMat);

            // Floating overhead nameplate
            rig.OverheadLabel = CreateOverheadLabel(visualRootGo.transform, overheadTitle, overheadColor);

            return rig;
        }

        private static void BuildLeg(Transform legPivot, Material pantMat, Material shoeMat, Material accentMat)
        {
            CreatePart("Leg", PrimitiveType.Capsule, legPivot, new Vector3(0f, -0.24f, 0f), new Vector3(0.16f, 0.22f, 0.16f), pantMat);
            CreatePart("Shoe", PrimitiveType.Cube, legPivot, new Vector3(0f, -0.49f, 0.05f), new Vector3(0.18f, 0.11f, 0.27f), shoeMat);
            CreatePart("ShoeStripe", PrimitiveType.Cube, legPivot, new Vector3(0f, -0.45f, 0.05f), new Vector3(0.19f, 0.03f, 0.24f), accentMat);
        }

        private static Renderer BuildArm(Transform armPivot, Material sleeveMat, Material skinMat)
        {
            Renderer sleeve = CreatePart("Sleeve", PrimitiveType.Capsule, armPivot, new Vector3(0f, -0.18f, 0f), new Vector3(0.14f, 0.19f, 0.14f), sleeveMat);
            CreatePart("Hand", PrimitiveType.Sphere, armPivot, new Vector3(0f, -0.38f, 0f), new Vector3(0.13f, 0.13f, 0.13f), skinMat);
            return sleeve;
        }

        private static void BuildHeadwear(Transform headPivot, string headwear, Material accentMat, Material topMat, Material whiteMat)
        {
            if (string.IsNullOrEmpty(headwear) || headwear.Equals("None", System.StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (headwear.Equals("ConicalHat", System.StringComparison.OrdinalIgnoreCase))
            {
                // Stylized Vietnamese Non La built from stepped golden-straw rings
                Material strawMat = StylizedMaterialFactory.GetColor(new Color(0.92f, 0.81f, 0.52f), 0.18f);
                Material ribbonMat = StylizedMaterialFactory.GetColor(new Color(0.84f, 0.22f, 0.26f), 0.25f);
                CreatePart("NonLaRim", PrimitiveType.Cylinder, headPivot, new Vector3(0f, 0.26f, 0f), new Vector3(0.95f, 0.025f, 0.95f), strawMat);
                CreatePart("NonLaMid1", PrimitiveType.Cylinder, headPivot, new Vector3(0f, 0.33f, 0f), new Vector3(0.72f, 0.045f, 0.72f), strawMat);
                CreatePart("NonLaMid2", PrimitiveType.Cylinder, headPivot, new Vector3(0f, 0.41f, 0f), new Vector3(0.46f, 0.05f, 0.46f), strawMat);
                CreatePart("NonLaTip", PrimitiveType.Cylinder, headPivot, new Vector3(0f, 0.49f, 0f), new Vector3(0.18f, 0.045f, 0.18f), strawMat);
                CreatePart("NonLaBand", PrimitiveType.Cylinder, headPivot, new Vector3(0f, 0.29f, 0f), new Vector3(0.80f, 0.015f, 0.80f), ribbonMat);
            }
            else if (headwear.Equals("Cap", System.StringComparison.OrdinalIgnoreCase))
            {
                CreatePart("CapDome", PrimitiveType.Sphere, headPivot, new Vector3(0f, 0.16f, 0f), new Vector3(0.58f, 0.30f, 0.58f), topMat);
                CreatePart("CapVisor", PrimitiveType.Cube, headPivot, new Vector3(0f, 0.17f, 0.28f), new Vector3(0.44f, 0.04f, 0.28f), accentMat);
            }
            else if (headwear.Equals("Beanie", System.StringComparison.OrdinalIgnoreCase))
            {
                CreatePart("BeanieDome", PrimitiveType.Sphere, headPivot, new Vector3(0f, 0.18f, -0.02f), new Vector3(0.58f, 0.38f, 0.56f), accentMat);
                CreatePart("BeaniePom", PrimitiveType.Sphere, headPivot, new Vector3(0f, 0.39f, -0.04f), new Vector3(0.14f, 0.14f, 0.14f), whiteMat);
            }
        }

        private static void BuildHeldProp(Transform rightArmPivot, string heldProp, Material accentMat, Material darkMat, Material whiteMat)
        {
            if (string.IsNullOrEmpty(heldProp) || heldProp.Equals("None", System.StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (heldProp.Equals("Microphone", System.StringComparison.OrdinalIgnoreCase))
            {
                CreatePart("MicHandle", PrimitiveType.Cylinder, rightArmPivot, new Vector3(0f, -0.42f, 0.12f), new Vector3(0.045f, 0.11f, 0.045f), darkMat, new Vector3(55f, 0f, 0f));
                CreatePart("MicHead", PrimitiveType.Sphere, rightArmPivot, new Vector3(0f, -0.35f, 0.22f), new Vector3(0.095f, 0.095f, 0.095f), accentMat);
            }
            else if (heldProp.Equals("CoffeeCup", System.StringComparison.OrdinalIgnoreCase))
            {
                CreatePart("Cup", PrimitiveType.Cylinder, rightArmPivot, new Vector3(0f, -0.41f, 0.12f), new Vector3(0.10f, 0.08f, 0.10f), whiteMat);
                CreatePart("Straw", PrimitiveType.Cylinder, rightArmPivot, new Vector3(0.01f, -0.31f, 0.12f), new Vector3(0.018f, 0.07f, 0.018f), accentMat);
            }
            else if (heldProp.Equals("Lantern", System.StringComparison.OrdinalIgnoreCase))
            {
                Material glow = StylizedMaterialFactory.GetEmissive(new Color(1f, 0.45f, 0.2f), new Color(1f, 0.65f, 0.25f), 2.0f);
                CreatePart("LanternOrb", PrimitiveType.Sphere, rightArmPivot, new Vector3(0f, -0.52f, 0.12f), new Vector3(0.20f, 0.24f, 0.20f), glow);
            }
            else if (heldProp.Equals("Camera", System.StringComparison.OrdinalIgnoreCase))
            {
                CreatePart("CameraBody", PrimitiveType.Cube, rightArmPivot, new Vector3(0f, -0.40f, 0.13f), new Vector3(0.18f, 0.12f, 0.11f), darkMat);
                CreatePart("CameraLens", PrimitiveType.Cylinder, rightArmPivot, new Vector3(0f, -0.40f, 0.20f), new Vector3(0.08f, 0.04f, 0.08f), accentMat, new Vector3(90f, 0f, 0f));
            }
            else if (heldProp.Equals("Clipboard", System.StringComparison.OrdinalIgnoreCase))
            {
                CreatePart("Board", PrimitiveType.Cube, rightArmPivot, new Vector3(0f, -0.40f, 0.14f), new Vector3(0.18f, 0.24f, 0.03f), accentMat, new Vector3(-25f, 0f, 0f));
                CreatePart("Paper", PrimitiveType.Cube, rightArmPivot, new Vector3(0f, -0.40f, 0.158f), new Vector3(0.14f, 0.19f, 0.01f), whiteMat, new Vector3(-25f, 0f, 0f));
            }
        }

        private static TextMesh CreateOverheadLabel(Transform visualRoot, string text, Color color)
        {
            GameObject labelGo = new GameObject("OverheadLabel");
            labelGo.transform.SetParent(visualRoot, false);
            labelGo.transform.localPosition = new Vector3(0f, 2.08f, 0f);
            labelGo.transform.localScale = Vector3.one * 0.045f;
            labelGo.AddComponent<BillboardToCamera>();

            TextMesh tm = labelGo.AddComponent<TextMesh>();
            tm.text = text ?? string.Empty;
            tm.fontSize = 52;
            tm.characterSize = 1f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = color;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null)
            {
                tm.font = font;
                MeshRenderer mr = labelGo.GetComponent<MeshRenderer>();
                if (mr != null && font.material != null)
                {
                    mr.sharedMaterial = font.material;
                }
            }

            return tm;
        }

        private static Transform CreatePivot(string name, Transform parent, Vector3 localPos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        private static Renderer CreatePart(
            string name,
            PrimitiveType primitive,
            Transform parent,
            Vector3 localPos,
            Vector3 localScale,
            Material material,
            Vector3 localEuler = default)
        {
            GameObject go = GameObject.CreatePrimitive(primitive);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = localEuler;
            go.transform.localScale = localScale;

            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                SafeDestroy(col);
            }

            Renderer r = go.GetComponent<Renderer>();
            if (r != null && material != null)
            {
                r.sharedMaterial = material;
            }

            return r;
        }

        private static void SafeDestroy(Object target)
        {
            if (target == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Object.Destroy(target);
            }
            else
            {
                Object.DestroyImmediate(target);
            }
        }
    }
}
