using System;
using UnityEngine;
using ProjectA.Data.Save;

namespace ProjectA.Save
{
    /// <summary>
    /// SaveData ↔ 문자열 변환. 체크섬이 있는 봉투(envelope)로 감싸서
    /// 잘림·수정·파싱 실패를 손상으로 판별한다.
    /// </summary>
    public static class SaveSerializer
    {
        public const int EnvelopeFormat = 1;

        [Serializable]
        private class SaveEnvelope
        {
            public int format;
            public string checksum;
            public string payload;
        }

        public static string Serialize(SaveData data)
        {
            string payload = JsonUtility.ToJson(data);
            var env = new SaveEnvelope { format = EnvelopeFormat, checksum = Checksum(payload), payload = payload };
            return JsonUtility.ToJson(env);
        }

        /// <summary>문자열을 SaveData로 복원한다. 실패하면 false와 사용자용 오류 메시지.</summary>
        public static bool TryDeserialize(string raw, out SaveData data, out string error)
        {
            data = null;
            error = null;
            if (string.IsNullOrWhiteSpace(raw))
            {
                error = "저장 데이터가 비어 있습니다.";
                return false;
            }

            SaveEnvelope env;
            try { env = JsonUtility.FromJson<SaveEnvelope>(raw); }
            catch (Exception e) { error = "저장 데이터 형식이 올바르지 않습니다. (" + e.Message + ")"; return false; }

            if (env == null || env.format <= 0 || string.IsNullOrEmpty(env.payload))
            {
                error = "저장 데이터 형식이 올바르지 않습니다.";
                return false;
            }
            if (env.format > EnvelopeFormat)
            {
                error = "더 새로운 버전의 게임에서 만든 저장 데이터입니다.";
                return false;
            }
            if (env.checksum != Checksum(env.payload))
            {
                error = "저장 데이터가 손상되었습니다. (체크섬 불일치)";
                return false;
            }

            try { data = JsonUtility.FromJson<SaveData>(env.payload); }
            catch (Exception e) { error = "저장 데이터를 해석할 수 없습니다. (" + e.Message + ")"; return false; }

            if (data == null || data.saveVersion <= 0)
            {
                error = "저장 데이터 버전 정보가 없습니다.";
                data = null;
                return false;
            }
            if (data.saveVersion > SaveData.CurrentVersion)
            {
                error = $"더 새로운 버전(v{data.saveVersion})의 저장 데이터입니다.";
                data = null;
                return false;
            }

            SaveMigrator.Migrate(data);
            data.EnsureDefaults();
            return true;
        }

        /// <summary>FNV-1a 32bit (UTF-16 코드 유닛 기준). 무결성 확인용이며 보안 목적이 아니다.</summary>
        public static string Checksum(string s)
        {
            unchecked
            {
                uint hash = 2166136261;
                for (int i = 0; i < s.Length; i++)
                {
                    hash ^= s[i];
                    hash *= 16777619;
                }
                return hash.ToString("x8");
            }
        }
    }

    /// <summary>구버전 저장 데이터를 현재 버전으로 변환한다.</summary>
    public static class SaveMigrator
    {
        public static void Migrate(SaveData data)
        {
            // 예) if (data.saveVersion < 2) { ...v1 → v2 변환...; data.saveVersion = 2; }
            data.saveVersion = SaveData.CurrentVersion;
        }
    }
}
