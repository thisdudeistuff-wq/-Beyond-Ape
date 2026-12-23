using BeyondApe.Core;
using UnityEngine;

namespace BeyondApe
{
    /// <summary>A number scrawled on a wall. The tally marks under it say which place in the code it belongs to.</summary>
    [RequireComponent(typeof(MeshFilter))]
    public sealed class DigitPart : PuzzlePart
    {
        [Tooltip("The scrawl sheet: digits 1 to 9 across, first to fourth place down.")] public int columns = 9; public int rows = 4; private Mesh mesh;
        protected override void Begin()
        {
            MeshFilter f = GetComponent<MeshFilter>(); mesh = Instantiate(f.sharedMesh); Vector2[] uv = mesh.uv; int c = Mathf.Clamp(E.value - 1, 0, columns - 1), r = Mathf.Clamp(E.index, 0, rows - 1); for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2((c + uv[i].x) / columns, (rows - 1 - r + uv[i].y) / rows); mesh.uv = uv; f.sharedMesh = mesh;
        }
        private void OnDestroy() { if (mesh) Destroy(mesh); }
        protected override void Changed(EntityNet was, bool first) { if (!first && was.state == 0 && E.state == 1) { Sound.Ui("ui_info", 0.8f); App.Say($"Digit {E.index + 1} of the lift code is {E.value}", Tone.Good); } }
    }
}
