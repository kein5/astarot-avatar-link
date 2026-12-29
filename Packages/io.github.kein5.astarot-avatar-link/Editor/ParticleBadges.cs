using nadena.dev.modular_avatar.core;
using UnityEditor;
using UnityEngine;

namespace Hicpacth.Editor
{
    internal static class ParticleBadges
    {
        public static void Apply(HicpacthBadges marker)
        {
            Material material = null;
            // Keep the heartbeat states and timing. Only their renderer bindings change.
            var merge = marker.GetComponent<ModularAvatarMergeAnimator>();
            var controller = new AnimatorOverrideController(merge.animator);
            foreach (var clip in merge.animator.animationClips)
            {
                AnimationClip replacement = null;
                foreach (var binding in AnimationUtility.GetCurveBindings(clip))
                {
                    if (binding.type != typeof(MeshRenderer) || binding.propertyName != "m_Enabled") continue;
                    // Both heartbeat clips reference the same objects. Convert each only once,
                    // leaving any other renderers added under the prefab alone.
                    var badge = marker.transform.Find(binding.path);
                    if (badge.TryGetComponent<MeshRenderer>(out var source))
                    {
                        // View alignment already turns the whole offset quad toward the viewer.
                        if (material == null)
                        {
                            material = new Material(source.sharedMaterial);
                            material.SetFloat("_Billboard", 0f);
                        }
                        ReplaceRenderer(source, material);
                    }

                    replacement ??= Object.Instantiate(clip);
                    var target = EditorCurveBinding.FloatCurve(binding.path, typeof(ParticleSystemRenderer), binding.propertyName);
                    AnimationUtility.SetEditorCurve(replacement, binding, null);
                    AnimationUtility.SetEditorCurve(replacement, target, AnimationUtility.GetEditorCurve(clip, binding));
                }
                if (replacement != null) controller[clip] = replacement;
            }
            merge.animator = controller;
        }

        private static void ReplaceRenderer(MeshRenderer source, Material material)
        {
            var badge = source.gameObject;
            var filter = badge.GetComponent<MeshFilter>();
            var mesh = filter.sharedMesh;
            Object.DestroyImmediate(source);
            Object.DestroyImmediate(filter);

            var system = badge.AddComponent<ParticleSystem>();
            var main = system.main;
            // A single persistent particle avoids gaps at loop boundaries.
            main.loop = false;
            main.startLifetime = float.PositiveInfinity;
            main.maxParticles = 1;
            main.startSpeed = 0f;
            main.startSize = 1f;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            // The original quads face +Z. Turn them around for Unity's view space.
            main.startRotation3D = true;
            main.startRotationY = Mathf.PI;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var shape = system.shape;
            shape.enabled = false;
            var emission = system.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });

            var renderer = badge.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = mesh;
            renderer.alignment = ParticleSystemRenderSpace.View;
            renderer.sharedMaterial = material;
            renderer.allowOcclusionWhenDynamic = false;
        }
    }
}
