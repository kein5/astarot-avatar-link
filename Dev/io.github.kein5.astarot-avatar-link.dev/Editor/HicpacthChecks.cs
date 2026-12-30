using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using nadena.dev.modular_avatar.core;
using nadena.dev.ndmf;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;
using VRC.SDK3.Dynamics.Constraint.Components;
using VRC.SDKBase.Validation.Performance;
using VRC.SDKBase.Validation.Performance.Stats;

namespace Hicpacth.Dev
{
    /// <summary>
    /// Checks the prefab the way a user would use it: it is put on a test avatar (a humanoid made
    /// here), the avatar is built with NDMF and Modular Avatar as for an upload, and the result is
    /// checked: the parameters, the menu, the FX layers, where the anchors went, and what the FX
    /// layers do when the parameters change. It also renders pictures of the badges.
    ///
    /// Batch: Unity -batchmode -projectPath &lt;dev project&gt; -executeMethod Hicpacth.Dev.HicpacthChecks.RunFromCommandLine -hicpacthOut &lt;folder&gt;
    /// (without -quit: it exits by itself, with 1 when a check fails).
    /// </summary>
    public static class HicpacthChecks
    {
        private static readonly List<string> Lines = new List<string>();
        private static int _failures;
        private static string _outDir;

        public static async void RunFromCommandLine()
        {
            var args = System.Environment.GetCommandLineArgs();
            var index = System.Array.IndexOf(args, "-hicpacthOut");
            _outDir = index >= 0 && index + 1 < args.Length ? args[index + 1] : Path.GetFullPath("Logs/hicpacth-checks");
            var code = 1;
            try
            {
                code = await Run(_outDir);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
            }
            finally
            {
                EditorApplication.Exit(code);
            }
        }

        [MenuItem("Tools/ASTAROT Avatar Link (development)/Run the checks")]
        public static async void RunFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }
            await Run(Path.GetFullPath("Logs/hicpacth-checks"));
        }

        public static async Task<int> Run(string outDir)
        {
            _outDir = outDir;
            Lines.Clear();
            _failures = 0;
            Directory.CreateDirectory(outDir);
            try
            {
                await RunChecks();
            }
            catch (System.Exception e)
            {
                Fail("exception: " + e);
                throw;
            }
            finally
            {
                WriteReport();
            }
            return _failures == 0 ? 0 : 1;
        }

        private static async Task RunChecks()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HicpacthBuilder.PrefabPath);
            Check(prefab != null, "the prefab exists at " + HicpacthBuilder.PrefabPath);
            if (prefab == null)
            {
                return;
            }
            CheckPrefab(prefab);
            CheckAddToAvatarMenu(prefab);

            // Avatars covering sizing, chest fallbacks, scene pose, manual mode, non-humanoid
            // fallback, and merging into an existing Write Defaults On avatar.
            var built = BuildAndCheck(prefab, "Reference", 1f, withUpperChest: true, keepBuilt: true);
            BuildAndCheck(prefab, "Tall, no upper chest", 1.5f, withUpperChest: false);
            BuildAndCheck(prefab, "Scaled root", 1f, withUpperChest: true, rootScale: 0.8f);
            BuildAndCheck(prefab, "Moved and rotated", 1f, withUpperChest: true,
                rootPosition: new Vector3(2.5f, 0.5f, -1.5f), rootRotation: Quaternion.Euler(0f, 135f, 0f));
            CheckManualPlacement(prefab);
            CheckFallbacks(prefab);
            CheckNonHumanoid(prefab);
            CheckWriteDefaultsOnMerge(prefab);
            if (built != null)
            {
                CheckPlaceCandidate(built.GetComponent<VRCAvatarDescriptor>());
                CheckRanks(built, true);
                CheckAnimator(built);
                await RenderPictures(built);
                Object.DestroyImmediate(built);
            }

            var separate = BuildAndCheck(prefab, "Separate", 1f, true, keepBuilt: true, separate: true);
            CheckRanks(separate, false);
            CheckAnimator(separate);
            Object.DestroyImmediate(separate);
            CheckInstallations(prefab);

            var particles = BuildAndCheck(prefab, "Particles", 1f, withUpperChest: true, keepBuilt: true, particles: true);
            if (particles != null)
            {
                var row = particles.transform.Find("ASTAROT Avatar Link/" + HicpacthBuilder.BadgesPath);
                var renderers = row.GetComponentsInChildren<ParticleSystemRenderer>(true);
                Check(renderers.Length == 4 && row.GetComponentsInChildren<MeshRenderer>(true).Length == 0 &&
                    row.GetComponentsInChildren<MeshFilter>(true).Length == 0, "only particle renderers remain on the row");
                Check(renderers.Select(r => r.sharedMaterial).Distinct().Count() == 1 &&
                    renderers.All(r => r.GetComponent<ParticleSystem>().main.maxParticles == 1),
                    "the badges share one material and allow at most one particle each");
                CheckAnimator(particles);
                await RenderPictures(particles, "particles-");
                Object.DestroyImmediate(particles);
            }
        }

        private static void CheckAddToAvatarMenu(GameObject prefab)
        {
            var avatar = MakeAvatar("Menu", 1f, true, 0.8f, Vector3.right, Quaternion.Euler(0f, 45f, 0f));
            Selection.activeGameObject = avatar.transform.GetChild(0).gameObject;
            Undo.IncrementCurrentGroup();
            bool executed = EditorApplication.ExecuteMenuItem("GameObject/ASTAROT Avatar Link/Add to Avatar");
            Check(executed, "Add to Avatar runs from a child of the avatar");
            if (executed)
            {
                var instance = Selection.activeGameObject;
                Check(instance != null && instance.transform.parent == avatar.transform &&
                      PrefabUtility.GetCorrespondingObjectFromSource(instance) == prefab &&
                      !PrefabUtility.HasPrefabInstanceAnyOverrides(instance, false),
                    "the menu selects the original prefab instance directly under the avatar without overrides");
                Undo.PerformUndo();
                Check(avatar.GetComponentInChildren<HicpacthBadges>(true) == null, "Undo removes Avatar Link");
            }
            Object.DestroyImmediate(avatar);
        }

        private static void Check(bool ok, string what)
        {
            Lines.Add((ok ? "PASS " : "FAIL ") + what);
            if (!ok)
            {
                _failures++;
                Debug.LogError("[Hicpacth check] FAIL " + what);
            }
        }

        private static void Fail(string what) => Check(false, what);

        private static void Note(string what) => Lines.Add("NOTE " + what);

        private static void WriteReport()
        {
            var text = new StringBuilder();
            text.AppendLine($"# ASTAROT Avatar Link checks: {Lines.Count(l => l.StartsWith("PASS"))} passed, {_failures} failed");
            text.AppendLine();
            text.AppendLine($"Unity {Application.unityVersion}, graphics {SystemInfo.graphicsDeviceType}");
            text.AppendLine();
            foreach (var line in Lines)
            {
                text.AppendLine("- " + line);
            }
            Debug.Log("[Hicpacth check] report\n" + text);
            File.WriteAllText(Path.Combine(_outDir, "report.md"), text.ToString());
        }

        // ---- The prefab as shipped ----

        private static void CheckPrefab(GameObject prefab)
        {
            var parameters = prefab.GetComponent<ModularAvatarParameters>();
            Check(parameters != null, "the prefab's root has MA Parameters");
            var expected = new Dictionary<string, (ParameterSyncType type, bool saved, float value)>
            {
                [HicpacthBuilder.Translating] = (ParameterSyncType.Bool, false, 0f),
                [HicpacthBuilder.Speaking] = (ParameterSyncType.Bool, false, 0f),
                [HicpacthBuilder.VoiceChanger] = (ParameterSyncType.Bool, false, 0f),
                [HicpacthBuilder.Alive] = (ParameterSyncType.Int, false, 0f),
                [HicpacthBuilder.TTS] = (ParameterSyncType.Bool, false, 0f),
                [HicpacthBuilder.Phrase] = (ParameterSyncType.Int, false, 0f),
                [HicpacthBuilder.Show] = (ParameterSyncType.Bool, true, 1f),
                [HicpacthBuilder.Place] = (ParameterSyncType.Int, true, 0f),
            };
            if (parameters != null)
            {
                Check(parameters.parameters.Count == expected.Count, $"MA Parameters declares {expected.Count} parameters (found {parameters.parameters.Count})");
                foreach (var missing in expected.Keys.Except(parameters.parameters.Select(p => p.nameOrPrefix)))
                {
                    Fail($"MA Parameters is missing {missing}");
                }
                foreach (var p in parameters.parameters)
                {
                    var known = expected.TryGetValue(p.nameOrPrefix, out var e);
                    Check(known && p.syncType == e.type && p.saved == e.saved && Mathf.Approximately(p.defaultValue, e.value) && p.localOnly == (p.nameOrPrefix == HicpacthBuilder.Phrase) && !p.internalParameter && !p.isPrefix && string.IsNullOrEmpty(p.remapTo),
                        $"MA Parameters: {p.nameOrPrefix} is {p.syncType}, localOnly={p.localOnly}, saved={p.saved}, default {p.defaultValue}, not renamed");
                }
            }
            var merge = prefab.GetComponent<ModularAvatarMergeAnimator>();
            Check(merge != null && merge.animator != null && merge.layerType == VRCAvatarDescriptor.AnimLayerType.FX && merge.pathMode == MergeAnimatorPathMode.Relative && merge.matchAvatarWriteDefaults,
                "MA Merge Animator merges the controller into FX, relative paths, matching the avatar's write defaults");
            var marker = prefab.GetComponent<HicpacthBadges>();
            Check(marker != null && !marker.useParticles && !marker.separateMeshes && marker.installation == HicpacthBadges.Installation.Switchable && marker.placeAutomatically && Mathf.Approximately(marker.size, 1f) && marker.anchorHead && marker.anchorChest && marker.anchorWrist && marker.badges,
                "the marker places the badges automatically at size 1 and knows its anchors and row");
            var renderers = prefab.GetComponentsInChildren<MeshRenderer>(true);
            Check(renderers.Length == 4 && renderers.All(r => !r.gameObject.activeSelf), "four badge renderers, all off in the prefab");
            Check(renderers.All(r => r.sharedMaterial != null && r.sharedMaterial.shader != null && r.sharedMaterial.shader.name == "Hicpacth/Badge"), "the badges use the Hicpacth/Badge shader");
            Check(renderers.Select(r => r.sharedMaterial).Distinct().Count() == 1, "the four badges share one material");
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(HicpacthBuilder.ShaderPath);
            if (shader == null)
            {
                Fail("cannot load the badge shader at " + HicpacthBuilder.ShaderPath);
                return;
            }
            var messages = ShaderUtil.GetShaderMessages(shader);
            Check(shader.isSupported && messages.All(m => m.severity != UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error),
                "the shader compiles without errors on " + SystemInfo.graphicsDeviceType + (messages.Length > 0 ? ": " + string.Join("; ", messages.Select(m => m.message)) : ""));
            Check(TagOf(shader, "VRCFallback") == "UnlitTransparent", "the shader names its VRChat fallback (UnlitTransparent)");
        }

        private static string TagOf(Shader shader, string tag)
        {
            var material = new Material(shader);
            try
            {
                return material.GetTag(tag, false, "");
            }
            finally
            {
                Object.DestroyImmediate(material);
            }
        }

        // ---- A test avatar ----

        private static readonly (HumanBodyBones bone, HumanBodyBones parent, Vector3 position)[] Skeleton =
        {
            (HumanBodyBones.Hips, HumanBodyBones.LastBone, new Vector3(0f, 0.78f, 0f)),
            (HumanBodyBones.Spine, HumanBodyBones.Hips, new Vector3(0f, 0.88f, 0f)),
            (HumanBodyBones.Chest, HumanBodyBones.Spine, new Vector3(0f, 0.99f, 0f)),
            (HumanBodyBones.UpperChest, HumanBodyBones.Chest, new Vector3(0f, 1.08f, 0f)),
            (HumanBodyBones.Neck, HumanBodyBones.UpperChest, new Vector3(0f, 1.17f, 0f)),
            (HumanBodyBones.Head, HumanBodyBones.Neck, new Vector3(0f, 1.23f, 0f)),
            (HumanBodyBones.LeftShoulder, HumanBodyBones.UpperChest, new Vector3(-0.04f, 1.14f, 0f)),
            (HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftShoulder, new Vector3(-0.13f, 1.14f, 0f)),
            (HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftUpperArm, new Vector3(-0.36f, 1.14f, 0f)),
            (HumanBodyBones.LeftHand, HumanBodyBones.LeftLowerArm, new Vector3(-0.58f, 1.14f, 0f)),
            (HumanBodyBones.RightShoulder, HumanBodyBones.UpperChest, new Vector3(0.04f, 1.14f, 0f)),
            (HumanBodyBones.RightUpperArm, HumanBodyBones.RightShoulder, new Vector3(0.13f, 1.14f, 0f)),
            (HumanBodyBones.RightLowerArm, HumanBodyBones.RightUpperArm, new Vector3(0.36f, 1.14f, 0f)),
            (HumanBodyBones.RightHand, HumanBodyBones.RightLowerArm, new Vector3(0.58f, 1.14f, 0f)),
            (HumanBodyBones.LeftUpperLeg, HumanBodyBones.Hips, new Vector3(-0.08f, 0.74f, 0f)),
            (HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftUpperLeg, new Vector3(-0.08f, 0.40f, 0f)),
            (HumanBodyBones.LeftFoot, HumanBodyBones.LeftLowerLeg, new Vector3(-0.08f, 0.06f, 0f)),
            (HumanBodyBones.RightUpperLeg, HumanBodyBones.Hips, new Vector3(0.08f, 0.74f, 0f)),
            (HumanBodyBones.RightLowerLeg, HumanBodyBones.RightUpperLeg, new Vector3(0.08f, 0.40f, 0f)),
            (HumanBodyBones.RightFoot, HumanBodyBones.RightLowerLeg, new Vector3(0.08f, 0.06f, 0f)),
        };

        /// <summary>
        /// A humanoid of about 1.38 m (eyes at 1.25 m) times <paramref name="scale"/>, in a T pose,
        /// with simple shapes for a body so that the pictures show where the badges are. The root
        /// then gets <paramref name="rootPosition"/>, <paramref name="rootRotation"/> and
        /// <paramref name="rootScale"/>, to match an avatar placed and resized in a scene.
        /// </summary>
        private static GameObject MakeAvatar(string name, float scale, bool withUpperChest, float rootScale, Vector3 rootPosition, Quaternion rootRotation, bool withChest = true)
        {
            var root = new GameObject(name);
            var armature = new GameObject("Armature");
            armature.transform.SetParent(root.transform, false);
            var bones = new Dictionary<HumanBodyBones, Transform>();
            foreach (var (bone, parent, position) in Skeleton)
            {
                if ((bone == HumanBodyBones.UpperChest && (!withUpperChest || !withChest))
                    || (bone == HumanBodyBones.Chest && !withChest))
                {
                    continue;
                }
                var actualParent = parent;
                if (actualParent == HumanBodyBones.UpperChest && (!withUpperChest || !withChest))
                {
                    actualParent = HumanBodyBones.Chest;
                }
                if (actualParent == HumanBodyBones.Chest && !withChest)
                {
                    actualParent = HumanBodyBones.Spine;
                }
                var go = new GameObject(bone.ToString());
                go.transform.SetParent(actualParent == HumanBodyBones.LastBone ? armature.transform : bones[actualParent], true);
                go.transform.position = position * scale;
                bones[bone] = go.transform;
            }

            var skin = new Material(Shader.Find("Standard")) { color = new Color(0.72f, 0.74f, 0.8f) };
            void Shape(PrimitiveType type, HumanBodyBones bone, Vector3 position, Vector3 size)
            {
                var shape = GameObject.CreatePrimitive(type);
                Object.DestroyImmediate(shape.GetComponent<Collider>());
                shape.GetComponent<MeshRenderer>().sharedMaterial = skin;
                shape.transform.SetParent(bones[bone], true);
                shape.transform.position = position * scale;
                shape.transform.localScale = size * scale;
            }
            Shape(PrimitiveType.Sphere, HumanBodyBones.Head, new Vector3(0f, 1.3f, 0f), new Vector3(0.22f, 0.24f, 0.22f));
            Shape(PrimitiveType.Capsule, withChest ? HumanBodyBones.Chest : HumanBodyBones.Spine, new Vector3(0f, 0.98f, 0f), new Vector3(0.26f, 0.2f, 0.17f));
            Shape(PrimitiveType.Capsule, HumanBodyBones.Hips, new Vector3(0f, 0.6f, 0f), new Vector3(0.2f, 0.36f, 0.15f));
            Shape(PrimitiveType.Cube, HumanBodyBones.LeftUpperArm, new Vector3(-0.36f, 1.14f, 0f), new Vector3(0.46f, 0.06f, 0.06f));
            Shape(PrimitiveType.Cube, HumanBodyBones.RightUpperArm, new Vector3(0.36f, 1.14f, 0f), new Vector3(0.46f, 0.06f, 0.06f));
            Shape(PrimitiveType.Sphere, HumanBodyBones.LeftHand, new Vector3(-0.62f, 1.14f, 0f), new Vector3(0.09f, 0.04f, 0.07f));
            Shape(PrimitiveType.Sphere, HumanBodyBones.RightHand, new Vector3(0.62f, 1.14f, 0f), new Vector3(0.09f, 0.04f, 0.07f));

            var description = new HumanDescription
            {
                human = bones.Select(b => new HumanBone
                {
                    boneName = b.Value.name,
                    humanName = HumanTrait.BoneName[(int)b.Key],
                    limit = new HumanLimit { useDefaultValues = true },
                }).ToArray(),
                skeleton = root.GetComponentsInChildren<Transform>(true).Select(t => new SkeletonBone
                {
                    name = t.name,
                    position = t.localPosition,
                    rotation = t.localRotation,
                    scale = t.localScale,
                }).ToArray(),
                upperArmTwist = 0.5f,
                lowerArmTwist = 0.5f,
                upperLegTwist = 0.5f,
                lowerLegTwist = 0.5f,
                armStretch = 0.05f,
                legStretch = 0.05f,
                feetSpacing = 0f,
                hasTranslationDoF = false,
            };
            var avatar = AvatarBuilder.BuildHumanAvatar(root, description);
            avatar.name = name;
            var animator = root.AddComponent<Animator>();
            animator.avatar = avatar;
            Check(avatar.isValid && avatar.isHuman, $"[{name}] the test avatar is a valid humanoid");

            root.transform.SetPositionAndRotation(rootPosition, rootRotation);
            root.transform.localScale = Vector3.one * rootScale;
            // The view position is a distance in the world, so it includes the root's scale.
            var descriptor = root.AddComponent<VRCAvatarDescriptor>();
            descriptor.ViewPosition = new Vector3(0f, 1.25f, 0.07f) * (scale * rootScale);
            return root;
        }

        // ---- Building ----

        private static GameObject BuildAndCheck(
            GameObject prefab,
            string name,
            float scale,
            bool withUpperChest,
            float rootScale = 1f,
            Vector3 rootPosition = default,
            Quaternion? rootRotation = null,
            bool keepBuilt = false,
            bool particles = false, bool separate = false)
        {
            var avatar = MakeAvatar(name, scale, withUpperChest, rootScale, rootPosition, rootRotation ?? Quaternion.identity);
            scale *= rootScale;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, avatar.transform);
            Check(instance != null, $"[{name}] the prefab drops onto the avatar's root");

            instance.GetComponent<HicpacthBadges>().useParticles = particles;
            instance.GetComponent<HicpacthBadges>().separateMeshes = separate;
            var built = Object.Instantiate(avatar);
            built.name = name + " (built)";
            avatar.SetActive(false);
            AvatarProcessor.ProcessAvatar(built);
            var root = built.transform;
            var animator = built.GetComponent<Animator>();

            Check(built.GetComponentsInChildren<HicpacthBadges>(true).Length == 0, $"[{name}] the editor-only marker is gone after the build");
            Check(built.GetComponentsInChildren<AvatarTagComponent>(true).Length == 0, $"[{name}] no Modular Avatar component is left after the build");

            var descriptor = built.GetComponent<VRCAvatarDescriptor>();
            CheckExpressionParameters(name, descriptor.expressionParameters);
            CheckMenu(name, descriptor.expressionsMenu);
            var fx = FindFx(descriptor);
            Check(fx != null, $"[{name}] the avatar has an FX controller");
            if (fx != null)
            {
                CheckFx(name, fx, built);
            }

            // Where the anchors went.
            var prefabRoot = root.Find("ASTAROT Avatar Link");
            Check(prefabRoot != null, $"[{name}] the prefab's root is still on the avatar");
            var head = FindBone(animator, HumanBodyBones.Head);
            var chestBone = withUpperChest ? HumanBodyBones.UpperChest : HumanBodyBones.Chest;
            var chest = FindBone(animator, chestBone);
            var lowerArm = FindBone(animator, HumanBodyBones.LeftLowerArm);
            var anchors = FindAll(root, HicpacthBuilder.AnchorNames);
            Check(anchors[0] != null && head != null && anchors[0].parent == head, $"[{name}] the head anchor is on the head bone");
            Check(anchors[1] != null && chest != null && anchors[1].parent == chest, $"[{name}] the chest anchor is on the {chestBone} bone");
            Check(anchors[2] != null && lowerArm != null && anchors[2].parent == lowerArm, $"[{name}] the wrist anchor is on the left lower arm");
            if (anchors.All(a => a != null))
            {
                var eye = 1.25f * scale;
                var expectedHead = root.position + root.up * (eye + 0.24f * scale);
                Check(Near(anchors[0].position, expectedHead), $"[{name}] the head anchor is 0.24 × size above the eyes, over the head: {anchors[0].position:F3}");
                var neck = FindBone(animator, HumanBodyBones.Neck);
                Check(chest != null && neck != null && Near(anchors[1].position,
                    Vector3.Lerp(chest.position, neck.position, 0.3f) + root.forward * (0.17f * scale)),
                    $"[{name}] the chest anchor is in front of the chest, 30% toward the neck: {anchors[1].position:F3}");
                var hand = FindBone(animator, HumanBodyBones.LeftHand);
                if (hand == null || lowerArm == null)
                {
                    Fail($"[{name}] the wrist position requires both the left hand and lower arm");
                }
                else
                {
                    var towardElbow = (lowerArm.position - hand.position).normalized;
                    var expectedWrist = hand.position + towardElbow * (0.07f * scale) + root.up * (0.1f * scale);
                    Check(Near(anchors[2].position, expectedWrist), $"[{name}] the wrist anchor is above the wrist, toward the elbow: {anchors[2].position:F3}");
                }
                Check(anchors.All(a => Quaternion.Angle(a.rotation, root.rotation) < 0.1f),
                    $"[{name}] every anchor keeps the avatar's orientation");
                Note($"[{name}] anchors: head {anchors[0].position:F3}, chest {anchors[1].position:F3}, wrist {anchors[2].position:F3}");
            }

            var badges = prefabRoot != null ? prefabRoot.Find(HicpacthBuilder.BadgesPath) : null;
            Check(badges != null && Mathf.Abs(badges.lossyScale.y - scale) < 0.001f, $"[{name}] the row is scaled to the avatar ({(badges != null ? badges.lossyScale.y : 0f):F3} for {scale})");
            var constraint = badges != null ? badges.GetComponent<VRCParentConstraint>() : null;
            var hasThreeSources = constraint != null && constraint.Sources.Count == 3;
            Check(hasThreeSources && constraint.IsActive, $"[{name}] the row has an active parent constraint with three sources");
            if (hasThreeSources && anchors.All(a => a != null))
            {
                Check(constraint.Sources[0].SourceTransform == anchors[0] && constraint.Sources[1].SourceTransform == anchors[1] && constraint.Sources[2].SourceTransform == anchors[2],
                    $"[{name}] the constraint's sources are the head, chest and wrist anchors, in that order");
                Check(Mathf.Approximately(constraint.Sources[0].Weight, 1f) && constraint.Sources[1].Weight == 0f && constraint.Sources[2].Weight == 0f,
                    $"[{name}] the row follows the head anchor at first");
            }

            if (keepBuilt)
            {
                return built;
            }
            Object.DestroyImmediate(built);
            return null;
        }

        // Probe only a copy. Unity serialization cannot test VRChat's saved data migration
        // or network sync between clients, so the shipped parameter stays at eight bits.
        private static void CheckPlaceCandidate(VRCAvatarDescriptor descriptor)
        {
            var original = descriptor.expressionParameters;
            var candidate = Object.Instantiate(original);
            var restored = ScriptableObject.CreateInstance<VRCExpressionParameters>();
            try
            {
                var place = candidate.parameters.Single(p => p.name == HicpacthBuilder.Place);
                place.bitWidth = 2;
                EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(candidate), restored);
                var read = restored.parameters.Single(p => p.name == HicpacthBuilder.Place);
                var menu = descriptor.expressionsMenu.controls.Single(c => c.name == "ASTAROT").subMenu;
                var choices = menu.controls.Single(c => c.name == "Badge position").subMenu.controls;
                Check(read.bitWidth == 2 && read.valueType == VRCExpressionParameters.ValueType.Int &&
                    read.GetRepresentationByType() == VRCExpressionParameters.Parameter.ValueRepresentation.Unsigned &&
                    read.saved && read.networkSynced && read.defaultValue == 0 &&
                    choices.All(c => c.parameter.name == read.name && c.value >= 0 && c.value < (1 << read.bitWidth)) &&
                    original.CalcTotalCost() - restored.CalcTotalCost() == 6,
                    "Place candidate: unsigned 2-bit SDK round trip preserves flags, covers all three choices and saves six bits");
                Check(original.parameters.Single(p => p.name == HicpacthBuilder.Place).bitWidth == 8,
                    "the live Place parameter remains eight bits pending VRChat client checks");
            }
            finally
            {
                Object.DestroyImmediate(candidate);
                Object.DestroyImmediate(restored);
            }
        }

        private static void CheckRanks(GameObject built, bool combined)
        {
            // The reference avatar has seven basic meshes with one slot each. Add six
            // temporary renderers to exercise the Medium/Poor boundary as well.
            var extra = new GameObject("Extra slots");
            extra.transform.SetParent(built.transform, false);
            foreach (var slots in new[] { 7, 13 })
            {
                if (slots == 13)
                {
                    var source = built.GetComponentInChildren<MeshFilter>();
                    for (int i = 0; i < 6; i++)
                    {
                        var obj = new GameObject("Extra");
                        obj.transform.SetParent(extra.transform, false);
                        obj.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
                        obj.AddComponent<MeshRenderer>().sharedMaterial = source.GetComponent<MeshRenderer>().sharedMaterial;
                    }
                }
                var stats = new AvatarPerformanceStats(false);
                AvatarPerformance.CalculatePerformanceStats(built.name, built, stats, false);
                var rank = stats.GetPerformanceRatingForCategory(AvatarPerformanceCategory.Overall);
                var expected = slots == 7 ? (combined ? PerformanceRating.Good : PerformanceRating.Medium)
                    : (combined ? PerformanceRating.Medium : PerformanceRating.Poor);
                Check(stats.materialCount == slots + (combined ? 1 : 4) && stats.skinnedMeshCount == (combined ? 1 : 0) &&
                    rank == expected, $"{built.name}: {slots} slots -> {stats.materialCount}, skinned {stats.skinnedMeshCount}, rank {rank}");
            }
            Object.DestroyImmediate(extra);
        }

        private static void CheckInstallations(GameObject prefab)
        {
            foreach (HicpacthBadges.Installation mode in System.Enum.GetValues(typeof(HicpacthBadges.Installation)))
            {
                if (mode == HicpacthBadges.Installation.Switchable) continue;
                var avatar = MakeAvatar("Fixed " + mode, 1f, true, 1f, Vector3.zero, Quaternion.identity);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, avatar.transform);
                instance.GetComponent<HicpacthBadges>().installation = mode;
                var built = Object.Instantiate(avatar);
                Object.DestroyImmediate(avatar);
                AvatarProcessor.ProcessAvatar(built);
                var descriptor = built.GetComponent<VRCAvatarDescriptor>();
                var ours = descriptor.expressionParameters.parameters.Where(p => p.name.StartsWith("ASTAROT/")).ToArray();
                var budget = Object.Instantiate(descriptor.expressionParameters);
                budget.parameters = ours;
                Check(budget.CalcTotalCost() == (mode == HicpacthBadges.Installation.PhrasesOnly ? 0 : 13),
                    $"{mode}: synced cost {budget.CalcTotalCost()} bits");
                Object.DestroyImmediate(budget);
                var controls = descriptor.expressionsMenu.controls.Single(c => c.name == "ASTAROT").subMenu.controls;
                var buttons = controls.Single(c => c.name == "Phrases").subMenu.controls.SelectMany(c => c.subMenu.controls);
                Check(buttons.Select(c => (int)c.value).SequenceEqual(Enumerable.Range(1, 32)) &&
                    !ours.Single(p => p.name == HicpacthBuilder.Phrase).networkSynced, $"{mode}: all 32 local phrase buttons");
                var fx = FindFx(descriptor);
                var layers = fx.layers.Where(l => l.name.StartsWith("ASTAROT Badges")).ToArray();
                Check(!ours.Any(p => p.name == HicpacthBuilder.Place) && !fx.parameters.Any(p => p.name == HicpacthBuilder.Place) &&
                    !controls.Any(c => c.name == "Badge position") && !built.GetComponentInChildren<VRCParentConstraint>(true),
                    $"{mode}: no position parameter, menu or constraint");
                var row = built.GetComponentsInChildren<Transform>(true).SingleOrDefault(t => t.name == "Badges");
                if (mode == HicpacthBadges.Installation.PhrasesOnly)
                {
                    Check(row == null && layers.Length == 0 && ours.Length == 1 && controls.Count == 1,
                        "only phrases remain without badge FX or geometry");
                }
                else
                {
                    var bone = mode == HicpacthBadges.Installation.AboveHead ? HumanBodyBones.Head :
                        mode == HicpacthBadges.Installation.Chest ? HumanBodyBones.UpperChest : HumanBodyBones.LeftLowerArm;
                    var animator = built.GetComponent<Animator>();
                    Check(ours.Length == 7 && layers.Length == 6 && controls.Count == 2 &&
                        row.IsChildOf(FindBone(animator, bone)), $"{mode}: fixed to {bone} with six layers");
                    animator.runtimeAnimatorController = fx;
                    animator.Rebind();
                    animator.SetBool(HicpacthBuilder.Show, true);
                    animator.SetBool(HicpacthBuilder.TTS, true);
                    animator.SetInteger(HicpacthBuilder.Alive, 14);
                    for (int i = 0; i < 6; i++) animator.Update(0.05f);
                    var renderer = row.GetComponent<SkinnedMeshRenderer>();
                    Check(row.gameObject.activeInHierarchy && renderer.enabled &&
                        renderer.GetBlendShapeWeight(renderer.sharedMesh.GetBlendShapeIndex("TTS")) > 80,
                        $"{mode}: animation still reaches the row on the bone");
                }
                Object.DestroyImmediate(built);
            }
        }

        private static void CheckManualPlacement(GameObject prefab)
        {
            const string name = "Manual placement";
            var avatar = MakeAvatar(name, 1f, withUpperChest: true, rootScale: 1f, Vector3.zero, Quaternion.identity);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, avatar.transform);
            var marker = instance.GetComponent<HicpacthBadges>();
            marker.placeAutomatically = false;
            marker.size = 1.5f;
            var customHeadPosition = new Vector3(0.12f, 1.62f, 0.08f);
            var customHeadRotation = Quaternion.Euler(0f, 30f, 0f);
            marker.anchorHead.SetPositionAndRotation(customHeadPosition, customHeadRotation);

            var built = Object.Instantiate(avatar);
            built.name = name + " (built)";
            avatar.SetActive(false);
            AvatarProcessor.ProcessAvatar(built);
            var root = built.transform;
            var animator = built.GetComponent<Animator>();

            var anchors = FindAll(root, HicpacthBuilder.AnchorNames);
            var head = FindBone(animator, HumanBodyBones.Head);
            var chest = FindBone(animator, HumanBodyBones.UpperChest);
            Check(anchors[0] != null && head != null && anchors[0].parent == head,
                $"[{name}] the head anchor is on the head bone");
            Check(anchors[1] != null && chest != null && anchors[1].parent == chest,
                $"[{name}] the chest anchor is on the UpperChest bone");
            Check(anchors[0] != null && Near(anchors[0].position, customHeadPosition) && Quaternion.Angle(anchors[0].rotation, customHeadRotation) < 0.1f,
                $"[{name}] a hand-placed head anchor keeps its position and rotation");
            var prefabRoot = root.Find("ASTAROT Avatar Link");
            var badges = prefabRoot != null ? prefabRoot.Find(HicpacthBuilder.BadgesPath) : null;
            Check(badges != null && Mathf.Abs(badges.lossyScale.y - 1.5f) < 0.001f,
                $"[{name}] the row uses the manual size factor ({(badges != null ? badges.lossyScale.y : 0f):F3} for 1.5)");

            Object.DestroyImmediate(built);
        }

        private static void CheckFallbacks(GameObject prefab)
        {
            const string name = "Spine-only, zero view position";
            var avatar = MakeAvatar(name, 1f, withUpperChest: false, rootScale: 1f, Vector3.zero, Quaternion.identity, withChest: false);
            avatar.GetComponent<VRCAvatarDescriptor>().ViewPosition = Vector3.zero;
            PrefabUtility.InstantiatePrefab(prefab, avatar.transform);

            var built = Object.Instantiate(avatar);
            built.name = name + " (built)";
            avatar.SetActive(false);
            AvatarProcessor.ProcessAvatar(built);
            var animator = built.GetComponent<Animator>();

            var anchors = FindAll(built.transform, HicpacthBuilder.AnchorNames);
            var spine = FindBone(animator, HumanBodyBones.Spine);
            Check(anchors[1] != null && spine != null && anchors[1].parent == spine,
                $"[{name}] the chest anchor falls back to Spine when UpperChest and Chest are absent");

            var expectedEye = 1.23f * 1.08f;
            var expectedScale = expectedEye / 1.25f;
            var expectedHead = new Vector3(0f, expectedEye + 0.24f * expectedScale, 0f);
            Check(anchors[0] != null && Near(anchors[0].position, expectedHead),
                $"[{name}] zero ViewPosition falls back to head height × 1.08 ({anchors[0]?.position:F3})");
            var prefabRoot = built.transform.Find("ASTAROT Avatar Link");
            var badges = prefabRoot != null ? prefabRoot.Find(HicpacthBuilder.BadgesPath) : null;
            Check(badges != null && Mathf.Abs(badges.lossyScale.y - expectedScale) < 0.001f,
                $"[{name}] the row scales to the fallback eye height ({(badges != null ? badges.lossyScale.y : 0f):F3} for {expectedScale:F3})");

            Object.DestroyImmediate(built);
        }

        private static void CheckNonHumanoid(GameObject prefab)
        {
            const string name = "Non-humanoid";
            var avatar = new GameObject(name);
            avatar.AddComponent<Animator>();
            avatar.AddComponent<VRCAvatarDescriptor>();
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, avatar.transform);
            instance.GetComponent<HicpacthBadges>().size = 1.25f;

            var built = Object.Instantiate(avatar);
            built.name = name + " (built)";
            avatar.SetActive(false);
            AvatarProcessor.ProcessAvatar(built);

            Check(built.GetComponentsInChildren<HicpacthBadges>(true).Length == 0,
                $"[{name}] the editor-only marker is gone after the build");
            Check(built.GetComponentsInChildren<AvatarTagComponent>(true).Length == 0,
                $"[{name}] no Modular Avatar component is left after the build");
            var anchors = FindAll(built.transform, HicpacthBuilder.AnchorNames);
            Check(anchors.All(a => a != null), $"[{name}] all three anchors remain on the built avatar");
            var prefabRoot = built.transform.Find("ASTAROT Avatar Link");
            var badges = prefabRoot != null ? prefabRoot.Find(HicpacthBuilder.BadgesPath) : null;
            Check(badges != null && Mathf.Abs(badges.lossyScale.y - 1.25f) < 0.001f,
                $"[{name}] the row uses the configured size factor ({(badges != null ? badges.lossyScale.y : 0f):F3} for 1.25)");

            Object.DestroyImmediate(built);
        }

        private static void CheckWriteDefaultsOnMerge(GameObject prefab)
        {
            const string name = "Existing WD On avatar";
            var avatar = MakeAvatar(name, 1f, withUpperChest: true, rootScale: 1f, Vector3.zero, Quaternion.identity);
            var descriptor = avatar.GetComponent<VRCAvatarDescriptor>();

            var existingFx = new AnimatorController { name = "ExistingFX" };
            var baseMachine = new AnimatorStateMachine { name = "ExistingLayer" };
            var idle = baseMachine.AddState("Idle");
            idle.writeDefaultValues = true;
            existingFx.AddLayer(new AnimatorControllerLayer { name = "ExistingLayer", stateMachine = baseMachine, defaultWeight = 1f });
            descriptor.customizeAnimationLayers = true;
            descriptor.baseAnimationLayers = new[]
            {
                new VRCAvatarDescriptor.CustomAnimLayer
                {
                    type = VRCAvatarDescriptor.AnimLayerType.FX,
                    isDefault = false,
                    animatorController = existingFx,
                },
            };

            var existingParams = ScriptableObject.CreateInstance<VRCExpressionParameters>();
            existingParams.parameters = new[]
            {
                new VRCExpressionParameters.Parameter { name = "UserCustom", valueType = VRCExpressionParameters.ValueType.Bool, networkSynced = true, saved = true },
            };
            descriptor.customExpressions = true;
            descriptor.expressionParameters = existingParams;

            var existingMenu = ScriptableObject.CreateInstance<VRCExpressionsMenu>();
            existingMenu.controls = new List<VRCExpressionsMenu.Control>
            {
                new VRCExpressionsMenu.Control { name = "UserToggle", type = VRCExpressionsMenu.Control.ControlType.Toggle, parameter = new VRCExpressionsMenu.Control.Parameter { name = "UserCustom" }, value = 1f },
            };
            descriptor.expressionsMenu = existingMenu;

            PrefabUtility.InstantiatePrefab(prefab, avatar.transform);
            var built = Object.Instantiate(avatar);
            built.name = name + " (built)";
            avatar.SetActive(false);
            AvatarProcessor.ProcessAvatar(built);

            var builtDescriptor = built.GetComponent<VRCAvatarDescriptor>();
            CheckExpressionParameters(name, builtDescriptor.expressionParameters);
            CheckMenu(name, builtDescriptor.expressionsMenu);
            var custom = builtDescriptor.expressionParameters?.parameters?.FirstOrDefault(p => p?.name == "UserCustom");
            Check(custom != null && custom.valueType == VRCExpressionParameters.ValueType.Bool && custom.networkSynced && custom.saved,
                $"[{name}] UserCustom remains a synced, saved bool");
            var toggle = builtDescriptor.expressionsMenu?.controls?.FirstOrDefault(c => c?.name == "UserToggle");
            Check(toggle != null && toggle.type == VRCExpressionsMenu.Control.ControlType.Toggle &&
                toggle.parameter?.name == "UserCustom" && Mathf.Approximately(toggle.value, 1f),
                $"[{name}] UserToggle still sets UserCustom to 1");
            var mergedFx = FindFx(builtDescriptor);
            var ours = mergedFx != null ? mergedFx.layers.Where(l => l.name.StartsWith("ASTAROT Badges")).ToArray() : new AnimatorControllerLayer[0];
            Check(mergedFx != null && mergedFx.layers.Any(l => l.name == "ExistingLayer") && ours.Length == 7,
                $"[{name}] existing FX layer is kept alongside the seven ASTAROT Badges layers");
            var states = CheckLayerStates(name, ours);
            Check(ours.Length == 7 && states.Count > 0 && states.All(s => s.writeDefaultValues),
                $"[{name}] merged ASTAROT Badges states match the avatar's Write Defaults On");
            CheckAnimator(built);

            Object.DestroyImmediate(built);
            Object.DestroyImmediate(existingFx);
            Object.DestroyImmediate(existingParams);
            Object.DestroyImmediate(existingMenu);
        }

        private static Transform FindBone(Animator animator, HumanBodyBones bone)
        {
            return animator != null && animator.avatar != null && animator.avatar.isValid && animator.isHuman
                ? animator.GetBoneTransform(bone)
                : null;
        }

        private static Transform[] FindAll(Transform root, string[] names)
        {
            var all = root.GetComponentsInChildren<Transform>(true);
            return names.Select(n => all.FirstOrDefault(t => t.name == n)).ToArray();
        }

        private static bool Near(Vector3 a, Vector3 b, float tolerance = 0.005f) => Vector3.Distance(a, b) < tolerance;

        private static void CheckExpressionParameters(string name, VRCExpressionParameters parameters)
        {
            Check(parameters != null, $"[{name}] the avatar has expression parameters");
            if (parameters == null)
            {
                return;
            }
            var entries = parameters.parameters;
            if (entries == null)
            {
                Fail($"[{name}] the expression parameter array is missing");
                return;
            }
            var hasNullEntry = entries.Any(p => p == null);
            if (hasNullEntry)
            {
                Fail($"[{name}] the expression parameter array contains a null entry");
            }
            var expected = new Dictionary<string, (VRCExpressionParameters.ValueType type, bool saved, float value)>
            {
                [HicpacthBuilder.Translating] = (VRCExpressionParameters.ValueType.Bool, false, 0f),
                [HicpacthBuilder.Speaking] = (VRCExpressionParameters.ValueType.Bool, false, 0f),
                [HicpacthBuilder.VoiceChanger] = (VRCExpressionParameters.ValueType.Bool, false, 0f),
                [HicpacthBuilder.Alive] = (VRCExpressionParameters.ValueType.Int, false, 0f),
                [HicpacthBuilder.TTS] = (VRCExpressionParameters.ValueType.Bool, false, 0f),
                [HicpacthBuilder.Phrase] = (VRCExpressionParameters.ValueType.Int, false, 0f),
                [HicpacthBuilder.Show] = (VRCExpressionParameters.ValueType.Bool, true, 1f),
                [HicpacthBuilder.Place] = (VRCExpressionParameters.ValueType.Int, true, 0f),
            };
            foreach (var pair in expected)
            {
                var p = entries.FirstOrDefault(x => x?.name == pair.Key);
                Check(p != null && p.valueType == pair.Value.type && p.networkSynced == (pair.Key != HicpacthBuilder.Phrase) && p.saved == pair.Value.saved && Mathf.Approximately(p.defaultValue, pair.Value.value),
                    $"[{name}] expression parameter {pair.Key}: {pair.Value.type}, synced={p?.networkSynced}, saved={pair.Value.saved}, default {pair.Value.value}");
            }
            var ours = entries.Where(p => p?.name != null && expected.ContainsKey(p.name)).ToArray();
            var bits = ours.Where(p => p.networkSynced).Sum(p => p.valueType == VRCExpressionParameters.ValueType.Bool ? 1 : p.bitWidth);
            Check(bits == 21, $"[{name}] the prefab's synced parameters cost {bits} bits (5 + 8 + 8)");
            if (!hasNullEntry)
            {
                Note($"[{name}] all synced parameters on the test avatar: {parameters.CalcTotalCost()} bits");
            }
        }

        private static void CheckMenu(string name, VRCExpressionsMenu menu)
        {
            Check(menu != null, $"[{name}] the avatar has an expressions menu");
            var astarot = menu != null ? menu.controls?.FirstOrDefault(c => c?.name == "ASTAROT") : null;
            Check(astarot != null && astarot.type == VRCExpressionsMenu.Control.ControlType.SubMenu && astarot.subMenu != null && astarot.icon != null,
                $"[{name}] the root menu has the ASTAROT submenu with its icon");
            if (astarot?.subMenu == null)
            {
                return;
            }
            var show = astarot.subMenu.controls?.FirstOrDefault(c => c?.name == "Show badges");
            Check(show != null && show.type == VRCExpressionsMenu.Control.ControlType.Toggle && show.parameter?.name == HicpacthBuilder.Show && Mathf.Approximately(show.value, 1f) && show.icon != null,
                $"[{name}] ASTAROT > Show badges toggles {HicpacthBuilder.Show}");
            var phrases = astarot.subMenu.controls?.FirstOrDefault(c => c?.name == "Phrases");
            var pages = phrases?.subMenu?.controls;
            Check(phrases?.type == VRCExpressionsMenu.Control.ControlType.SubMenu && pages?.Count == 4,
                $"[{name}] ASTAROT > Phrases links to four pages");
            for (var page = 0; page < 4; page++)
            {
                var link = pages?.ElementAtOrDefault(page);
                var buttons = link?.subMenu?.controls;
                Check(link?.type == VRCExpressionsMenu.Control.ControlType.SubMenu && buttons?.Count == 8 &&
                    buttons.Select((button, i) => button?.type == VRCExpressionsMenu.Control.ControlType.Button &&
                        button.parameter?.name == HicpacthBuilder.Phrase && button.value == page * 8 + i + 1).All(ok => ok),
                    $"[{name}] page {page + 1} has eight consecutive momentary Phrase buttons");
            }
            var position = astarot.subMenu.controls?.FirstOrDefault(c => c?.name == "Badge position");
            Check(position != null && position.type == VRCExpressionsMenu.Control.ControlType.SubMenu && position.subMenu != null && position.icon != null,
                $"[{name}] ASTAROT > Badge position is a submenu with its icon");
            if (position?.subMenu == null)
            {
                return;
            }
            for (var i = 0; i < HicpacthBuilder.PlaceNames.Length; i++)
            {
                var item = position.subMenu.controls?.ElementAtOrDefault(i);
                Check(item != null && item.name == HicpacthBuilder.PlaceNames[i] && item.type == VRCExpressionsMenu.Control.ControlType.Toggle && item.parameter?.name == HicpacthBuilder.Place && Mathf.Approximately(item.value, i) && item.icon != null,
                    $"[{name}] Badge position > {HicpacthBuilder.PlaceNames[i]} sets {HicpacthBuilder.Place} to {i}");
            }
        }

        private static AnimatorController FindFx(VRCAvatarDescriptor descriptor)
        {
            return descriptor.baseAnimationLayers?.Where(layer => layer.type == VRCAvatarDescriptor.AnimLayerType.FX)
                .Select(layer => layer.animatorController)
                .FirstOrDefault() as AnimatorController;
        }

        private static List<AnimatorState> CheckLayerStates(string name, AnimatorControllerLayer[] layers)
        {
            var states = new List<AnimatorState>();
            foreach (var layer in layers)
            {
                var children = layer.stateMachine != null ? layer.stateMachine.states : null;
                if (children == null || children.Length == 0)
                {
                    Fail($"[{name}] {layer.name} has no states");
                    continue;
                }
                foreach (var child in children)
                {
                    if (child.state == null)
                    {
                        Fail($"[{name}] {layer.name} has a missing state");
                        continue;
                    }
                    if (child.state.motion == null)
                    {
                        Fail($"[{name}] {layer.name} > {child.state.name} has no motion");
                    }
                    states.Add(child.state);
                }
            }
            return states;
        }

        private static void CheckFx(string name, AnimatorController fx, GameObject avatar)
        {
            var ours = fx.layers.Where(l => l.name.StartsWith("ASTAROT Badges")).ToArray();
            Check(ours.Length == 7, $"[{name}] FX has the seven ASTAROT Badges layers ({ours.Length})");
            Check(ours.All(l => l.defaultWeight > 0.99f), $"[{name}] the layers have weight 1");
            foreach (var (param, type) in new[]
            {
                (HicpacthBuilder.Translating, AnimatorControllerParameterType.Bool),
                (HicpacthBuilder.Speaking, AnimatorControllerParameterType.Bool),
                (HicpacthBuilder.VoiceChanger, AnimatorControllerParameterType.Bool),
                (HicpacthBuilder.Alive, AnimatorControllerParameterType.Int),
                (HicpacthBuilder.TTS, AnimatorControllerParameterType.Bool),
                (HicpacthBuilder.Show, AnimatorControllerParameterType.Bool),
                (HicpacthBuilder.Place, AnimatorControllerParameterType.Int),
            })
            {
                Check(fx.parameters.Any(p => p.name == param && p.type == type), $"[{name}] FX has the parameter {param} ({type}), not renamed");
            }
            var missing = new List<string>();
            var states = CheckLayerStates(name, ours);
            foreach (var state in states)
            {
                if (!(state.motion is AnimationClip clip))
                {
                    continue;
                }
                foreach (var binding in AnimationUtility.GetCurveBindings(clip))
                {
                    if (AnimationUtility.GetAnimatedObject(avatar, binding) == null)
                    {
                        missing.Add($"{clip.name}: {binding.path} {binding.propertyName}");
                    }
                }
            }
            Check(missing.Count == 0, $"[{name}] every animated path and property exists on the built avatar" + (missing.Count > 0 ? ": " + string.Join("; ", missing) : ""));
            var writeDefaults = states.Select(s => s.writeDefaultValues).Distinct().ToArray();
            Note($"[{name}] write defaults of the merged states: {string.Join(", ", writeDefaults)}");
        }

        // ---- What the FX layers do ----

        private static void CheckAnimator(GameObject built)
        {
            var descriptor = built.GetComponent<VRCAvatarDescriptor>();
            var fx = FindFx(descriptor);
            if (fx == null)
            {
                Note($"[{built.name}] skipping animator checks because the FX controller is missing");
                return;
            }
            var animator = built.GetComponent<Animator>();
            if (animator == null)
            {
                Fail($"[{built.name}] FX: the avatar has no Animator");
                return;
            }
            Transform FindBadge(string path)
            {
                var target = built.transform.Find("ASTAROT Avatar Link/" + path);
                if (target == null)
                {
                    Fail($"[{built.name}] FX: missing ASTAROT Avatar Link/{path}");
                }
                return target;
            }

            var badges = FindBadge(HicpacthBuilder.BadgesPath);
            if (badges == null)
            {
                return;
            }
            var combined = badges.GetComponent<SkinnedMeshRenderer>();
            float Scale(string path)
            {
                if (combined == null)
                {
                    var obj = FindBadge(path);
                    return obj != null && obj.gameObject.activeSelf ? obj.localScale.x : 0;
                }
                var index = combined.sharedMesh.GetBlendShapeIndex(Path.GetFileName(path));
                return combined.GetBlendShapeWeight(index) * 1.14f / 100f;
            }
            bool Translating() => Scale(HicpacthBuilder.TranslatingPath) > 0;
            bool Speaking() => Scale(HicpacthBuilder.SpeakingPath) > 0;
            bool VoiceChanger() => Scale(HicpacthBuilder.VoiceChangerPath) > 0;
            bool Tts() => Scale(HicpacthBuilder.TTSPath) > 0;
            animator.runtimeAnimatorController = fx;
            animator.Rebind();
            var constraint = badges.GetComponent<VRCParentConstraint>();

            void Step(float seconds = 0.1f)
            {
                for (var t = 0f; t < seconds; t += 0.05f)
                {
                    animator.Update(0.05f);
                }
            }
            string State() => $"show={badges.gameObject.activeSelf} translating={Translating()} speaking={Speaking()} voiceChanger={VoiceChanger()} tts={Tts()}";

            // VRChat sets each parameter to its expression parameter's default as the avatar loads.
            animator.SetBool(HicpacthBuilder.Show, true);
            animator.SetInteger(HicpacthBuilder.Place, 0);
            Step();
            Check(badges.gameObject.activeSelf && !Translating() && !Speaking() && !VoiceChanger(),
                "FX: at first the row is shown and no badge is on (" + State() + ")");

            var renderers = badges.GetComponentsInChildren<Renderer>(true);
            bool RenderersEnabled(bool live) => renderers.Length == (combined == null ? 4 : 1) && renderers.All(r => r.enabled == live);
            animator.SetBool(HicpacthBuilder.TTS, true);
            Step();
            Check(RenderersEnabled(false), "FX: no badges before the first heartbeat");
            animator.SetInteger(HicpacthBuilder.Alive, 17);
            Step(0.3f);
            Check(RenderersEnabled(true) && Tts() && badges.gameObject.activeInHierarchy && !Speaking(), "FX: TTS alone on first heartbeat");
            animator.SetBool(HicpacthBuilder.TTS, false);
            animator.SetBool(HicpacthBuilder.Translating, true);
            Step();
            Check(Translating() && !Speaking() && !VoiceChanger(), "FX: Translating on shows only the translating badge (" + State() + ")");

            animator.SetBool(HicpacthBuilder.Speaking, true);
            Step(0.45f);
            Check(Speaking() && Scale(HicpacthBuilder.SpeakingPath) > 1.05f, $"FX: Speaking on shows the speaking badge and it pulses (scale {Scale(HicpacthBuilder.SpeakingPath):F3})");

            animator.SetBool(HicpacthBuilder.VoiceChanger, true);
            Step();
            Check(VoiceChanger(), "FX: RVC on shows the voice changer badge (" + State() + ")");

            Check(!Tts(), "FX: Speaking does not turn on TTS");
            animator.SetBool(HicpacthBuilder.TTS, true);
            Step(6f);
            animator.SetInteger(HicpacthBuilder.Alive, 255);
            Step(9.5f);
            Check(RenderersEnabled(true) && renderers.All(r => r.gameObject.activeInHierarchy), "FX: changed heartbeat extends all four badges");
            animator.SetInteger(HicpacthBuilder.Alive, 255);
            Step(1f);
            Check(RenderersEnabled(false), "FX: repeated value times out after ten seconds");
            animator.SetInteger(HicpacthBuilder.Alive, 0);
            Step(0.3f);
            Check(RenderersEnabled(true) && renderers.All(r => r.gameObject.activeInHierarchy), "FX: wrap to zero restores all four badges");
            animator.SetBool(HicpacthBuilder.TTS, false);
            animator.SetBool(HicpacthBuilder.Speaking, false);
            Step();
            Check(!Speaking() && (combined != null || Mathf.Approximately(FindBadge(HicpacthBuilder.SpeakingPath).localScale.x, 1f)) && Translating() && VoiceChanger(),
                "FX: Speaking off hides only the speaking badge and resets its scale (" + State() + ")");

            animator.SetBool(HicpacthBuilder.Show, false);
            Step(11f);
            Check(RenderersEnabled(false), "FX: heartbeat expires while hidden");
            animator.SetInteger(HicpacthBuilder.Alive, 42);
            Step(0.3f);
            Check(RenderersEnabled(true) && !badges.gameObject.activeSelf, "FX: heartbeat recovery respects Show off");
            Step();
            Check(!badges.gameObject.activeSelf, "FX: Show badges off hides the row (" + State() + ")");
            animator.SetBool(HicpacthBuilder.Show, true);
            Step();
            Check(badges.gameObject.activeSelf && Translating(), "FX: Show badges on shows the row again with its badges (" + State() + ")");

            animator.SetBool(HicpacthBuilder.TTS, true);
            if (constraint == null || constraint.Sources.Count != 3)
            {
                Fail($"[{built.name}] FX: cannot check badge position without three constraint sources");
            }
            else
            {
                for (var i = HicpacthBuilder.PlaceNames.Length - 1; i >= 0; i--)
                {
                    animator.SetInteger(HicpacthBuilder.Place, i);
                    Step();
                    var weights = Enumerable.Range(0, 3).Select(j => constraint.Sources[j].Weight).ToArray();
                    Check(Tts() && badges.gameObject.activeInHierarchy && RenderersEnabled(true) && Enumerable.Range(0, 3).All(j => Mathf.Approximately(weights[j], i == j ? 1f : 0f)),
                        $"FX: Place {i} ({HicpacthBuilder.PlaceNames[i]}) sets the constraint's weights to {string.Join(", ", weights.Select(w => w.ToString("F0")))}");
                }
            }

            var heartbeat = System.Array.FindIndex(fx.layers, l => l.name == "ASTAROT Badges: Heartbeat");
            var missed = new List<int>();
            for (var value = 0; value <= byte.MaxValue; value++)
            {
                animator.SetInteger(HicpacthBuilder.Alive, value);
                Step(0.3f);
                if (heartbeat < 0 || animator.GetCurrentAnimatorStateInfo(heartbeat).shortNameHash != Animator.StringToHash($"Alive {value}") ||
                    !RenderersEnabled(true))
                {
                    missed.Add(value);
                }
            }
            Check(missed.Count == 0, "FX: all 256 heartbeat states reachable. Missed: " + string.Join(", ", missed));

            animator.SetBool(HicpacthBuilder.TTS, false);
            animator.SetBool(HicpacthBuilder.Translating, false);
            animator.SetBool(HicpacthBuilder.VoiceChanger, false);
            Step();
            Check(!Tts() && !Speaking() && !VoiceChanger() && !Translating(), "FX: all off hides every badge (" + State() + ")");
            animator.runtimeAnimatorController = null;
        }

        // ---- Pictures ----

        private static async Task RenderPictures(GameObject built, string prefix = "")
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                Note("no graphics device (-nographics): no pictures");
                return;
            }
            var badges = built.transform.Find("ASTAROT Avatar Link/" + HicpacthBuilder.BadgesPath);
            if (badges == null)
            {
                Fail($"[{built.name}] cannot render pictures without the badge row");
                return;
            }
            var anchors = FindAll(built.transform, HicpacthBuilder.AnchorNames);
            if (anchors.Any(anchor => anchor == null))
            {
                Note("skipping pictures because a badge anchor is missing");
                return;
            }
            badges.gameObject.SetActive(true);
            foreach (Transform badge in badges)
            {
                badge.gameObject.SetActive(true);
                if (badge.TryGetComponent<ParticleSystem>(out var system))
                {
                    system.Simulate(0.1f);
                    Check(system.particleCount == 1, $"{badge.name} emits one particle on activation");
                    system.Simulate(30f, withChildren: false, restart: false);
                    Check(system.particleCount == 1, $"{badge.name} stays visible after 30 seconds");
                }
            }
            var constraint = badges.GetComponent<VRCParentConstraint>();
            if (constraint != null)
            {
                constraint.IsActive = false;
            }

            var light = new GameObject("Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(40f, 150f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.5f);

            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.16f, 0.17f, 0.2f);
            camera.fieldOfView = 40f;
            camera.nearClipPlane = 0.02f;

            // Pixels close to one of the badges' colors (blue, orange, purple, teal), to tell that they show.
            var badgeColors = new[] { new Color32(0x2F, 0x6F, 0xED, 255), new Color32(0xE5, 0x65, 0x0B, 255), new Color32(0x8A, 0x44, 0xE0, 255), new Color32(0x00, 0x85, 0x71, 255) };
            (int count, float center) BadgePixels(Color32[] pixels, int which)
            {
                var target = badgeColors[which];
                var width = camera.targetTexture.width;
                var count = 0;
                var sum = 0f;
                for (var i = 0; i < pixels.Length; i++)
                {
                    var p = pixels[i];
                    if (Mathf.Abs(p.r - target.r) + Mathf.Abs(p.g - target.g) + Mathf.Abs(p.b - target.b) < 60)
                    {
                        count++;
                        sum += i % width;
                    }
                }
                return (count, sum / Mathf.Max(1, count));
            }

            void Shot(string file, int place, Vector3 eye, Vector3 target, bool fallback = false, bool expectBadges = true, int mask = 15)
            {
                file = prefix + file;
                badges.SetPositionAndRotation(anchors[place].position, anchors[place].rotation);
                var renderers = badges.GetComponentsInChildren<Renderer>(true);
                var previousActive = RenderTexture.active;
                var previousTarget = camera.targetTexture;
                Material[] originals = null;
                Material fallbackMaterial = null;
                RenderTexture rt = null;
                Texture2D image = null;
                try
                {
                    if (fallback)
                    {
                        var fallbackShader = Shader.Find("Unlit/Transparent");
                        if (fallbackShader == null)
                        {
                            Fail($"{file}: cannot find the Unlit/Transparent shader");
                            return;
                        }
                        if (renderers.Length == 0 || renderers[0].sharedMaterial == null)
                        {
                            Fail($"{file}: cannot read the first badge material for the fallback texture");
                            return;
                        }
                        originals = renderers.Select(r => r.sharedMaterial).ToArray();
                        fallbackMaterial = new Material(fallbackShader);
                        fallbackMaterial.mainTexture = originals[0].mainTexture;
                        foreach (var r in renderers)
                        {
                            r.sharedMaterial = fallbackMaterial;
                        }
                    }
                    camera.transform.position = eye;
                    camera.transform.LookAt(target);
                    rt = new RenderTexture(960, 720, 24, RenderTextureFormat.ARGB32);
                    rt.antiAliasing = 4;
                    camera.targetTexture = rt;
                    camera.Render();
                    RenderTexture.active = rt;
                    image = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                    image.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                    image.Apply();
                    File.WriteAllBytes(Path.Combine(_outDir, file), image.EncodeToPNG());
                    var pixels = image.GetPixels32();
                    var stats = Enumerable.Range(0, badgeColors.Length).Select(i => BadgePixels(pixels, i)).ToArray();
                    var counts = stats.Select(s => s.count).ToArray();
                    if (mask != 15)
                    {
                        Check(Enumerable.Range(0, 4).All(i => (mask & (1 << i)) != 0 ? counts[i] > 150 : counts[i] == 0),
                            $"{file}: expected mask {mask}, pixels {string.Join(", ", counts)}");
                    }
                    else if (expectBadges)
                    {
                        Check(Enumerable.Range(1, stats.Length - 1).All(i => stats[i - 1].center < stats[i].center),
                            $"{file}: translating, speaking, voice changer and TTS appear in order from left to right");
                        Check(counts.All(n => n > 150), $"{file}: all four badges show (pixels of each color: {string.Join(", ", counts)})");
                    }
                    else
                    {
                        Note($"{file}: pixels of each badge color: {string.Join(", ", counts)}");
                    }
                }
                finally
                {
                    RenderTexture.active = previousActive;
                    camera.targetTexture = previousTarget;
                    if (originals != null)
                    {
                        for (var i = 0; i < renderers.Length; i++)
                        {
                            renderers[i].sharedMaterial = originals[i];
                        }
                    }
                    if (fallbackMaterial != null)
                    {
                        Object.DestroyImmediate(fallbackMaterial);
                    }
                    if (image != null)
                    {
                        Object.DestroyImmediate(image);
                    }
                    if (rt != null)
                    {
                        Object.DestroyImmediate(rt);
                    }
                }
            }

            if (badges.TryGetComponent<SkinnedMeshRenderer>(out var combined))
            {
                Check(combined.sharedMesh.blendShapeCount == 4 && combined.sharedMesh.triangles.Length == 24 &&
                    combined.sharedMaterials.Length == 1 && badges.GetComponentsInChildren<Renderer>(true).Length == 1 &&
                    combined.sharedMaterial.mainTexture.width == 512, "one slot, four quads and the original 512 atlas");
                var animator = built.GetComponent<Animator>();
                animator.avatar = null;
                // An edit-mode camera does not keep an offscreen renderer updated between shots.
                combined.updateWhenOffscreen = true;
                animator.runtimeAnimatorController = FindFx(built.GetComponent<VRCAvatarDescriptor>());
                animator.Rebind();
                animator.SetBool(HicpacthBuilder.Show, true);
                animator.SetInteger(HicpacthBuilder.Alive, 1);
                var names = new[] { HicpacthBuilder.Translating, HicpacthBuilder.Speaking, HicpacthBuilder.VoiceChanger, HicpacthBuilder.TTS };
                async Task Advance(float seconds)
                {
                    for (int i = 0; i < Mathf.RoundToInt(seconds / 0.05f); i++) animator.Update(0.05f);
                    // Camera.Render does not update skinning. Let the editor process the
                    // changed blend shapes before sampling the actual renderer.
                    EditorApplication.QueuePlayerLoopUpdate();
                    await Task.Yield();
                    await Task.Yield();
                }

                for (int mask = 0; mask < 16; mask++)
                {
                    for (int i = 0; i < names.Length; i++) animator.SetBool(names[i], (mask & (1 << i)) != 0);
                    await Advance(0.3f);
                    foreach (var fallback in new[] { false, true })
                    {
                        Shot($"mask-{mask}-{fallback}.png", 0, new Vector3(0, 1.49f, 1f), anchors[0].position, fallback, mask: mask);
                    }
                }
                var front = anchors[0].position + Vector3.forward;
                animator.SetBool(HicpacthBuilder.Show, false);
                await Advance(0.15f);
                Shot("fallback-hidden.png", 0, front, anchors[0].position, true, mask: 0);
                animator.SetBool(HicpacthBuilder.Show, true);
                await Advance(11f);
                Shot("fallback-timeout.png", 0, front, anchors[0].position, true, mask: 0);
                animator.SetInteger(HicpacthBuilder.Alive, 2);
                await Advance(0.3f);
                Shot("fallback-recovered.png", 0, front, anchors[0].position, true);
            }
            Shot("01-head-front.png", 0, new Vector3(0.3f, 1.4f, 1.9f), new Vector3(0f, 1.25f, 0f));
            Shot("02-head-side.png", 0, new Vector3(1.9f, 1.45f, 0.3f), new Vector3(0f, 1.3f, 0f));
            Shot("03-head-behind.png", 0, new Vector3(-0.4f, 1.5f, -1.8f), new Vector3(0f, 1.3f, 0f));
            Shot("04-chest-front.png", 1, new Vector3(0.25f, 1.2f, 1.5f), new Vector3(0f, 1.05f, 0f));
            Shot("05-wrist-own-view.png", 2, new Vector3(-0.15f, 1.5f, 0.35f), anchors[2].position);
            Shot("06-head-front-fallback.png", 0, new Vector3(0.3f, 1.4f, 1.9f), new Vector3(0f, 1.25f, 0f), fallback: true);
            Shot("08-chest-fallback.png", 1, anchors[1].position + Vector3.forward, anchors[1].position, fallback: true);
            Shot("09-wrist-fallback.png", 2, anchors[2].position + Vector3.forward, anchors[2].position, fallback: true);
            Shot("07-head-side-fallback.png", 0, new Vector3(1.9f, 1.45f, 0.3f), new Vector3(0f, 1.3f, 0f), fallback: true, expectBadges: false);
            Object.DestroyImmediate(camera.gameObject);
            Object.DestroyImmediate(light.gameObject);
            Check(File.Exists(Path.Combine(_outDir, prefix + "01-head-front.png")), "the pictures were rendered");
        }
    }
}
