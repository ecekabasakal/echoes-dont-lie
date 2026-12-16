using UnityEngine;

namespace Echoes.Style
{
    // Shared materials for the Echoes/Dither shader, built at runtime from the shader in a Resources folder
    // (Art/Shaders/Resources), which also guarantees the shader is in the WebGL build. One material per
    // look so renderers can batch; per-renderer tweaks (forged-echo misalignment) go through a
    // MaterialPropertyBlock without allocating.
    public static class DitherMaterials
    {
        public const string ShaderResource = "EchoesDither";
        public const float WallTopEdgePx = 4f;

        public static readonly int ModeId = Shader.PropertyToID("_Mode");
        public static readonly int PatternOffsetId = Shader.PropertyToID("_PatternOffset");
        public static readonly int TopEdgeId = Shader.PropertyToID("_TopEdge");

        static Shader shader;
        static readonly Material[] byMode = new Material[6];
        static Material wall, stripedFloor;
        static MaterialPropertyBlock block;

        public static Shader Shader
        {
            get
            {
                if (shader == null) shader = Resources.Load<Shader>(ShaderResource);
                if (shader == null) throw new MissingReferenceException($"Shader resource '{ShaderResource}' not found.");
                return shader;
            }
        }

        // Plain pattern, no top edge. Player = Solid, spikes = Solid, lamp cone = Checker4.
        public static Material For(DitherMode mode)
        {
            int i = (int)mode;
            return byMode[i] != null ? byMode[i] : byMode[i] = Create("Dither_" + mode, mode, 0f);
        }

        public static Material Player => For(DitherMode.Solid);

        // Walls, floors, platforms, closed doors: 4 px solid top edge + 50% checker (Checker4).
        // Use with Simple draw mode and StyleSprites.Square so the edge sits at the top of the rect only.
        // For blocks under another block (no exposed top) use For(DitherMode.Checker4).
        public static Material Wall => wall != null ? wall : wall = Create("Dither_Wall", DitherMode.Checker4, WallTopEdgePx);

        // Striped floor (real or fake, the material never knows): 4 px top edge + diagonal stripes.
        public static Material StripedFloor => stripedFloor != null ? stripedFloor
            : stripedFloor = Create("Dither_StripedFloor", DitherMode.Stripes, WallTopEdgePx);

        // Per-renderer pattern shift in reference px (forged echo tell). (0,0) clears it. Use (1,0) or (0,1):
        // a (1,1) shift leaves the fine checker unchanged.
        public static void SetPatternOffset(Renderer renderer, Vector2Int offset)
        {
            block ??= new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetVector(PatternOffsetId, new Vector4(offset.x, offset.y, 0f, 0f));
            renderer.SetPropertyBlock(block);
        }

        // Per-renderer mode override without changing the shared material.
        public static void SetModeOverride(Renderer renderer, DitherMode mode)
        {
            block ??= new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetFloat(ModeId, (float)mode);
            renderer.SetPropertyBlock(block);
        }

        static Material Create(string name, DitherMode mode, float topEdge)
        {
            var m = new Material(Shader) { name = name, hideFlags = HideFlags.DontSave };
            m.SetFloat(ModeId, (float)mode);
            m.SetFloat(TopEdgeId, topEdge);
            return m;
        }
    }
}
