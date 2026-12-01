using System;
using System.IO;
using UnityEngine;

namespace DigDeep
{
    /// <summary>
    /// JSON 저장. 임시 파일에 다 쓴 뒤 교체하고 직전 세이브를 .bak으로 남긴다.
    /// 저장 도중 앱이 강제 종료돼도 세이브가 반쪽이 되지 않는다.
    /// </summary>
    public class SaveSystem
    {
        readonly string _path;
        string TempPath => _path + ".tmp";
        string BackupPath => _path + ".bak";

        public SaveSystem(string path) => _path = path;

        public static SaveSystem Default()
            => new SaveSystem(Path.Combine(Application.persistentDataPath, "save.json"));

        /// <returns>세이브가 없거나 본 파일·백업이 모두 손상됐으면 null</returns>
        public PlayerState Load() => TryRead(_path) ?? TryRead(BackupPath);

        static PlayerState TryRead(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                var s = JsonUtility.FromJson<PlayerState>(File.ReadAllText(path));
                return s != null && s.version > 0 ? s : null;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveSystem] {Path.GetFileName(path)}을(를) 읽지 못했습니다: {e.Message}");
                return null;
            }
        }

        public bool Save(PlayerState state)
        {
            try
            {
                File.WriteAllText(TempPath, JsonUtility.ToJson(state));
                if (File.Exists(_path))
                {
                    // 본 파일이 손상돼 있으면 멀쩡한 백업을 덮어쓰지 않는다
                    if (TryRead(_path) != null) File.Copy(_path, BackupPath, true);
                    File.Delete(_path);
                }
                File.Move(TempPath, _path);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] 저장 실패: {e.Message}");
                return false;
            }
        }

        public void Delete()
        {
            foreach (var p in new[] { _path, BackupPath, TempPath })
                if (File.Exists(p)) File.Delete(p);
        }
    }
}
