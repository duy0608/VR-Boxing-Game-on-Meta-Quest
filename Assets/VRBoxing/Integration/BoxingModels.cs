using UnityEngine;
using VRBoxing.Duy;
using VRBoxing.Phung;

namespace VRBoxing.Integration
{
    [DefaultExecutionOrder(-350)]
    [DisallowMultipleComponent]
    public sealed class BoxingModels : MonoBehaviour
    {
        private const string ModelPath = "VRBoxingModels/";

        [SerializeField] private EnemyAI enemy;
        [SerializeField] private Transform anatomy;
        [SerializeField] private PlayerTracking tracking;

        private Material surface, joints, blue, red, cuff, playerSurface, enemySurface;
        private Material canvas, ropes, apron, rubber, walls, steel, lamp;
        private static readonly int Fighters = Shader.PropertyToID("_Fighters");

        private void LateUpdate()
        {
            if (canvas == null) return;
            Vector3 a = enemy.transform.position, b = tracking.head.position;
            canvas.SetVector(Fighters, new Vector4(a.x, a.z, b.x, b.z));
        }

        private readonly System.Collections.Generic.List<Mesh> opponentSkins = new System.Collections.Generic.List<Mesh>();

        // The supplied characters have open palms. Taper each hand into its
        // cuff in bind space, without cutting holes at the wrist or modifying the FBX.
        internal static void FitHands(Mesh mesh, Transform[] bones, Transform left, Transform right)
        {
            var weights = mesh.boneWeights;
            var vertices = mesh.vertices;
            var poses = mesh.bindposes;
            foreach (Transform hand in new[] { left, right })
            {
                int wrist = System.Array.IndexOf(bones, hand);
                if (wrist < 0 || wrist >= poses.Length) continue;
                Vector3 origin = poses[wrist].inverse.MultiplyPoint3x4(Vector3.zero);
                bool[] glove = System.Array.ConvertAll(bones, bone => bone != null && bone.IsChildOf(hand));
                for (int i = 0; i < weights.Length; i++)
                {
                    if (!glove[weights[i].boneIndex0]) continue;
                    vertices[i] = Vector3.Lerp(origin, vertices[i], .15f);
                    weights[i] = new BoneWeight { boneIndex0 = wrist, weight0 = 1f };
                }
            }
            mesh.vertices = vertices;
            mesh.boneWeights = weights;
        }

        private void Awake()
        {
            CompleteRing();
            var fighterModel = Resources.Load<GameObject>(ModelPath + "AImodel");
            bool customEnemy = fighterModel != null;
            if (!customEnemy) fighterModel = Resources.Load<GameObject>(ModelPath + "X Bot");
            var playerModel = Resources.Load<GameObject>(ModelPath + "player");
            var controller = Resources.Load<RuntimeAnimatorController>(ModelPath + "EnemyAnimator");
            var leftGlove = Resources.Load<GameObject>(ModelPath + "BoxingGloveLeft");
            var rightGlove = Resources.Load<GameObject>(ModelPath + "BoxingGloveRight");
            var shader = Resources.Load<Shader>(ModelPath + "BoxingModel");
            if (fighterModel == null || controller == null || leftGlove == null || rightGlove == null || shader == null)
            {
                Debug.LogError("BoxingModels could not load the fighter, animator, glove meshes or shader.", this);
                return;
            }

            surface = MakeMaterial(shader, "X Bot armor", new Color(.75f, .13f, .10f), .27f);
            joints = MakeMaterial(shader, "X Bot joints", new Color(.19f, .23f, .29f), .2f);
            red = MakeMaterial(shader, "Red leather", new Color(.62f, .055f, .055f), .25f);
            blue = MakeMaterial(shader, "Blue leather", new Color(.055f, .31f, .83f), .25f);
            cuff = MakeMaterial(shader, "Glove cuffs", new Color(.09f, .105f, .14f), .12f);
            if (customEnemy)
                enemySurface = MakeTexturedMaterial(shader, "Opponent skin", "Ch43_1001_Diffuse");
            if (playerModel != null)
                playerSurface = MakeTexturedMaterial(shader, "Player skin", "Ch38_1001_Diffuse");

            FinishGym(shader);
            SetupOpponent(fighterModel, controller, leftGlove, rightGlove);
            SetupPlayerGlove(tracking.leftPunch.glove, leftGlove);
            SetupPlayerGlove(tracking.rightPunch.glove, rightGlove);
            if (playerModel != null) SetupPlayerBody(playerModel, controller);
        }

        private void CompleteRing()
        {
            // Older Windows builds already have the three other rope sides baked into the scene.
            Transform arena = enemy.ringFloor != null ? enemy.ringFloor.parent : null;
            if (arena == null || arena.Find("Near rope") != null) return;
            Transform rope = arena.Find("Far rope");
            if (rope == null) return;
            for (int i = 0; i < 3; i++)
                CopyRingPiece(rope, arena, "Near rope", new Vector3(0f, .44f + .34f * i, -1.85f), rope.localScale);
            for (int side = -1; side <= 1; side += 2)
            {
                CopyRingPiece(rope, arena, "Canvas sideline", new Vector3(2.15f * side, -.002f, .5f),
                    new Vector3(.018f, .006f, 4.3f));
                CopyRingPiece(rope, arena, "Canvas endline", new Vector3(0f, -.002f, .5f + 2.15f * side),
                    new Vector3(4.3f, .006f, .018f));
            }
        }

        private static void CopyRingPiece(Transform template, Transform parent, string name, Vector3 position, Vector3 size)
        {
            Transform part = Instantiate(template, parent, false);
            part.name = name;
            part.localPosition = position;
            part.localScale = size;
        }

        private void FinishGym(Shader shader)
        {
            Transform arena = enemy.ringFloor.parent;
            // A compact, enclosed training gym provides fixed depth references
            // when turning in VR. The ring itself remains the locomotion boundary.
            canvas = MakeMaterial(shader, "Woven navy canvas", new Color(.20f, .29f, .40f), .025f);
            ropes = MakeMaterial(shader, "White rope", new Color(.82f, .85f, .87f), .12f);
            apron = MakeMaterial(shader, "Padded ring apron", new Color(.045f, .075f, .11f), .06f);
            rubber = MakeMaterial(shader, "Rubber gym floor", new Color(.105f, .12f, .14f), .02f);
            walls = MakeMaterial(shader, "Gym walls", new Color(.22f, .25f, .28f), .04f);
            steel = MakeMaterial(shader, "Steel frame", new Color(.115f, .14f, .17f), .25f);
            lamp = MakeMaterial(shader, "Light panels", new Color(.88f, .91f, .95f), .1f);
            walls.SetFloat("_Surface", 1f);
            canvas.SetFloat("_Surface", 2f);
            lamp.SetFloat("_Surface", 3f);
            foreach (Transform part in arena)
            {
                Renderer renderer = part.GetComponent<Renderer>();
                if (renderer == null) continue;
                if (part == enemy.ringFloor) renderer.sharedMaterial = canvas;
                else if (part.name.Contains("rope"))
                    renderer.sharedMaterial = part.localPosition.y > 1f ? red : part.localPosition.y < .6f ? blue : ropes;
                else if (part.name.Contains("line")) renderer.sharedMaterial = ropes;
                else if (part.name == "Corner") renderer.sharedMaterial = part.localPosition.z > .5f ? red : blue;
            }
            Transform gym = new GameObject("Training gym").transform;
            gym.SetParent(arena, false);
            void Piece(string name, Vector3 center, Vector3 size, Material material)
            {
                GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                piece.name = name;
                piece.transform.SetParent(gym, false);
                piece.transform.localPosition = center;
                piece.transform.localScale = size;
                piece.GetComponent<Renderer>().sharedMaterial = material;
                Collider collider = piece.GetComponent<Collider>();
                collider.enabled = false;
                Destroy(collider);
            }
            Piece("Ring platform", new Vector3(0f, -.5f, .5f), new Vector3(5f, .82f, 5f), apron);
            Piece("Gym floor", new Vector3(0f, -.99f, .5f), new Vector3(15f, .17f, 15f), rubber);
            Piece("Back wall", new Vector3(0f, 1.65f, 7.5f), new Vector3(15f, 5.3f, .2f), walls);
            Piece("Front wall", new Vector3(0f, 1.65f, -6.5f), new Vector3(15f, 5.3f, .2f), walls);
            Piece("West wall", new Vector3(-7.4f, 1.65f, .5f), new Vector3(.2f, 5.3f, 14f), walls);
            Piece("East wall", new Vector3(7.4f, 1.65f, .5f), new Vector3(.2f, 5.3f, 14f), walls);
            Piece("Ceiling", new Vector3(0f, 4.26f, .5f), new Vector3(15f, .14f, 14f), steel);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int row = -1; row <= 1; row++)
                {
                    if (side == -1) Piece("Roof beam", new Vector3(0f, 4.02f, .5f + row * 4f), new Vector3(14.8f, .24f, .15f), steel);
                    Piece("Ceiling light", new Vector3(side * 1.7f, 3.91f, .5f + row * 2f), new Vector3(1.9f, .07f, .38f), lamp);
                }
                for (int corner = -1; corner <= 1; corner += 2)
                    Piece("Corner cushion", new Vector3(side * 2.35f, .78f, .5f + corner * 2.35f),
                        new Vector3(.22f, 1.06f, .22f), corner > 0 ? red : blue);
            }
        }

        public void Configure(EnemyAI ai, Transform opponentAnatomy, PlayerTracking playerTracking)
        {
            enemy = ai;
            anatomy = opponentAnatomy;
            tracking = playerTracking;
        }

        private void SetupOpponent(GameObject prefab, RuntimeAnimatorController controller, GameObject left, GameObject right)
        {
            GameObject model = Instantiate(prefab, anatomy, false);
            model.name = prefab.name;
            model.transform.localScale = Vector3.one * .98f;
            Animator animator = model.GetComponent<Animator>();
            if (animator == null || animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman)
            {
                Debug.LogError(prefab.name + " must be imported with a valid Humanoid Avatar.", model);
                Destroy(model);
                return;
            }

            var renderers = model.GetComponentsInChildren<SkinnedMeshRenderer>();
            foreach (SkinnedMeshRenderer renderer in renderers)
                Paint(renderer, enemySurface != null ? enemySurface : surface, enemySurface != null ? enemySurface : joints, "joint");

            Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
            Quaternion neutralHead = Quaternion.Inverse(enemy.transform.rotation) * head.rotation;
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Rebind();
            animator.Update(0f);
            Transform leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            Transform rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            Transform leftFinger = animator.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
            Transform rightFinger = animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            if (leftHand == null || rightHand == null || leftFinger == null || rightFinger == null)
            {
                Debug.LogError(prefab.name + " needs the left and right hand and finger bones.", model);
                Destroy(model);
                return;
            }

            Transform leftModel = EquipOpponentGlove(left, leftHand, leftFinger, model.transform);
            Transform rightModel = EquipOpponentGlove(right, rightHand, rightFinger, model.transform);
            BoxCollider leftStrike = Glove.FitModel(leftModel);
            BoxCollider rightStrike = Glove.FitModel(rightModel);

            foreach (Transform part in anatomy)
            {
                if (part == model.transform) continue;
                foreach (Renderer renderer in part.GetComponentsInChildren<Renderer>()) renderer.enabled = false;
            }
            neutralHead = OpponentHitBoxes.Bind(anatomy, animator, renderers, neutralHead);
            foreach (var part in renderers)
            {
                if (part.sharedMesh == null || !part.sharedMesh.isReadable) continue;
                var copy = Instantiate(part.sharedMesh);
                FitHands(copy, part.bones, leftHand, rightHand);
                part.sharedMesh = copy;
                opponentSkins.Add(copy);
            }
            int hitLayer = enemy.GetComponentsInChildren<HitBox>()[0].gameObject.layer;
            Glove.FitGloveReceiver(leftStrike, enemy.aiFighter, hitLayer);
            Glove.FitGloveReceiver(rightStrike, enemy.aiFighter, hitLayer);
            model.AddComponent<OpponentPose>().Configure(animator, enemy, leftStrike, rightStrike, head, neutralHead);
            enemy.BindRig(leftStrike, rightStrike);
            enemy.animator = animator;
            enemy.aiFighter.animator = animator;
            enemy.aiFighter.knockoutTrigger = "Knockout";
            enemy.aiFighter.animateHitReactions = true;
        }

        private void SetupPlayerBody(GameObject prefab, RuntimeAnimatorController controller)
        {
            GameObject model = Instantiate(prefab, tracking.transform, false);
            model.name = "Player Avatar";
            model.transform.localScale = Vector3.one * .98f;
            Animator animator = model.GetComponent<Animator>();
            if (animator == null || animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman)
            {
                Debug.LogError("player.fbx needs a valid Humanoid Avatar.", model);
                Destroy(model);
                return;
            }
            var renderers = model.GetComponentsInChildren<SkinnedMeshRenderer>();
            foreach (var renderer in renderers) Paint(renderer, playerSurface, playerSurface, "hair");
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.Rebind();
            animator.Update(0f);
            var pose = model.AddComponent<PlayerBodyPose>();
            if (!pose.Configure(tracking, animator, renderers)) Destroy(model);
        }

        private Transform EquipOpponentGlove(GameObject prefab, Transform hand, Transform finger, Transform model)
        {
            Transform glove = AddGlove(prefab, hand, red);
            Vector3 forward = (finger.position - hand.position).normalized;
            Vector3 up = Vector3.ProjectOnPlane(model.up, forward);
            if (up.sqrMagnitude < .01f) up = Vector3.ProjectOnPlane(model.forward, forward);
            glove.SetPositionAndRotation(Vector3.Lerp(hand.position, finger.position, .75f),
                Quaternion.LookRotation(forward, up));
            glove.localScale = Vector3.one * (.93f / Mathf.Abs(hand.lossyScale.x));
            return glove;
        }

        private void SetupPlayerGlove(Glove glove, GameObject prefab)
        {
            // The parent sphere previously used scale .16. Preserve its world-space collision radius.
            float scale = Mathf.Abs(glove.transform.localScale.x);
            SphereCollider sphere = glove.GetComponent<SphereCollider>();
            sphere.radius *= scale;
            sphere.center *= scale;
            glove.transform.localScale = Vector3.one;
            if (glove.TryGetComponent(out MeshRenderer proxy)) proxy.enabled = false;
            if (glove.TryGetComponent(out MeshFilter proxyMesh)) proxyMesh.sharedMesh = null;
            glove.ModelHitShape = Glove.FitModel(AddGlove(prefab, glove.transform, blue));
            glove.ReceivingShape = Glove.FitGloveReceiver(glove.ModelHitShape, tracking.player, tracking.bodyHitBox.gameObject.layer);
        }

        private Transform AddGlove(GameObject prefab, Transform parent, Material leather)
        {
            GameObject glove = Instantiate(prefab, parent, false);
            glove.name = prefab.name;
            foreach (MeshRenderer renderer in glove.GetComponentsInChildren<MeshRenderer>())
                Paint(renderer, leather, cuff, "cuff");
            // Close the hollow underside of the scanned glove around the wrist.
            GameObject lining = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lining.name = "Wrist wrap";
            var collider = lining.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            lining.transform.SetParent(glove.transform, false);
            lining.transform.localScale = new Vector3(.116f, .11f, .135f);
            lining.transform.localPosition = new Vector3(0f, 0f, -.09f);
            lining.GetComponent<Renderer>().sharedMaterial = cuff;
            return glove.transform;
        }

        private static void Paint(Renderer renderer, Material primary, Material detail, string detailName)
        {
            Material[] slots = renderer.sharedMaterials;
            for (int i = 0; i < slots.Length; i++)
            {
                string name = slots[i] != null ? slots[i].name : renderer.name;
                slots[i] = name.IndexOf(detailName, System.StringComparison.OrdinalIgnoreCase) >= 0 ? detail : primary;
            }
            renderer.sharedMaterials = slots;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static Material MakeMaterial(Shader shader, string name, Color color, float sheen)
        {
            var material = new Material(shader) { name = name, color = color };
            material.SetFloat("_Sheen", sheen);
            return material;
        }

        private static Material MakeTexturedMaterial(Shader shader, string name, string texture)
        {
            var material = MakeMaterial(shader, name, Color.white, .10f);
            var diffuse = Resources.Load<Texture2D>(ModelPath + "FighterTextures/" + texture);
            material.SetTexture("_MainTex", diffuse);
            if (diffuse == null) Debug.LogWarning("Missing character texture: " + texture);
            else Debug.Log("Loaded character texture: " + texture + " (" + diffuse.width + "x" + diffuse.height + ")");
            return material;
        }

        private void OnDestroy()
        {
            foreach (Mesh mesh in opponentSkins) Destroy(mesh);
            Destroy(canvas);
            Destroy(ropes);
            Destroy(apron);
            Destroy(rubber);
            Destroy(walls);
            Destroy(steel);
            Destroy(lamp);
            Destroy(surface);
            Destroy(joints);
            Destroy(red);
            Destroy(blue);
            Destroy(cuff);
            Destroy(playerSurface);
            Destroy(enemySurface);
        }
    }
}
