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
            if (!hit.destroyed) { Play(Sfx.Hit); return; }

            Play(Sfx.Break);
            OreData ore = _session.Config.ores[hit.oreIndex];
            if (ore.gems > 0) Play(Sfx.Gem);
            else if (hit.oreIndex > 0) Play(Sfx.Ore);
        }

        void HandleBlast(int depth, int col) => Play(Sfx.Blast);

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

        void LateUpdate()
        {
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
