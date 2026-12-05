using System;
using System.Text;
using UnityEngine;

namespace DigDeep
{
    /// <summary>
    /// 소리 파일과 재생 규칙을 모아 둔 에셋. 클립이 비어 있는 소리는 조용히 건너뛴다.
    /// 클립은 인스펙터에서 끌어다 놓거나, Assets/_Project/Audio에 규칙대로 이름 지은 파일을 넣고
    /// 메뉴 DigDeep/소리 파일 연결(또는 씬 다시 빌드)을 누르면 자동으로 채워진다.
    /// </summary>
    [CreateAssetMenu(menuName = "DigDeep/Sound Library")]
    public class SoundLibrary : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            public Sfx id;
            [Tooltip("여러 개면 재생할 때마다 무작위로 하나를 고른다")]
            public AudioClip[] clips = new AudioClip[0];
            [Range(0f, 1f)] public float volume = 1f;
            [Tooltip("피치를 ±이 비율만큼 무작위로 흔든다 (0.06 = ±6%). 기본은 0 = 원음 그대로")]
            [Range(0f, 0.3f)] public float pitchJitter;
            [Tooltip("같은 소리를 다시 낼 수 있는 최소 간격(초, 실제 시간). 배속과 무관하다")]
            public float minInterval;
            [Tooltip("같은 소리가 동시에 울릴 수 있는 최대 수")]
            public int maxVoices = 2;

            public Entry(Sfx id, float volume, float pitchJitter, float minInterval, int maxVoices)
            {
                this.id = id;
                this.volume = volume;
                this.pitchJitter = pitchJitter;
                this.minInterval = minInterval;
                this.maxVoices = maxVoices;
            }
        }

        public Entry[] sfx = new Entry[0];
        public AudioClip bgm;
        [Range(0f, 1f)] public float bgmVolume = 0.35f;

        /// 기본 재생 규칙. 타격처럼 아주 자주 나는 소리는 간격·동시 재생 수를 좁게 잡는다
        public static Entry DefaultEntry(Sfx id)
        {
            switch (id)
            {
                case Sfx.Hit:           return new Entry(id, 0.45f, 0f, 0.08f, 2);
                case Sfx.BedrockHit:    return new Entry(id, 0.6f,  0f, 0.08f, 2);
                case Sfx.Break:         return new Entry(id, 0.6f,  0f, 0.06f, 3);
                case Sfx.Ore:           return new Entry(id, 0.7f,  0f, 0.08f, 2);
                case Sfx.Gem:           return new Entry(id, 0.8f,  0f,    0.15f, 1);
                case Sfx.Blast:         return new Entry(id, 0.65f, 0.08f, 0.15f, 3);   // 자주 터지므로 작게, 매번 조금씩 다르게. 겹쳐 울려 소리가 빠지지 않게
                case Sfx.BedrockAppear: return new Entry(id, 0.9f,  0f,    0.5f,  1);
                case Sfx.BedrockBreak:  return new Entry(id, 1f,    0f,    0.5f,  1);
                case Sfx.Upgrade:       return new Entry(id, 0.7f,  0f, 0.04f, 3);
                case Sfx.Gacha:         return new Entry(id, 0.8f,  0f,    0.1f,  1);
                case Sfx.Merge:         return new Entry(id, 0.8f,  0f,    0.1f,  1);
                case Sfx.Rebirth:       return new Entry(id, 1f,    0f,    1f,    1);
                case Sfx.Drill:         return new Entry(id, 0.3f,  0f, 0f,    1);   // 반복 소리: 음량만 쓴다
                case Sfx.Pickaxe:       return new Entry(id, 0.5f,  0.05f, 0.06f, 3);
                case Sfx.Shovel:        return new Entry(id, 0.55f, 0.05f, 0.06f, 3);
                case Sfx.Click:         return new Entry(id, 0.5f,  0f, 0.03f, 2);
                default:                return new Entry(id, 1f,    0f,    0.05f, 2);
            }
        }

        /// 빠진 소리 칸을 기본 규칙으로 채운다. 이미 있는 칸(클립·조정값)은 건드리지 않는다
        public void EnsureEntries()
        {
            var list = new System.Collections.Generic.List<Entry>(sfx ?? new Entry[0]);
            foreach (Sfx id in Enum.GetValues(typeof(Sfx)))
                if (list.Find(e => e.id == id) == null) list.Add(DefaultEntry(id));
            list.Sort((a, b) => a.id.CompareTo(b.id));
            sfx = list.ToArray();
        }

        public Entry Get(Sfx id)
        {
            if (sfx == null) return null;
            foreach (Entry e in sfx) if (e.id == id) return e;
            return null;
        }

        /// Sfx.BedrockHit → "sfx_bedrock_hit"
        public static string FileName(Sfx id)
        {
            string name = id.ToString();
            var sb = new StringBuilder("sfx_");
            for (int i = 0; i < name.Length; i++)
            {
                if (i > 0 && char.IsUpper(name[i])) sb.Append('_');
                sb.Append(char.ToLowerInvariant(name[i]));
            }
            return sb.ToString();
        }

        public const string BgmFileName = "bgm_main";

        void OnValidate() => EnsureEntries();
    }
}
