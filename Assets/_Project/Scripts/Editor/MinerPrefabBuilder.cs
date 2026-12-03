using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace DigDeep.EditorTools
{
    /// <summary>
    /// SPUM 캐릭터 하나를 광부 프리팹으로 바꿔 저장한다.
    /// SPUM 스크립트는 떼어 내고(우리 코드는 SPUM 어셈블리를 참조하지 않는다) 뼈대·그림·애니메이션 클립만 쓴다.
    /// 방패·망토·칼은 숨기고, 손에는 곡괭이(자루 + 등급 색을 칠할 날)를, 머리에는 광부 헬멧을 씌운다.
    /// </summary>
    public static class MinerPrefabBuilder
    {
        public const string PrefabPath = "Assets/_Project/Prefabs/Miner.prefab";
        const string ControllerPath = "Assets/_Project/Animation/Miner.controller";
        const string Art = "Assets/_Project/Art/Miner/";

        const string SpumUnit = "Assets/SPUM/Resources/Addons/BasicPack/2_Prefab/Human/SPUM_20240911215638389.prefab";
        const string ClipRoot = "Assets/SPUM/Resources/Addons/";
        const string IdleClip = ClipRoot + "Legacy/0_Unit/1_Animation/00_Idle/0_idle.anim";
        const string MoveClip = ClipRoot + "Legacy/0_Unit/1_Animation/01_Move/0_move.anim";
        const string AttackClip = ClipRoot + "Ver300/0_Unit/1_Animation/02_Attack/00_MeleeAttack/AxeAttack_1.anim";

        public const string ToolHeadName = "ToolHead";
        const float ToolTilt = 30f;

        [MenuItem("DIGDIGDEEP/Build Miner Prefab")]
        public static GameObject Build()
        {
            AssetDatabase.ImportAsset(Art, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(SpumUnit);
            if (source == null) throw new System.Exception("SPUM 캐릭터를 찾지 못했습니다: " + SpumUnit);

            var go = (GameObject)PrefabUtility.InstantiatePrefab(source);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = "Miner";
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

            ClearSprite(go, "L_Shield");
            ClearSprite(go, "R_Shield");
            ClearSprite(go, "L_Weapon");
            ClearSprite(go, "7_Hair");                     // 헬멧 밖으로 삐져나오지 않게
            Find(go.transform, "P_Back").gameObject.SetActive(false);   // 망토

            Find(go.transform, "11_Helmet1").GetComponent<SpriteRenderer>().sprite = Sprite("helmet_mining");

            SpriteRenderer handle = Find(go.transform, "R_Weapon").GetComponent<SpriteRenderer>();
            handle.sprite = Sprite("pickaxe_handle");
            // SPUM 도끼 동작은 앞으로 수평으로 끝난다. 발밑 블록을 찍는 느낌이 나게 도구를 아래로 기울인다.
            handle.transform.localRotation = Quaternion.Euler(0f, 0f, ToolTilt);
            var headGo = new GameObject(ToolHeadName);
            headGo.transform.SetParent(handle.transform, false);
            var head = headGo.AddComponent<SpriteRenderer>();
            head.sprite = Sprite("pickaxe_head");
            head.sharedMaterial = spriteMat;
            head.sortingOrder = handle.sortingOrder + 1;

            var animator = go.GetComponentInChildren<Animator>();
            animator.runtimeAnimatorController = BuildController();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            EnsureFolder("Assets/_Project/Prefabs");
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
            Object.DestroyImmediate(go);
            Debug.Log("광부 프리팹 저장: " + PrefabPath);
            return prefab;
        }

        /// Idle / Move / Attack 세 상태만 있는 컨트롤러. 전환은 MinerView가 Play로 직접 한다.
        static AnimatorController BuildController()
        {
            EnsureFolder("Assets/_Project/Animation");
            AssetDatabase.DeleteAsset(ControllerPath);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            var sm = ctrl.layers[0].stateMachine;
            var idle = sm.AddState("Idle"); idle.motion = Clip(IdleClip);
            var move = sm.AddState("Move"); move.motion = Clip(MoveClip);
            var attack = sm.AddState("Attack"); attack.motion = Clip(AttackClip);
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
            => Find(root.transform, name).GetComponent<SpriteRenderer>().sprite = null;

        static Transform Find(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t)
            {
                Transform r = Find(c, name);
                if (r != null) return r;
            }
            if (t.parent == null) throw new System.Exception("파츠 없음: " + name);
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
