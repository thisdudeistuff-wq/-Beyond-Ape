using UnityEngine;

namespace BeyondApe
{
    /// <summary>The bulbs around a fairground sign: every other one is lit, and they take turns.</summary>
    public sealed class Bulbs
    {
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor"); private MaterialPropertyBlock block; private Color lit; private int beat = -1; private float shown = -1;
        /// <param name="speed">Turns in a second.</param>
        /// <param name="bright">1 for as bright as they are made.</param>
        public void Turn(Renderer[] r, float speed, float bright = 1)
        {
            int b = (int)(Time.time * speed) & 1; if (b == beat && bright == shown || r.Length == 0 || !r[0]) return; if (block == null) { block = new MaterialPropertyBlock(); lit = r[0].sharedMaterial.GetColor(Emission); } beat = b; shown = bright; for (int i = 0; i < r.Length; i++) if (r[i]) { block.SetColor(Emission, lit * ((i == b ? 1.25f : 0.22f) * bright)); r[i].SetPropertyBlock(block); }
        }
    }
}
