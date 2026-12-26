using System.Collections;
using System.Collections.Generic;
using BeyondApe.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BeyondApe
{
    /// <summary>
    /// The first time a headset draws a new kind of surface it stops for a moment to prepare for it. If that is the first torch in a corridor or the first
    /// sight of a monster, everybody feels the hitch. So every kind is drawn once behind the loading room, as a speck nobody can see, with and without lamplight.
    /// What has been prepared stays prepared, so this takes a second or two in the first place and almost nothing after that.
    /// </summary>
    public static class Rehearsal
    {
        private const float Longest = 6; private const int AtOnce = 3; private static readonly HashSet<string> known = new HashSet<string>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] private static void Clear() => known.Clear();
        private struct Act { public Mesh mesh; public Material[] look; public int bones; }

        /// <summary>One of each kind: the same shader with the same switches, on a mesh that is laid out the same way.</summary>
        private static void Cast(IEnumerable<Renderer> from, List<Act> acts, List<string> names)
        {
            foreach (Renderer r in from)
            {
                if (!r || r is ParticleSystemRenderer) continue; var skin = r as SkinnedMeshRenderer; MeshFilter f = skin ? null : r.GetComponent<MeshFilter>(); Mesh m = skin ? skin.sharedMesh : f ? f.sharedMesh : null; if (!m || m.vertexCount == 0) continue; Material[] look = r.sharedMaterials; string kind = skin ? "s" : "m"; bool fine = look.Length > 0;
                foreach (VertexAttributeDescriptor a in m.GetVertexAttributes()) kind += (int)a.attribute + "," + (int)a.format + "," + a.dimension + "," + a.stream + ";"; foreach (Material x in look) { if (!x || !x.shader) { fine = false; break; } kind += x.shader.name + "," + x.renderQueue + "," + string.Join(" ", x.shaderKeywords) + ";"; }
                if (!fine || known.Contains(kind) || names.Contains(kind)) continue; names.Add(kind); acts.Add(new Act { mesh = m, look = look, bones = skin ? skin.bones.Length : 0 });
            }
        }

        /// <summary>Play it all through, in front of the player but behind the walls of the loading room.</summary>
        public static IEnumerator Play(Level place, Transform eye)
        {
            var acts = new List<Act>(); var names = new List<string>(); Cast(place.GetComponentsInChildren<Renderer>(true), acts, names); if (NetPlayer.Mine) Cast(NetPlayer.Mine.GetComponentsInChildren<Renderer>(true), acts, names); if (Blood.Instance) Cast(Blood.Instance.GetComponentsInChildren<Renderer>(true), acts, names);
            if (Library.Active) foreach (GameObject g in Library.Active.All) if (g) Cast(g.GetComponentsInChildren<Renderer>(true), acts, names); if (RoomState.Instance) foreach (GameObject g in RoomState.Instance.Beasts) if (g) Cast(g.GetComponentsInChildren<Renderer>(true), acts, names); if (acts.Count == 0) yield break;
            var stage = new GameObject("Rehearsal"); Object.Destroy(stage, Longest + 3); var lamp = new GameObject("Lamp").AddComponent<Light>(); lamp.transform.SetParent(stage.transform, false); lamp.type = LightType.Spot; lamp.range = 15; lamp.spotAngle = 60; lamp.intensity = 0.02f; float until = Time.realtimeSinceStartup + Longest; int shown = 0;
            for (int light = 0; light < 2 && Time.realtimeSinceStartup < until; light++)
            {
                lamp.enabled = light > 0; lamp.shadows = Quality.Shadows > 0 ? LightShadows.Hard : LightShadows.None; for (int i = 0; i < acts.Count && Time.realtimeSinceStartup < until; i += AtOnce)
                {
                    stage.transform.SetPositionAndRotation(eye.position, eye.rotation); var now = new GameObject("Specks"); now.transform.SetParent(stage.transform, false); for (int k = i; k < acts.Count && k < i + AtOnce; k++) One(acts[k], now.transform, (k - i - 1) * 0.4f); // near enough to throw a shadow, or that would not be rehearsed
                    yield return null; yield return null; Object.Destroy(now); if (light > 0) shown = Mathf.Min(acts.Count, i + AtOnce);
                }
            }
            Object.Destroy(stage); for (int i = 0; i < shown; i++) known.Add(names[i]);
        }

        private static void One(Act a, Transform stage, float x)
        {
            var g = new GameObject("Speck") { layer = Layers.Loading }; g.transform.SetParent(stage, false); g.transform.localPosition = new Vector3(x, 0, 11); g.transform.localScale = Vector3.one * (0.001f / Mathf.Max(0.01f, a.mesh.bounds.extents.magnitude));
            if (a.bones > 0) { SkinnedMeshRenderer s = g.AddComponent<SkinnedMeshRenderer>(); var b = new Transform[a.bones]; for (int i = 0; i < b.Length; i++) b[i] = g.transform; s.bones = b; s.rootBone = g.transform; s.sharedMesh = a.mesh; s.localBounds = a.mesh.bounds; s.sharedMaterials = a.look; }
            else { g.AddComponent<MeshFilter>().sharedMesh = a.mesh; g.AddComponent<MeshRenderer>().sharedMaterials = a.look; }
        }
    }
}
