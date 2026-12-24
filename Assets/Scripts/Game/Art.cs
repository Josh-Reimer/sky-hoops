using UnityEngine;

namespace SkyHoops
{
    /// <summary>Shared materials and object helpers.</summary>
    public static class Art
    {
        public const float FogEnd = 1350f;
        public static readonly Color Horizon = new Color(.80f, .90f, .96f), Zenith = new Color(.18f, .46f, .82f);

        public static Material Lit(Color tint, float gloss = 0f, float glow = 0f)
        {
            var m = Load("Lit");
            m.SetColor("_Color", tint);
            m.SetFloat("_Gloss", gloss);
            m.SetFloat("_Glow", glow);
            return m;
        }

        public static Material Load(string shader) => new Material(Resources.Load<Shader>("Shaders/" + shader));

        public static void SetGlobals()
        {
            Shader.SetGlobalVector("_SunDir", new Vector3(.45f, .75f, -.35f).normalized);
            Shader.SetGlobalColor("_FogTint", Horizon);
            Shader.SetGlobalColor("_ZenithTint", Zenith);
            Shader.SetGlobalFloat("_FogEnd", FogEnd);
        }

        public static MeshRenderer Spawn(string name, Mesh mesh, Material material, Transform parent, int layer = 0)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return r;
        }
    }
}
