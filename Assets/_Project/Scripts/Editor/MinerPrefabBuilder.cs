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
        const string ThrustClip = Clips + "Ver300/0_Unit/1_Animation/02_Attack/00_MeleeAttack/LongSpearAttack_1.anim";
        const string SwingClip = Clips + "Legacy/0_Unit/1_Animation/02_Attack/00_MeleeAttack/0_Attack_Normal.anim";

        public const string ToolHeadName = "ToolHead";

        class Spec
        {
            public string id, unit, tool, attackClip;
            public float tilt;          // 도구를 손에 쥔 각도. SPUM 동작은 칼 기준이라 도구마다 기울여 맞춘다
            public float impactTime;    // 공격 클립에서 도구가 블록에 닿는 순간
            public bool continuous;     // 드릴: 휘두르지 않고 붙어서 계속 판다
        }

        // ToolPatternKind 순서와 같아야 한다
        static readonly Spec[] Specs =
        {
            new Spec { id = "Pickaxe",  unit = "SPUM_20240911215638389", tool = "pickaxe",  attackClip = AxeClip,    tilt = 30f,  impactTime = 0.46f },
            new Spec { id = "Shovel",   unit = "SPUM_20240911215639493", tool = "shovel",   attackClip = ThrustClip, tilt = 60f,  impactTime = 0.22f },
            new Spec { id = "Drill",    unit = "SPUM_20240911215639580", tool = "drill",    attackClip = IdleClip,   tilt = 110f, impactTime = 0f, continuous = true },
            new Spec { id = "Dynamite", unit = "SPUM_20240911215639748", tool = "dynamite", attackClip = SwingClip,  tilt = 0f,   impactTime = 0.25f },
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

            foreach (var name in new[] { "L_Shield", "R_Shield", "L_Weapon", "7_Hair", "12_Helmet2" }) ClearSprite(go, name);
            Find(go.transform, "P_Back").gameObject.SetActive(false);   // 망토
            Find(go.transform, "11_Helmet1").GetComponent<SpriteRenderer>().sprite = Sprite("helmet_mining");

            SpriteRenderer handle = Find(go.transform, "R_Weapon").GetComponent<SpriteRenderer>();
            handle.sprite = Sprite(spec.tool + "_handle");
            handle.transform.localRotation = Quaternion.Euler(0f, 0f, spec.tilt);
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
            rig.attackLength = attack.length;
            rig.impactTime = spec.impactTime;
            rig.continuous = spec.continuous;
            rig.toolHead = head;
            rig.toolHeadAlt = AssetDatabase.LoadAssetAtPath<Sprite>(Art + spec.tool + "_head_b.png");

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabPath(kind));
            Object.DestroyImmediate(go);
            return prefab;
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
