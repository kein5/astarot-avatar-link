using System.Collections.Generic;
using System.Linq;
using nadena.dev.modular_avatar.core;
using UnityEditor;
using UnityEngine;

namespace Hicpacth.Editor
{
    internal static class CombinedBadges
    {
        // Geometry, not shader properties, controls visibility even with Unlit/Transparent.
        // A 100% frame covers the peak of the Speaking pulse without extrapolation.
        private const float Peak = 1.14f;

        public static void Apply(HicpacthBadges marker)
        {
            var row = marker.badges;
            var sources = new[] { "Translating", "Speaking", "Voice changer", "TTS" }
                .Select(name => row.Find(name).GetComponent<MeshFilter>()).ToArray();
            var renderer = row.gameObject.AddComponent<SkinnedMeshRenderer>();
            var first = sources[0].GetComponent<MeshRenderer>();
            renderer.sharedMaterial = first.sharedMaterial;
            renderer.shadowCastingMode = first.shadowCastingMode;
            renderer.receiveShadows = first.receiveShadows;
            renderer.lightProbeUsage = first.lightProbeUsage;
            renderer.reflectionProbeUsage = first.reflectionProbeUsage;
            renderer.motionVectorGenerationMode = first.motionVectorGenerationMode;
            renderer.allowOcclusionWhenDynamic = false;
            renderer.sharedMesh = BuildMesh(sources);
            renderer.localBounds = renderer.sharedMesh.bounds;
            renderer.enabled = false;

            var merge = marker.GetComponent<ModularAvatarMergeAnimator>();
            var controller = new AnimatorOverrideController(merge.animator);
            var shapes = sources.ToDictionary(s => row.name + "/" + s.name, s => s.name);
            foreach (var clip in merge.animator.animationClips.Distinct())
            {
                var replacement = ConvertClip(clip, row.name, shapes);
                if (replacement != null) controller[clip] = replacement;
            }
            merge.animator = controller;
            foreach (var source in sources)
            {
                Object.DestroyImmediate(source.gameObject);
            }
        }

        private static Mesh BuildMesh(MeshFilter[] sources)
        {
            var quads = sources.Select(s => s.sharedMesh).ToArray();
            var count = quads.Sum(q => q.vertexCount);
            var mesh = new Mesh
            {
                name = "ASTAROT Badges",
                vertices = new Vector3[count],
                uv = quads.SelectMany(q => q.uv).ToArray(),
                normals = quads.SelectMany(q => q.normals).ToArray(),
            };
            var indices = new List<int>();
            var offset = 0;
            for (int i = 0; i < quads.Length; i++)
            {
                var quad = quads[i];
                foreach (var index in quad.triangles) indices.Add(offset + index);
                var delta = new Vector3[count];
                var vertices = quad.vertices;
                for (int j = 0; j < vertices.Length; j++) delta[offset + j] = vertices[j] * Peak;
                mesh.AddBlendShapeFrame(sources[i].name, 100f, delta, null, null);
                offset += quad.vertexCount;
            }
            mesh.triangles = indices.ToArray();
            mesh.bounds = quads[0].bounds;
            return mesh;
        }

        private static AnimationClip ConvertClip(AnimationClip clip, string row, Dictionary<string, string> shapes)
        {
            var bindings = AnimationUtility.GetCurveBindings(clip);
            if (!bindings.Any(b => shapes.ContainsKey(b.path))) return null;

            var copy = Object.Instantiate(clip);
            var wroteHeartbeat = false;
            foreach (var binding in bindings)
            {
                if (!shapes.TryGetValue(binding.path, out var shape)) continue;
                AnimationUtility.SetEditorCurve(copy, binding, null);
                if (binding.type == typeof(MeshRenderer))
                {
                    if (wroteHeartbeat) continue;
                    var enabled = EditorCurveBinding.FloatCurve(row, typeof(SkinnedMeshRenderer), "m_Enabled");
                    AnimationUtility.SetEditorCurve(copy, enabled, AnimationUtility.GetEditorCurve(clip, binding));
                    wroteHeartbeat = true;
                    continue;
                }

                // Use one visibility binding per quad. Speaking Off also resets the old
                // Transform scale to 1, so read the pulse only when Speaking is active.
                if (binding.propertyName != "m_IsActive") continue;
                var curve = AnimationUtility.GetEditorCurve(clip, binding);
                if (shape == "Speaking" && curve.Evaluate(0) > 0)
                {
                    var scale = bindings.First(b => b.path == binding.path && b.propertyName == "m_LocalScale.x");
                    curve = AnimationUtility.GetEditorCurve(clip, scale);
                }
                var keys = curve.keys;
                for (int i = 0; i < keys.Length; i++)
                {
                    keys[i].value *= 100f / Peak;
                    keys[i].inTangent *= 100f / Peak;
                    keys[i].outTangent *= 100f / Peak;
                }
                curve.keys = keys;
                AnimationUtility.SetEditorCurve(copy,
                    EditorCurveBinding.FloatCurve(row, typeof(SkinnedMeshRenderer), "blendShape." + shape), curve);
            }
            return copy;
        }
    }
}
