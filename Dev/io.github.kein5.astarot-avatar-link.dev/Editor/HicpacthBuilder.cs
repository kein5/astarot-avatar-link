using System.Collections.Generic;
using System.Linq;
using nadena.dev.modular_avatar.core;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using VRC.Dynamics;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;
using VRC.SDK3.Dynamics.Constraint.Components;

namespace Hicpacth.Dev
{
    /// <summary>
    /// Builds every asset of the ASTAROT Avatar Link package from code: the textures' import
    /// settings, the material, the badges' meshes, the animations, the FX controller and the
    /// prefab. Run it again after changing anything here; it keeps the assets' GUIDs.
    ///
    /// Batch: Unity -batchmode -projectPath &lt;dev project&gt; -executeMethod Hicpacth.Dev.HicpacthBuilder.BuildFromCommandLine
    /// (without -quit: it exits by itself, with 1 on error).
    /// </summary>
    public static class HicpacthBuilder
    {
        public const string PackageRoot = "Packages/io.github.kein5.astarot-avatar-link";
        public const string RuntimeRoot = PackageRoot + "/Runtime";
        public const string PrefabPath = RuntimeRoot + "/ASTAROT Avatar Link.prefab";
        public const string ControllerPath = RuntimeRoot + "/Animations/ASTAROT Avatar Link FX.controller";
        public const string MaterialPath = RuntimeRoot + "/Materials/Badge.mat";
        public const string ShaderPath = RuntimeRoot + "/Shaders/Badge.shader";
        public const string TexturesRoot = RuntimeRoot + "/Textures";

        // The parameters ASTAROT sends (kein5/astarot#1455, its default names).
        public const string Speaking = "ASTAROT/Speaking";
        public const string Translating = "ASTAROT/Translating";
        public const string VoiceChanger = "ASTAROT/RVC";
        public const string Alive = "ASTAROT/Alive";
        public const string TTS = "ASTAROT/TTS";
        public const string Phrase = "ASTAROT/Phrase";
        // The prefab's own parameters, set from the avatar's menu.
        public const string Show = "ASTAROT/Badges/Show";
        public const string Place = "ASTAROT/Badges/Place";

        // Objects below the prefab's root, as the animations name them.
        public const string BadgesPath = "Badges";
        public const string TranslatingPath = "Badges/Translating";
        public const string SpeakingPath = "Badges/Speaking";
        public const string TTSPath = "Badges/TTS";
        public const string VoiceChangerPath = "Badges/Voice changer";

        /// <summary>A badge's diameter and the distance between two badges, at the reference size.</summary>
        public const float BadgeSize = 0.085f;
        public const float BadgeSpacing = 0.095f;

        /// <summary>The places of the row, in the order of the Place parameter's values.</summary>
        public static readonly string[] PlaceNames = { "Above head", "Chest", "Left wrist" };

        /// <summary>
        /// The anchors' names. They differ from the places' so that they do not read as the
        /// avatar's own bones (an avatar often has a bone named "Chest") once they sit on them.
        /// </summary>
        public static readonly string[] AnchorNames = { "Above head anchor", "Chest anchor", "Left wrist anchor" };

        private struct BadgeSpec
        {
            public string Name;
            public string MeshName;
            public float Offset;
            public Rect Cell;
        }

        private static readonly BadgeSpec[] Badges =
        {
            new BadgeSpec { Name = "Translating", MeshName = "Badge-Translating", Offset = -1.5f * BadgeSpacing, Cell = new Rect(0f, 0.5f, 0.5f, 0.5f) },
            new BadgeSpec { Name = "Speaking", MeshName = "Badge-Speaking", Offset = -0.5f * BadgeSpacing, Cell = new Rect(0.5f, 0.5f, 0.5f, 0.5f) },
            new BadgeSpec { Name = "Voice changer", MeshName = "Badge-VoiceChanger", Offset = 0.5f * BadgeSpacing, Cell = new Rect(0f, 0f, 0.5f, 0.5f) },
            new BadgeSpec { Name = "TTS", MeshName = "Badge-TTS", Offset = 1.5f * BadgeSpacing, Cell = new Rect(0.5f, 0f, 0.5f, 0.5f) },
        };

        public static void BuildFromCommandLine()
        {
            try
            {
                Build();
                EditorApplication.Exit(0);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        [MenuItem("Tools/ASTAROT Avatar Link (development)/Build the assets")]
        public static void Build()
        {
            AssetDatabase.Refresh();
            EnsureFolder(RuntimeRoot, "Materials");
            EnsureFolder(RuntimeRoot, "Meshes");
            EnsureFolder(RuntimeRoot, "Animations");

            ConfigureTexture(TexturesRoot + "/BadgeAtlas.png", 512, mipmaps: true);
            foreach (var icon in new[] { "Menu-astarot", "Menu-show", "Menu-place", "Menu-place-head", "Menu-place-chest", "Menu-place-wrist" })
            {
                ConfigureTexture($"{TexturesRoot}/{icon}.png", 256, mipmaps: false);
            }

            var material = BuildMaterial();
            var meshes = Badges.ToDictionary(spec => spec.Name, BuildMesh);

            var root = new GameObject("ASTAROT Avatar Link");
            try
            {
                BuildHierarchy(root, material, meshes);
                var controller = BuildController(root);
                root.GetComponent<ModularAvatarMergeAnimator>().animator = controller;
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out var saved);
                if (!saved)
                {
                    throw new System.InvalidOperationException("The prefab was not saved: " + PrefabPath);
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Hicpacth] Built the assets of " + PackageRoot);
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }

        private static void ConfigureTexture(string path, int maxSize, bool mipmaps)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                throw new System.InvalidOperationException("Missing texture: " + path);
            }
            importer.textureType = TextureImporterType.Default;
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = mipmaps;
            importer.streamingMipmaps = mipmaps;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = mipmaps ? FilterMode.Trilinear : FilterMode.Bilinear;
            importer.anisoLevel = mipmaps ? 2 : 1;
            importer.maxTextureSize = maxSize;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.SaveAndReimport();
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(path) == null)
            {
                throw new System.InvalidOperationException("Could not load texture after reimport: " + path);
            }
        }

        private static T SaveAsset<T>(T asset, string path) where T : Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(asset, path);
                return asset;
            }
            EditorUtility.CopySerialized(asset, existing);
            existing.name = System.IO.Path.GetFileNameWithoutExtension(path);
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(asset);
            return existing;
        }

        private static Material BuildMaterial()
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (shader == null)
            {
                throw new System.InvalidOperationException("Missing shader: " + ShaderPath);
            }
            var material = new Material(shader)
            {
                name = "Badge",
                enableInstancing = false,
            };
            material.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(TexturesRoot + "/BadgeAtlas.png"));
            material.SetFloat("_Billboard", 1f);
            return SaveAsset(material, MaterialPath);
        }

        /// <summary>
        /// A badge's quad. Its vertices hold its place in the row (the object sits at the row's
        /// center), and its bounds are wide enough for the quad turned to any side by the shader.
        /// The quad faces the avatar's front (+Z) as seen by someone standing in front of it, so
        /// object X is mirrored: that person's left is +X. The shader turns X back when it faces
        /// the quad to the viewer, and VRChat's fallback draws it as it is.
        /// </summary>
        private static Mesh BuildMesh(BadgeSpec spec)
        {
            var h = BadgeSize / 2f;
            var x = spec.Offset;
            var c = spec.Cell;
            // As the viewer sees it: left to right, bottom to top.
            Vector3 Seen(float right, float up) => new Vector3(-right, up, 0f);
            var mesh = new Mesh { name = spec.MeshName };
            mesh.vertices = new[]
            {
                Seen(x - h, -h), Seen(x + h, -h),
                Seen(x - h, h), Seen(x + h, h),
            };
            mesh.uv = new[]
            {
                new Vector2(c.xMin, c.yMin), new Vector2(c.xMax, c.yMin),
                new Vector2(c.xMin, c.yMax), new Vector2(c.xMax, c.yMax),
            };
            mesh.normals = Enumerable.Repeat(Vector3.forward, 4).ToArray();
            // Clockwise as the viewer in front sees it, so that the front face is toward them.
            mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 0.5f);
            return SaveAsset(mesh, $"{RuntimeRoot}/Meshes/{spec.MeshName}.asset");
        }

        private static GameObject Child(GameObject parent, string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent.transform, false);
            return child;
        }

        private static Texture2D Icon(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesRoot}/{name}.png");

        private static ParameterConfig Parameter(string name, ParameterSyncType type, bool saved, float defaultValue, bool localOnly = false)
        {
            return new ParameterConfig
            {
                nameOrPrefix = name,
                remapTo = "",
                internalParameter = false,
                isPrefix = false,
                syncType = type,
                localOnly = localOnly,
                defaultValue = defaultValue,
                saved = saved,
                hasExplicitDefaultValue = true,
            };
        }

        private static ModularAvatarMenuItem MenuItem(GameObject owner, VRCExpressionsMenu.Control.ControlType type, string parameter, float value, Texture2D icon)
        {
            var item = owner.AddComponent<ModularAvatarMenuItem>();
            item.Control = new VRCExpressionsMenu.Control
            {
                name = owner.name,
                type = type,
                icon = icon,
                parameter = new VRCExpressionsMenu.Control.Parameter { name = parameter ?? "" },
                value = value,
                subParameters = new VRCExpressionsMenu.Control.Parameter[0],
                labels = new VRCExpressionsMenu.Control.Label[0],
            };
            item.MenuSource = SubmenuSource.Children;
            item.isSynced = true;
            item.isSaved = true;
            item.isDefault = false;
            item.automaticValue = false;
            return item;
        }

        private static void BuildHierarchy(GameObject root, Material material, IReadOnlyDictionary<string, Mesh> meshes)
        {
            var marker = root.AddComponent<HicpacthBadges>();

            var parameters = root.AddComponent<ModularAvatarParameters>();
            parameters.parameters = new List<ParameterConfig>
            {
                // From ASTAROT: synced so that the people around see the badges, not saved, off at first.
                Parameter(Translating, ParameterSyncType.Bool, saved: false, defaultValue: 0f),
                Parameter(Speaking, ParameterSyncType.Bool, saved: false, defaultValue: 0f),
                Parameter(VoiceChanger, ParameterSyncType.Bool, saved: false, defaultValue: 0f),
                Parameter(Alive, ParameterSyncType.Int, saved: false, defaultValue: 0f),
                Parameter(TTS, ParameterSyncType.Bool, saved: false, defaultValue: 0f),
                Parameter(Phrase, ParameterSyncType.Int, saved: false, defaultValue: 0f, localOnly: true),
                // From the menu: synced and saved, the badges shown above the head at first.
                Parameter(Show, ParameterSyncType.Bool, saved: true, defaultValue: 1f),
                Parameter(Place, ParameterSyncType.Int, saved: true, defaultValue: 0f),
            };

            var merge = root.AddComponent<ModularAvatarMergeAnimator>();
            merge.layerType = VRCAvatarDescriptor.AnimLayerType.FX;
            merge.pathMode = MergeAnimatorPathMode.Relative;
            merge.matchAvatarWriteDefaults = true;
            merge.deleteAttachedAnimator = true;
            merge.layerPriority = 0;

            var menu = Child(root, "Menu");
            menu.AddComponent<ModularAvatarMenuInstaller>();
            var menuItem = MenuItem(menu, VRCExpressionsMenu.Control.ControlType.SubMenu, null, 0f, Icon("Menu-astarot"));
            menuItem.label = "ASTAROT";
            menuItem.Control.name = "ASTAROT";
            MenuItem(Child(menu, "Show badges"), VRCExpressionsMenu.Control.ControlType.Toggle, Show, 1f, Icon("Menu-show"));
            var position = Child(menu, "Badge position");
            MenuItem(position, VRCExpressionsMenu.Control.ControlType.SubMenu, null, 0f, Icon("Menu-place"));
            var placeIcons = new[] { "Menu-place-head", "Menu-place-chest", "Menu-place-wrist" };
            for (var i = 0; i < PlaceNames.Length; i++)
            {
                MenuItem(Child(position, PlaceNames[i]), VRCExpressionsMenu.Control.ControlType.Toggle, Place, i, Icon(placeIcons[i]));
            }

            var phrases = Child(menu, "Phrases");
            MenuItem(phrases, VRCExpressionsMenu.Control.ControlType.SubMenu, null, 0f, null);
            for (var first = 1; first <= 32; first += 8)
            {
                var page = Child(phrases, $"Phrases {first}-{first + 7}");
                MenuItem(page, VRCExpressionsMenu.Control.ControlType.SubMenu, null, 0f, null);
                for (var number = first; number < first + 8; number++)
                {
                    // Button returns to zero on release so the same phrase can be sent again.
                    var button = MenuItem(Child(page, $"Phrase {number}"), VRCExpressionsMenu.Control.ControlType.Button, Phrase, number, null);
                    button.isSaved = false;
                    button.isSynced = false;
                }
            }

            // The anchors: where the row can be. The build fits them to the avatar (BadgePlacement)
            // and Modular Avatar moves them onto their bones, keeping their world pose. These
            // positions are for an avatar whose eyes are 1.25 m high, in a T pose.
            var anchors = Child(root, "Anchors");
            var head = Anchor(anchors, AnchorNames[0], HumanBodyBones.Head, new Vector3(0f, 1.49f, 0f));
            var chest = Anchor(anchors, AnchorNames[1], HumanBodyBones.Chest, new Vector3(0f, 1.05f, 0.17f));
            var wrist = Anchor(anchors, AnchorNames[2], HumanBodyBones.LeftLowerArm, new Vector3(-0.51f, 1.24f, 0f));

            // The row: it follows one anchor at a time (the Place parameter sets the weights).
            var badges = Child(root, "Badges");
            badges.transform.localPosition = head.localPosition;
            var constraint = badges.AddComponent<VRCParentConstraint>();
            constraint.Sources.Add(new VRCConstraintSource(head, 1f, Vector3.zero, Vector3.zero));
            constraint.Sources.Add(new VRCConstraintSource(chest, 0f, Vector3.zero, Vector3.zero));
            constraint.Sources.Add(new VRCConstraintSource(wrist, 0f, Vector3.zero, Vector3.zero));
            constraint.Locked = true;
            constraint.IsActive = true;
            constraint.GlobalWeight = 1f;
            constraint.SolveInLocalSpace = false;
            constraint.FreezeToWorld = false;

            foreach (var spec in Badges)
            {
                var badge = Child(badges, spec.Name);
                badge.AddComponent<MeshFilter>().sharedMesh = meshes[spec.Name];
                var renderer = badge.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                renderer.allowOcclusionWhenDynamic = false;
                badge.SetActive(false);
            }

            marker.anchorHead = head;
            marker.anchorChest = chest;
            marker.anchorWrist = wrist;
            marker.badges = badges.transform;
        }

        private static Transform Anchor(GameObject parent, string name, HumanBodyBones bone, Vector3 position)
        {
            var anchor = Child(parent, name);
            anchor.transform.localPosition = position;
            var proxy = anchor.AddComponent<ModularAvatarBoneProxy>();
            proxy.boneReference = bone;
            proxy.subPath = "";
            proxy.attachmentMode = BoneProxyAttachmentMode.AsChildKeepWorldPose;
            return anchor.transform;
        }

        // ---- Animations ----

        private const float Frame = 1f / 60f;

        private static EditorCurveBinding Active(string path) => EditorCurveBinding.FloatCurve(path, typeof(GameObject), "m_IsActive");

        private static AnimationClip Clip(string name, params (EditorCurveBinding binding, AnimationCurve curve)[] curves)
        {
            var clip = new AnimationClip { name = name, frameRate = 60f };
            foreach (var (binding, curve) in curves)
            {
                AnimationUtility.SetEditorCurve(clip, binding, curve);
            }
            return clip;
        }

        private static AnimationCurve Constant(float value) => AnimationCurve.Constant(0f, Frame, value);

        private static AnimationClip SaveClip(AnimationClip clip, bool loop = false)
        {
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            return SaveAsset(clip, $"{RuntimeRoot}/Animations/{clip.name}.anim");
        }

        /// <summary>The bindings of the row's constraint weights, one per source.</summary>
        public static EditorCurveBinding[] WeightBindings(GameObject root)
        {
            var badges = root.transform.Find(BadgesPath).gameObject;
            var all = AnimationUtility.GetAnimatableBindings(badges, root).Where(b => b.type == typeof(VRCParentConstraint)).ToArray();
            var weights = new EditorCurveBinding[PlaceNames.Length];
            for (var i = 0; i < weights.Length; i++)
            {
                var property = $"Sources.source{i}.Weight";
                weights[i] = all.FirstOrDefault(b => b.propertyName == property);
                if (weights[i].propertyName != property)
                {
                    throw new System.InvalidOperationException("The constraint has no animatable " + property +
                        ". Found: " + string.Join(", ", all.Select(b => b.propertyName)));
                }
            }
            return weights;
        }

        private static AnimatorController BuildController(GameObject root)
        {
            var weights = WeightBindings(root);

            var badgesHidden = SaveClip(Clip("Badges Hidden", (Active(BadgesPath), Constant(0f))));
            var badgesShown = SaveClip(Clip("Badges Shown", (Active(BadgesPath), Constant(1f))));
            var translatingOff = SaveClip(Clip("Translating Off", (Active(TranslatingPath), Constant(0f))));
            var translatingOn = SaveClip(Clip("Translating On", (Active(TranslatingPath), Constant(1f))));
            var voiceChangerOff = SaveClip(Clip("Voice Changer Off", (Active(VoiceChangerPath), Constant(0f))));
            var voiceChangerOn = SaveClip(Clip("Voice Changer On", (Active(VoiceChangerPath), Constant(1f))));

            var ttsOff = SaveClip(Clip("TTS Off", (Active(TTSPath), Constant(0f))));
            var ttsOn = SaveClip(Clip("TTS On", (Active(TTSPath), Constant(1f))));

            // Speaking pulses while it is on, so that it reads as "now"; the others hold still.
            var scale = new[] { "m_LocalScale.x", "m_LocalScale.y", "m_LocalScale.z" }
                .Select(p => EditorCurveBinding.FloatCurve(SpeakingPath, typeof(Transform), p)).ToArray();
            var pulse = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.45f, 1.14f), new Keyframe(0.9f, 1f));
            for (var i = 0; i < pulse.length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(pulse, i, AnimationUtility.TangentMode.ClampedAuto);
                AnimationUtility.SetKeyRightTangentMode(pulse, i, AnimationUtility.TangentMode.ClampedAuto);
            }
            var speakingOff = SaveClip(Clip("Speaking Off",
                (Active(SpeakingPath), Constant(0f)), (scale[0], Constant(1f)), (scale[1], Constant(1f)), (scale[2], Constant(1f))));
            var speakingOn = SaveClip(Clip("Speaking On",
                (Active(SpeakingPath), AnimationCurve.Constant(0f, 0.9f, 1f)), (scale[0], pulse), (scale[1], pulse), (scale[2], pulse)), loop: true);

            var placeClips = new AnimationClip[PlaceNames.Length];
            for (var i = 0; i < placeClips.Length; i++)
            {
                var curves = weights.Select((binding, j) => (binding, Constant(i == j ? 1f : 0f))).ToArray();
                placeClips[i] = SaveClip(Clip("Place " + PlaceNames[i], curves));
            }

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            }
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(ControllerPath))
            {
                if (sub != controller && !(sub is AnimationClip))
                {
                    Object.DestroyImmediate(sub, true);
                }
            }
            controller.layers = new AnimatorControllerLayer[0];
            controller.parameters = new AnimatorControllerParameter[0];

            controller.AddParameter(new AnimatorControllerParameter { name = Translating, type = AnimatorControllerParameterType.Bool, defaultBool = false });
            controller.AddParameter(new AnimatorControllerParameter { name = Speaking, type = AnimatorControllerParameterType.Bool, defaultBool = false });
            controller.AddParameter(new AnimatorControllerParameter { name = VoiceChanger, type = AnimatorControllerParameterType.Bool, defaultBool = false });
            controller.AddParameter(new AnimatorControllerParameter { name = Show, type = AnimatorControllerParameterType.Bool, defaultBool = true });
            controller.AddParameter(new AnimatorControllerParameter { name = Place, type = AnimatorControllerParameterType.Int, defaultInt = 0 });

            controller.AddParameter(Alive, AnimatorControllerParameterType.Int);
            controller.AddParameter(TTS, AnimatorControllerParameterType.Bool);

            HeartbeatLayer(controller);
            BoolLayer(controller, "ASTAROT Badges: TTS", TTS, ttsOff, ttsOn, startOn: false);
            BoolLayer(controller, "ASTAROT Badges: Show", Show, badgesHidden, badgesShown, startOn: true);
            BoolLayer(controller, "ASTAROT Badges: Translating", Translating, translatingOff, translatingOn, startOn: false);
            BoolLayer(controller, "ASTAROT Badges: Speaking", Speaking, speakingOff, speakingOn, startOn: false);
            BoolLayer(controller, "ASTAROT Badges: Voice changer", VoiceChanger, voiceChangerOff, voiceChangerOn, startOn: false);
            PlaceLayer(controller, placeClips);

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static AnimatorStateMachine StateMachine(AnimatorController controller, string name)
        {
            var machine = new AnimatorStateMachine
            {
                name = name,
                hideFlags = HideFlags.HideInHierarchy,
                entryPosition = new Vector3(0f, 0f),
                anyStatePosition = new Vector3(0f, 80f),
                exitPosition = new Vector3(0f, 160f),
            };
            AssetDatabase.AddObjectToAsset(machine, controller);
            return machine;
        }

        private static AnimatorState State(AnimatorStateMachine machine, string name, Motion motion, Vector3 position)
        {
            var state = machine.AddState(name, position);
            state.motion = motion;
            state.writeDefaultValues = false;
            return state;
        }

        private static void Instant(AnimatorStateTransition transition)
        {
            transition.hasExitTime = false;
            transition.exitTime = 0f;
            transition.hasFixedDuration = true;
            transition.duration = 0f;
            transition.offset = 0f;
            transition.interruptionSource = TransitionInterruptionSource.None;
            transition.canTransitionToSelf = false;
        }

        private static void BoolLayer(AnimatorController controller, string name, string parameter, Motion off, Motion on, bool startOn)
        {
            var machine = StateMachine(controller, name);
            var offState = State(machine, "Off", off, new Vector3(260f, 0f));
            var onState = State(machine, "On", on, new Vector3(260f, 120f));
            machine.defaultState = startOn ? onState : offState;

            var toOn = offState.AddTransition(onState);
            Instant(toOn);
            toOn.AddCondition(AnimatorConditionMode.If, 0f, parameter);
            var toOff = onState.AddTransition(offState);
            Instant(toOff);
            toOff.AddCondition(AnimatorConditionMode.IfNot, 0f, parameter);

            controller.AddLayer(new AnimatorControllerLayer { name = name, stateMachine = machine, defaultWeight = 1f });
        }

        private static void HeartbeatLayer(AnimatorController controller)
        {
            // Gate the renderers independently of Show and the four status objects.
            // A non-looping clip holds its last (hidden) key until the value changes.
            var timeout = AnimationCurve.Constant(0f, 10f, 1f);
            timeout.MoveKey(1, new Keyframe(10f, 0f));
            AnimationUtility.SetKeyRightTangentMode(timeout, 0, AnimationUtility.TangentMode.Constant);
            AnimationClip Gate(string clipName, AnimationCurve curve) => SaveClip(Clip(clipName,
                Badges.Select(b => (EditorCurveBinding.FloatCurve(BadgesPath + "/" + b.Name, typeof(MeshRenderer), "m_Enabled"), curve)).ToArray()));
            var waiting = Gate("Heartbeat Waiting", Constant(0f));
            var live = Gate("Heartbeat Live", timeout);

            const string name = "ASTAROT Badges: Heartbeat";
            var machine = StateMachine(controller, name);
            var initial = State(machine, "Waiting", waiting, new Vector3(260f, 0f));
            machine.defaultState = initial;
            var changed = State(machine, "Changed", live, new Vector3(260f, 100f));

            void OnChange(AnimatorState state, int previous)
            {
                var transition = state.AddTransition(changed);
                Instant(transition);
                transition.AddCondition(AnimatorConditionMode.NotEqual, previous, Alive);
            }

            // Animator conditions compare against constants. Remember the last synced byte
            // in the state itself so only one condition runs between beats, even remotely.
            OnChange(initial, 0);
            for (var value = 0; value <= byte.MaxValue; value++)
            {
                var state = State(machine, $"Alive {value}", live, new Vector3(520f + value % 16 * 230f, value / 16 * 80f));
                var select = changed.AddTransition(state);
                Instant(select);
                select.AddCondition(AnimatorConditionMode.Equals, value, Alive);
                OnChange(state, value);
            }
            controller.AddLayer(new AnimatorControllerLayer { name = name, stateMachine = machine, defaultWeight = 1f });
        }

        private static void PlaceLayer(AnimatorController controller, AnimationClip[] clips)
        {
            const string name = "ASTAROT Badges: Place";
            var machine = StateMachine(controller, name);
            AnimatorState first = null;
            for (var i = 0; i < clips.Length; i++)
            {
                var state = State(machine, PlaceNames[i], clips[i], new Vector3(260f, i * 100f));
                first ??= state;
                var transition = machine.AddAnyStateTransition(state);
                Instant(transition);
                transition.AddCondition(AnimatorConditionMode.Equals, i, Place);
            }
            machine.defaultState = first;
            controller.AddLayer(new AnimatorControllerLayer { name = name, stateMachine = machine, defaultWeight = 1f });
        }
    }
}
