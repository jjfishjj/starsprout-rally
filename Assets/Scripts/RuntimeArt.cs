using UnityEngine;

namespace StarSproutRally
{
    public static class RuntimeArt
    {
        static Material litTemplate;
        static Material transparentTemplate;

        public static void Apply(Renderer renderer, Color color, bool glow = false, bool transparent = false)
        {
            renderer.sharedMaterial = CreateMaterial(color, glow, transparent);
        }

        public static Material CreateMaterial(Color color, bool glow = false, bool transparent = false)
        {
            Material template = transparent ? TransparentTemplate() : LitTemplate();
            var material = new Material(template) { color = color };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (glow && material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * 1.8f);
            }
            return material;
        }

        static Material LitTemplate()
        {
            if (litTemplate) return litTemplate;
            litTemplate = Resources.Load<Material>("Materials/StarSproutLit");
            if (!litTemplate) litTemplate = FallbackMaterial(false);
            return litTemplate;
        }

        static Material TransparentTemplate()
        {
            if (transparentTemplate) return transparentTemplate;
            transparentTemplate = Resources.Load<Material>("Materials/StarSproutTransparent");
            if (!transparentTemplate) transparentTemplate = FallbackMaterial(true);
            return transparentTemplate;
        }

        static Material FallbackMaterial(bool transparent)
        {
            Shader shader = Shader.Find("Standard") ?? Shader.Find("Legacy Shaders/Diffuse") ?? Shader.Find("Sprites/Default");
            var material = new Material(shader);
            if (transparent && material.HasProperty("_Mode")) ConfigureTransparent(material);
            return material;
        }

        public static void ConfigureTransparent(Material material)
        {
            material.SetFloat("_Mode", 3f);
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.DisableKeyword("_ALPHATEST_ON");
            material.DisableKeyword("_ALPHABLEND_ON");
            material.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            material.renderQueue = 3000;
        }
    }
}
