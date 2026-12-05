using System;
using UnityEngine;
using UnityEngine.UI;

namespace DigDeep
{
    /// <summary>
    /// 효과음·BGM 재생. GameSession 이벤트와 <see cref="UiSound"/>를 구독하기만 하고 로직은 건드리지 않는다.
    ///
    /// 폭주 방지: 소리마다 최소 간격(실제 시간 기준이라 ×10 배속에서도 늘지 않음)과
    /// 최대 동시 재생 수를 두고, 전체 목소리도 <see cref="VoiceCount"/>개로 제한한다.
    /// 버튼 클릭음은 같은 프레임에 구매·뽑기 같은 전용 소리가 나면 생략한다.
    /// </summary>
    public class SoundManager : MonoBehaviour
    {
        public enum Mode { All, SfxOnly, Off }

        const string PrefKey = "sound_mode";
        const int VoiceCount = 12;

        [SerializeField] GameController game;
        [SerializeField] SoundLibrary library;

        public Mode CurrentMode { get; private set; }
        public event Action<Mode> OnModeChanged;

        GameSession _session;
        AudioSource[] _voices;
        Sfx[] _voiceId;
        AudioSource _bgm;
        AudioSource _drill;
        float _lastDrilling = -999f;
        float[] _lastPlayed;
        bool _clickPending;
        int _specificFrame = -1;
        readonly System.Random _rng = new System.Random();

        void Awake()
        {
            int count = Enum.GetValues(typeof(Sfx)).Length;
            _lastPlayed = new float[count];
            for (int i = 0; i < count; i++) _lastPlayed[i] = -999f;

            _voices = new AudioSource[VoiceCount];
            _voiceId = new Sfx[VoiceCount];
            for (int i = 0; i < VoiceCount; i++) _voices[i] = NewSource();

            _bgm = NewSource();
            _bgm.loop = true;
            _drill = NewSource();
            _drill.loop = true;

            CurrentMode = (Mode)Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, 0), 0, 2);
        }

        AudioSource NewSource()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            return s;
        }

        void Start()
        {
            _session = game.Session;
            _session.OnBlockHit += HandleHit;
            _session.OnBlast += HandleBlast;
            _session.OnDepthChanged += HandleDepth;
            _session.OnBedrockBroken += HandleBedrockBroken;
            _session.OnRebirth += HandleRebirth;
            UiSound.Requested += PlayUi;
            MinerRig.Drilling += HandleDrilling;
            MinerRig.Impact += HandleImpact;

            // 모든 버튼·토글에 클릭음 (비활성 탭 안의 것까지)
            foreach (Selectable sel in FindObjectsByType<Selectable>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (sel is Button b) b.onClick.AddListener(RequestClick);
                else if (sel is Toggle t) t.onValueChanged.AddListener(_ => RequestClick());
            }

            if (library != null && library.bgm != null)
            {
                _bgm.clip = library.bgm;
                _bgm.volume = library.bgmVolume;
                _bgm.Play();
            }
            ApplyMode();
        }

        void OnDestroy()
        {
            UiSound.Requested -= PlayUi;
            MinerRig.Drilling -= HandleDrilling;
            MinerRig.Impact -= HandleImpact;
            if (_session == null) return;
            _session.OnBlockHit -= HandleHit;
            _session.OnBlast -= HandleBlast;
            _session.OnDepthChanged -= HandleDepth;
            _session.OnBedrockBroken -= HandleBedrockBroken;
            _session.OnRebirth -= HandleRebirth;
        }

        // ─────────────────────────── 설정 ───────────────────────────

        /// 모두 켬 → 효과음만 → 모두 끔 → ...
        public void CycleMode()
        {
            CurrentMode = (Mode)(((int)CurrentMode + 1) % 3);
            PlayerPrefs.SetInt(PrefKey, (int)CurrentMode);
            PlayerPrefs.Save();
            ApplyMode();
        }

        void ApplyMode()
        {
            _bgm.mute = CurrentMode != Mode.All;
            if (CurrentMode == Mode.Off)
                foreach (AudioSource v in _voices) v.Stop();
            OnModeChanged?.Invoke(CurrentMode);
        }

        // ─────────────────────────── 게임 이벤트 ───────────────────────────

        void HandleHit(BlockHit hit)
        {
            if (hit.bedrock)
            {
                // 암반이 깨지는 순간은 OnBedrockBroken에서 큰 소리를 낸다
                if (!hit.destroyed) Play(Sfx.BedrockHit);
                return;
            }
            // 일반 블록을 치는 소리는 도구마다 따로 낸다 (HandleImpact: 곡괭이·삽, 드릴은 반복음, 다이너마이트는 폭발음)
            if (!hit.destroyed) return;

            Play(Sfx.Break);
            OreData ore = _session.Config.ores[hit.oreIndex];
            if (ore.gems > 0) Play(Sfx.Gem);
            else if (hit.oreIndex > 0) Play(Sfx.Ore);
        }

        void HandleBlast(int depth, int col) => Play(Sfx.Blast);

        /// 도구가 블록에 닿는 순간 (화면 연출 시점). 암반에서는 금속성 암반 타격음이 따로 나므로 내지 않는다
        void HandleImpact(ToolPatternKind kind, Vector3 at)
        {
            if (_session == null || _session.CurrentRowIsBedrock) return;
            if (kind == ToolPatternKind.Single) Play(Sfx.Pickaxe);
            else if (kind == ToolPatternKind.Wide) Play(Sfx.Shovel);
        }

        void HandleDepth(int depth)
        {
            if (_session.Config.IsBedrockRow(depth)) Play(Sfx.BedrockAppear);
        }

        void HandleBedrockBroken(int depth, int gems) => Play(Sfx.BedrockBreak);

        void HandleRebirth(int gain) => PlayUi(Sfx.Rebirth);

        // ─────────────────────────── 재생 ───────────────────────────

        void PlayUi(Sfx sfx)
        {
            _specificFrame = Time.frameCount;
            Play(sfx);
        }

        void RequestClick() => _clickPending = true;

        // ─────────────────────────── 드릴 (반복 소리) ───────────────────────────

        const float DrillHold = 0.2f;   // 이만큼 파는 신호가 없으면 멈춘 것으로 본다
        const float DrillFade = 8f;     // 켜지고 꺼질 때 음량이 따라가는 빠르기

        /// 드릴 광부가 파는 동안 짧은 간격으로 온다 (어느 광부든)
        void HandleDrilling(Vector3 tip) => _lastDrilling = Time.unscaledTime;

        void UpdateDrill()
        {
            SoundLibrary.Entry e = library != null ? library.Get(Sfx.Drill) : null;
            AudioClip clip = e != null && e.clips != null && e.clips.Length > 0 ? e.clips[0] : null;
            bool on = clip != null && CurrentMode != Mode.Off && Time.unscaledTime - _lastDrilling < DrillHold;
            float target = on ? e.volume : 0f;
            _drill.volume = Mathf.MoveTowards(_drill.volume, target, DrillFade * Time.unscaledDeltaTime * Mathf.Max(0.05f, e != null ? e.volume : 1f));
            if (on && !_drill.isPlaying)
            {
                _drill.clip = clip;
                _drill.time = UnityEngine.Random.Range(0f, clip.length * 0.9f);   // 매번 같은 자리에서 시작하지 않게
                _drill.Play();
            }
            else if (!on && _drill.isPlaying && _drill.volume <= 0f) _drill.Stop();
        }

        void LateUpdate()
        {
            UpdateDrill();
            if (!_clickPending) return;
            _clickPending = false;
            if (_specificFrame != Time.frameCount) Play(Sfx.Click);
        }

        public void Play(Sfx sfx)
        {
            if (CurrentMode == Mode.Off || library == null) return;
            SoundLibrary.Entry e = library.Get(sfx);
            if (e == null || e.clips == null || e.clips.Length == 0) return;

            float now = Time.unscaledTime;
            int id = (int)sfx;
            if (now - _lastPlayed[id] < e.minInterval) return;

            // 같은 소리 동시 재생 수 확인, 빈 목소리 찾기
            int same = 0, free = -1;
            for (int i = 0; i < _voices.Length; i++)
            {
                if (!_voices[i].isPlaying) { if (free < 0) free = i; continue; }
                if (_voiceId[i] == sfx) same++;
            }
            if (same >= Mathf.Max(1, e.maxVoices)) return;
            if (free < 0) return;   // 전체 목소리가 다 찼으면 새 소리는 버린다 (중요한 소리는 간격이 길어 잘 안 겹친다)

            AudioClip clip = e.clips[e.clips.Length == 1 ? 0 : _rng.Next(e.clips.Length)];
            if (clip == null) return;

            _lastPlayed[id] = now;
            AudioSource v = _voices[free];
            _voiceId[free] = sfx;
            v.clip = clip;
            v.volume = e.volume;
            v.pitch = 1f + (float)(_rng.NextDouble() * 2 - 1) * e.pitchJitter;
            v.Play();
        }
    }
}
