using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DigDeep
{
    /// <summary>
    /// 씬에서 게임을 돌리는 곳: 불러오기, 오프라인 보상, 매 프레임 진행, 주기 저장.
    /// 다른 컴포넌트보다 먼저 깨어나 <see cref="Session"/>을 만들어 둔다.
    /// 화면 컴포넌트는 Start에서 Session을 받아 구독한다.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameController : MonoBehaviour
    {
        const float SaveInterval = 3f;
        const float MaxFrameStep = 0.05f;   // 렉이나 복귀 직후 한 프레임에 너무 많이 진행하지 않게
        static readonly int[] SpeedSteps = { 1, 3, 10 };

        [SerializeField] BalanceConfig config;
        [Tooltip("ToolSlot.typeIndex 순서. [0] = 곡괭이")]
        [SerializeField] ToolData[] tools;
        [SerializeField] int targetFrameRate = 60;

        public GameSession Session { get; private set; }
        public BalanceConfig Config => config;

        /// 테스트용 진행 배속 (×1 / ×3 / ×10)
        public int Speed => SpeedSteps[_speedIndex];

        /// 오프라인 보상이 지급됐을 때. 앱 시작(Start)과 백그라운드 복귀 때 확인한다.
        public event Action<OfflineResult> OnOfflineReward;

        SaveSystem _save;
        float _saveTimer;
        int _speedIndex;
        bool _resetting;
        OfflineResult _startupReward;

        static long NowMs => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        void Awake()
        {
            if (targetFrameRate > 0) Application.targetFrameRate = targetFrameRate;

            _save = SaveSystem.Default();
            PlayerState state = _save.Load() ?? PlayerState.CreateNew(config);
            state.Repair(config, tools.Length);

            _startupReward = OfflineReward.Claim(config, state, NowMs);
            Session = new GameSession(config, state, tools, new System.Random());
            Session.OnRebirth += _ => Save();   // 환생 직후 바로 저장 (도중에 꺼져도 초기화가 반쯤 남지 않게)
            Save();
        }

        void Start()
        {
            // 화면 컴포넌트들이 Start에서 구독을 마친 뒤에 알리도록 한 프레임 미룬다
            if (_startupReward.Paid) StartCoroutine(AnnounceNextFrame(_startupReward));
        }

        System.Collections.IEnumerator AnnounceNextFrame(OfflineResult r)
        {
            yield return null;
            OnOfflineReward?.Invoke(r);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, MaxFrameStep);
            for (int i = 0; i < Speed; i++) Session.Tick(dt);

            _saveTimer += Time.unscaledDeltaTime;
            if (_saveTimer >= SaveInterval) Save();
        }

        public void CycleSpeed() => _speedIndex = (_speedIndex + 1) % SpeedSteps.Length;

        public void Save()
        {
            if (_resetting || Session == null) return;
            _saveTimer = 0f;
            Session.State.lastSaveUnixMs = NowMs;
            _save.Save(Session.State);
        }

        void OnApplicationPause(bool paused)
        {
            if (Session == null || _resetting) return;

            if (paused) { Save(); return; }

            // 백그라운드에서 돌아옴: 비운 시간만큼 지급하고 바로 저장해 중복 지급을 막는다
            OfflineResult r = OfflineReward.Claim(config, Session.State, NowMs);
            Save();
            if (r.Paid) OnOfflineReward?.Invoke(r);
        }

        void OnApplicationQuit() => Save();

        /// 세이브를 지우고 처음부터 다시 시작한다.
        public void ResetAll()
        {
            _resetting = true;
            _save.Delete();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
