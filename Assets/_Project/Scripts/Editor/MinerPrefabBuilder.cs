using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DigDeep.EditorTools
{
    /// <summary>
    /// SPUM 캐릭터로 도구별 광부 프리팹 4종을 만든다 (ToolPatternKind 순서: 곡괭이, 삽, 드릴, 다이너마이트).
    /// SPUM 스크립트는 떼어 내고(우리 코드는 SPUM 어셈블리를 참조하지 않는다) 뼈대·그림·애니메이션 클립만 쓴다.
    /// 방패·망토·원래 무기·머리카락은 숨기고, 손에는 도구(자루 + 등급 색을 칠할 날)를, 머리에는 광부 헬멧을 씌운다.
    /// </summary>
    public static class MinerPrefabBuilder
    {
        const string PrefabFolder = "Assets/_Project/Prefabs";
        const string AnimFolder = "Assets/_Project/Animation";
        const string Art = "Assets/_Project/Art/Miner/";
        const string Units = "Assets/SPUM/Resources/Addons/BasicPack/2_Prefab/Human/";
        const string Clips = "Assets/SPUM/Resources/Addons/";
        const string IdleClip = Clips + "Legacy/0_Unit/1_Animation/00_Idle/0_idle.anim";
        const string MoveClip = Clips + "Legacy/0_Unit/1_Animation/01_Move/0_move.anim";
        const string AxeClip = Clips + "Ver300/0_Unit/1_Animation/02_Attack/00_MeleeAttack/AxeAttack_1.anim";
        const string SwingClip = Clips + "Legacy/0_Unit/1_Animation/02_Attack/00_MeleeAttack/0_Attack_Normal.anim";

        public const string ToolHeadName = "ToolHead";
        const string PoseFolder = "Assets/_Project/ScriptableObjects";
        static readonly Vector3 BellyHold = new Vector3(-0.02f, -0.11f, 0f);   // P_Body 기준: 배꼽 앞 (드릴)
        const float UpperHandGap = 0.08f;   // 드릴 손잡이에서 두 손 사이 간격 (P_Body 기준)

        class Spec
        {
            public string id, unit, tool, attackClip;
            public float tilt;          // 도구를 손에 쥔 각도. SPUM 동작은 칼 기준이라 도구마다 기울여 맞춘다
            public float impactTime;    // 공격 클립에서 도구가 블록에 닿는 순간
            public bool continuous;     // 드릴: 휘두르지 않고 붙어서 계속 판다
            public bool sparks;         // 블록에 닿을 때 불꽃 (곡괭이: 암반에서)
            public bool holdInFront;    // 도구를 몸 앞으로 가져와 아래로 세워 두 손으로 쥔다
            public Vector3 holdAt = BellyHold;   // 쥐는 점 (P_Body 기준)
            public bool posed;          // 자세 에셋(MinerPose_{id})으로 두 손이 자루를 잡고 코드로 움직인다 (삽). 쥐는 점·기울기·허리·공격 경로·타격 시점은 에셋 값
            public float leanAngle;     // 허리를 앞으로 굽히는 각도 (자세 에셋이 없는 도구)
            public float toolScale = 1f; // 손에 든 도구 크기 배율
            public bool thrown;         // 다이너마이트: 휘두르다 손을 떠나 날아가 떨어지는 순간 터진다 (ToolThrow)
        }

        // ToolPatternKind 순서와 같아야 한다
        static readonly Spec[] Specs =
        {
            new Spec { id = "Pickaxe",  unit = "SPUM_20240911215638389", tool = "pickaxe",  attackClip = AxeClip,    tilt = 30f,  impactTime = 0.46f, sparks = true },
            new Spec { id = "Shovel",   unit = "SPUM_20240911215639493", tool = "shovel",   attackClip = IdleClip,   tilt = 0f,   impactTime = 0f, holdInFront = true, posed = true },
            new Spec { id = "Drill",    unit = "SPUM_20240911215639580", tool = "drill",    attackClip = IdleClip,   tilt = 110f, impactTime = 0f, continuous = true, holdInFront = true },
            new Spec { id = "Dynamite", unit = "SPUM_20240911215639748", tool = "dynamite", attackClip = SwingClip,  tilt = 0f,   impactTime = 0.25f, thrown = true, toolScale = 0.75f },
        };

        public static string PrefabPath(int kind) => $"{PrefabFolder}/Miner_{Specs[kind].id}.prefab";
        public static int Count => Specs.Length;

        [MenuItem("DIGDIGDEEP/Build Miner Prefabs")]
        public static GameObject[] BuildAll()
        {
            AssetDatabase.ImportAsset(Art, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            EnsureFolder(PrefabFolder);
            EnsureFolder(AnimFolder);
            var result = new GameObject[Specs.Length];
            for (int i = 0; i < Specs.Length; i++) result[i] = Build(i);
            return result;
        }

        /// 씬 빌더용: 프리팹이 없을 때만 만든다
        public static GameObject[] LoadOrBuildAll()
        {
            var list = new List<GameObject>();
            for (int i = 0; i < Specs.Length; i++)
            {
                var p = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(i));
                if (p == null) return BuildAll();
                list.Add(p);
            }
            return list.ToArray();
        }

        static GameObject Build(int kind)
        {
            Spec spec = Specs[kind];
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Units + spec.unit + ".prefab");
            if (source == null) throw new System.Exception("SPUM 캐릭터를 찾지 못했습니다: " + spec.unit);

            var go = (GameObject)PrefabUtility.InstantiatePrefab(source);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = "Miner_" + spec.id;
            go.transform.position = Vector3.zero;

            // SPUM 스크립트 제거 (Unity 기본 컴포넌트만 남긴다)
            foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true))
            {
                string ns = mb.GetType().Namespace ?? "";
                if (!ns.StartsWith("UnityEngine")) Object.DestroyImmediate(mb);
            }

            // SPUM 재질(옛 Sprites/Diffuse)은 URP에서 안 그려지므로 기본 스프라이트 재질로
            Material spriteMat = DefaultSpriteMaterial();
            foreach (var sr in go.GetComponentsInChildren<SpriteRenderer>(true)) sr.sharedMaterial = spriteMat;

            foreach (var name in new[] { "L_Shield", "R_Shield", "L_Weapon", "R_Weapon", "7_Hair", "12_Helmet2" }) ClearSprite(go, name);
            Find(go.transform, "P_Back").gameObject.SetActive(false);   // 망토
            Find(go.transform, "11_Helmet1").GetComponent<SpriteRenderer>().sprite = Sprite("helmet_mining");
            Dress(go);   // 도구가 달라도 같은 광부 작업복 (곡괭이 광부 SPUM 캐릭터의 옷)

            SpriteRenderer handle = Find(go.transform, "R_Weapon").GetComponent<SpriteRenderer>();
            handle.sprite = Sprite(spec.tool + "_handle");
            handle.transform.localRotation = Quaternion.Euler(0f, 0f, spec.tilt);
            handle.transform.localScale = Vector3.one * spec.toolScale;
            var headGo = new GameObject(ToolHeadName);
            headGo.transform.SetParent(handle.transform, false);
            var head = headGo.AddComponent<SpriteRenderer>();
            head.sprite = Sprite(spec.tool + "_head");
            head.sharedMaterial = spriteMat;
            head.sortingOrder = handle.sortingOrder + 1;

            AnimationClip attack = Clip(spec.attackClip);
            var animator = go.GetComponentInChildren<Animator>();
            animator.runtimeAnimatorController = BuildController(spec.id, attack);
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            var rig = go.AddComponent<MinerRig>();
            rig.kind = (ToolPatternKind)kind;
            rig.attackLength = attack.length;
            rig.impactTime = spec.impactTime;
            rig.continuous = spec.continuous;
            rig.sparks = spec.sparks;
            rig.toolHead = head;
            rig.toolHeadAlt = AssetDatabase.LoadAssetAtPath<Sprite>(Art + spec.tool + "_head_b.png");
            if (spec.holdInFront)
            {
                // 몸(P_Body)에 붙은 점이라 숨쉬기·허리 굽히기를 따라 같이 움직인다. SPUM은 왼쪽(-x)을 본다
                Transform body = Find(go.transform, "P_Body");
                var hold = new GameObject("HoldPoint").transform;
                hold.SetParent(body, false);
                hold.localPosition = spec.holdAt;
                Transform armR = Find(go.transform, "P_RArm"), armL = Find(go.transform, "P_LArm");
                rig.holdPoint = hold;
                rig.tool = handle.transform;
                rig.shoulderPads = new[] { Find(armR, "P_Shoulder"), Find(armL, "P_Shoulder") };
                rig.hands = new[] { Find(armR, "P_Weapon"), Find(armL, "P_Weapon") };
                rig.arms = new[] { armR, armL };
                if (spec.posed)
                {
                    // 삽: 앞쪽 손(왼손)이 자루 위쪽을, 뒷손(오른손)이 그 아래를 잡는다. 값은 자세 에셋에서 매 프레임 읽는다
                    MinerPose pose = LoadOrCreatePose(spec.id);
                    rig.pose = pose;
                    rig.backGripPoint = GripPoint(handle.transform, "BackGrip", pose.backGrip);
                    rig.frontGripPoint = GripPoint(handle.transform, "FrontGrip", pose.frontGrip);
                    rig.handTargets = new[] { rig.backGripPoint, rig.frontGripPoint };
                    rig.leanBody = body;
                    rig.attackLength = pose.attackLength;
                    rig.impactTime = pose.impactTime;
                    hold.localPosition = pose.holdOffset;
                }
                else
                {
                    // 드릴: 쥔 팔(오른팔)은 손잡이 아래쪽, 앞쪽 팔(왼팔)은 그 위를 잡는다
                    var upper = new GameObject("HoldUpper").transform;
                    upper.SetParent(hold, false);
                    upper.localPosition = new Vector3(0f, UpperHandGap, 0f);
                    rig.handTargets = new[] { hold, upper };
                    // 손 위치·팔 각도 미세 조정. 플레이 중 이 에셋을 인스펙터에서 고치면 바로 보이고 값이 남는다
                    rig.handTweak = LoadOrCreate<MinerHands>(PoseFolder + "/MinerHands_" + spec.id + ".asset");
                }
                // 몸 뒤(원래 순서)에 두면 다리 사이에 묻혀 보이므로 몸(0~2) 앞에 그린다. 앞쪽 팔(20~)보다는 뒤.
                // 삽은 길어서 얼굴 앞을 지나가므로 머리(5~7)보다도 뒤에 그린다
                bool longTool = spec.posed;
                handle.sortingOrder = longTool ? 3 : 15;
                head.sortingOrder = longTool ? 4 : 16;
                // 뒷팔도 몸 앞으로 꺼내 손이 보이게 한다
                BringArmForward(armR, handle, head);
            }
            if (spec.leanAngle != 0f)
            {
                rig.leanBody = Find(go.transform, "P_Body");
                rig.leanAngle = spec.leanAngle;
            }

            if (spec.thrown)
            {
                // 타격 순간 = 떨어지는 순간. 클립(0.42초)보다 길어지면 클립은 마지막 자세에 머문다
                var toss = go.AddComponent<ToolThrow>();
                toss.releaseTime = spec.impactTime * 0.8f;
                rig.impactTime = toss.releaseTime + toss.flightTime;
                rig.attackLength = Mathf.Max(attack.length, rig.impactTime + 0.1f);
            }

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabPath(kind));
            Object.DestroyImmediate(go);
            return prefab;
        }

        /// 자세 에셋은 없을 때만 기본값으로 만든다. 인스펙터에서 맞춘 값이 프리팹을 다시 만들어도 남게 하기 위해서다
        static MinerPose LoadOrCreatePose(string id)
        {
            string path = $"{PoseFolder}/MinerPose_{id}.asset";
            var pose = AssetDatabase.LoadAssetAtPath<MinerPose>(path);
            if (pose != null) return pose;
            EnsureFolder(PoseFolder);
            pose = ScriptableObject.CreateInstance<MinerPose>();
            AssetDatabase.CreateAsset(pose, path);
            AssetDatabase.SaveAssets();
            return pose;
        }

        static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
            EnsureFolder(PoseFolder);
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            AssetDatabase.SaveAssets();
            return a;
        }

        // 광부 작업복: 곡괭이 광부(SPUM_20240911215638389)가 입은 옷. 부위 이름 → (그림 파일, 그 안의 조각 이름)
        const string LegacySprites = "Assets/SPUM/Resources/Addons/Legacy/0_Unit/0_Sprite/";
        static readonly (string part, string file, string piece)[] Outfit =
        {
            ("ClothBody",      "2_Cloth/Cloth_3.png", "Body"),
            ("21_LCArm",       "2_Cloth/Cloth_3.png", "Left"),    // 소매
            ("-19_RCArm",      "2_Cloth/Cloth_3.png", "Right"),
            ("BodyArmor",      "5_Armor/Armor_2.png", "Body"),
            ("25_L_Shoulder",  "5_Armor/Armor_2.png", "Left"),    // 어깨 보호대
            ("-15_R_Shoulder", "5_Armor/Armor_2.png", "Right"),
            ("_2L_Cloth",      "3_Pant/Foot_2.png",   "Left"),    // 바지
            ("_11R_Cloth",     "3_Pant/Foot_2.png",   "Right"),
        };

        static void Dress(GameObject go)
        {
            foreach (var (part, file, piece) in Outfit)
            {
                Sprite sprite = null;
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(LegacySprites + file))
                    if (o is Sprite sp && sp.name == piece) sprite = sp;
                if (sprite == null) throw new System.Exception($"광부 옷 그림을 찾지 못했습니다: {file} / {piece}");
                var sr = Find(go.transform, part).GetComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.color = Color.white;
            }
        }

        static Transform GripPoint(Transform tool, string name, float along)
        {
            var t = new GameObject(name).transform;
            t.SetParent(tool, false);
            t.localPosition = new Vector3(0f, along, 0f);
            return t;
        }

        /// 뒤쪽 팔(몸 뒤에 그려짐)을 몸 앞으로 꺼낸다. 어깨 보호대는 몸 뒤에 그대로 둔다.
        /// -20 → 17, -19 → 18: 몸(0~7)과 드릴(15·16) 위, 앞쪽 팔(20~) 아래
        static void BringArmForward(Transform arm, SpriteRenderer handle, SpriteRenderer head)
        {
            Transform pad = Find(arm, "P_Shoulder");
            foreach (var sr in arm.GetComponentsInChildren<SpriteRenderer>(true))
                if (sr != handle && sr != head && !sr.transform.IsChildOf(pad) && sr.sortingOrder < 0)
                    sr.sortingOrder += 37;
        }

        /// Idle / Move / Attack 세 상태만 있는 컨트롤러. 전환은 MinerView가 Play로 직접 한다.
        static AnimatorController BuildController(string id, AnimationClip attack)
        {
            string path = $"{AnimFolder}/Miner_{id}.controller";
            AssetDatabase.DeleteAsset(path);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            var sm = ctrl.layers[0].stateMachine;
            var idle = sm.AddState("Idle"); idle.motion = Clip(IdleClip);
            var move = sm.AddState("Move"); move.motion = Clip(MoveClip);
            var atk = sm.AddState("Attack"); atk.motion = attack;
            sm.defaultState = idle;
            // CreateAnimatorControllerAtPath는 파일을 먼저 쓰고 층·상태를 나중에 메모리에만 붙인다.
            // 여기서 저장하지 않으면 디스크에는 층이 없는 빈 컨트롤러가 남아 광부가 전혀 움직이지 않는다
            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssetIfDirty(ctrl);
            return ctrl;
        }

        static Material DefaultSpriteMaterial()
        {
            var tmp = new GameObject("tmp").AddComponent<SpriteRenderer>();
            Material m = tmp.sharedMaterial;
            Object.DestroyImmediate(tmp.gameObject);
            return m;
        }

        static AnimationClip Clip(string path)
        {
            var c = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (c == null) throw new System.Exception("클립 없음: " + path);
            return c;
        }

        static Sprite Sprite(string name)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(Art + name + ".png");
            if (s == null) throw new System.Exception("그림 없음: " + Art + name + ".png");
            return s;
        }

        static void ClearSprite(GameObject root, string name)
        {
            Transform t = Find(root.transform, name);
            if (t != null && t.TryGetComponent(out SpriteRenderer sr)) sr.sprite = null;
        }

        static Transform Find(Transform t, string name)
        {
            if (t.name.Trim() == name) return t;
            foreach (Transform c in t)
            {
                Transform r = Find(c, name);
                if (r != null) return r;
            }
            return null;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int i = path.LastIndexOf('/');
            AssetDatabase.CreateFolder(path.Substring(0, i), path.Substring(i + 1));
        }
    }
}
