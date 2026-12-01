using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace DigDeep.EditorTools
{
    /// <summary>
    /// Assets/_Project/Audio 안의 소리 파일을 이름으로 찾아 SoundLibrary에 꽂는다.
    ///   sfx_hit.wav, sfx_hit_2.wav ... → Hit (여러 개면 무작위 재생)
    ///   bgm_main.ogg → BGM
    /// 확장자는 상관없다(wav/ogg/mp3). 폴더 안 하위 폴더도 찾는다.
    /// 파일을 찾은 소리는 클립 목록을 파일 기준으로 다시 맞추고, 못 찾은 소리는 인스펙터에서 넣은 클립을 그대로 둔다.
    /// </summary>
    public static class SoundLibraryTools
    {
        public const string AudioFolder = "Assets/_Project/Audio";
        public const string LibraryPath = "Assets/_Project/ScriptableObjects/SoundLibrary.asset";

        [MenuItem("DigDeep/소리 파일 연결")]
        public static void LinkMenu() => Debug.Log(Link());

        /// CLI: unity command eval --code "return DigDeep.EditorTools.SoundLibraryTools.Link();"
        public static string Link()
        {
            SoundLibrary lib = LoadOrCreateLibrary();
            if (!AssetDatabase.IsValidFolder(AudioFolder)) AssetDatabase.CreateFolder("Assets/_Project", "Audio");

            var byName = new Dictionary<string, List<AudioClip>>();
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string file = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                // 끝의 _2, _3 같은 변형 번호를 떼어 같은 소리로 묶는다
                string key = Regex.Replace(file, @"_\d+$", "");
                if (!byName.TryGetValue(key, out var list)) byName[key] = list = new List<AudioClip>();
                list.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(path));
            }

            var missing = new List<string>();
            int linked = 0;
            foreach (SoundLibrary.Entry e in lib.sfx)
            {
                string key = SoundLibrary.FileName(e.id);
                if (byName.TryGetValue(key, out var clips))
                {
                    clips.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
                    e.clips = clips.ToArray();
                    linked++;
                }
                else if (e.clips == null || e.clips.Length == 0) missing.Add(key);
            }
            if (byName.TryGetValue(SoundLibrary.BgmFileName, out var bgm)) { lib.bgm = bgm[0]; linked++; }
            else if (lib.bgm == null) missing.Add(SoundLibrary.BgmFileName);

            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            return $"소리 연결 {linked}개" + (missing.Count > 0 ? " · 비어 있음: " + string.Join(", ", missing) : " · 모두 채워짐");
        }

        public static SoundLibrary LoadOrCreateLibrary()
        {
            var lib = AssetDatabase.LoadAssetAtPath<SoundLibrary>(LibraryPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<SoundLibrary>();
                lib.EnsureEntries();
                AssetDatabase.CreateAsset(lib, LibraryPath);
            }
            else lib.EnsureEntries();
            EditorUtility.SetDirty(lib);
            return lib;
        }
    }
}
