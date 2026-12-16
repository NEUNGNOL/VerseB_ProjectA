using System;
using System.Collections.Generic;

namespace ProjectA.Farm
{
    /// <summary>밭 상태. 저장 데이터에 숫자로 남으므로 새 상태는 뒤에 추가한다.</summary>
    public enum FieldState
    {
        /// <summary>씨앗 없음</summary>
        Empty = 0,
        /// <summary>씨앗은 놓였지만 펫이 없어 대기 (씨앗 예약)</summary>
        Reserved = 1,
        /// <summary>재배 중</summary>
        Growing = 2,
        /// <summary>재배 완료, 수령 대기</summary>
        Ready = 3,
    }

    /// <summary>
    /// 밭 하나의 저장 데이터 (FieldId로 Master와 연결). 페이지가 화면에 없거나 꺼져 있어도 이 값과 시각만으로 재배가 진행된다.
    /// </summary>
    [Serializable]
    public class FieldSave
    {
        public string fieldId;
        public bool unlocked;
        /// <summary>배치된 펫 개체 ID (PetState.instanceId). 비어 있으면 펫 없음</summary>
        public string petInstanceId = "";
        /// <summary>놓인 씨앗 ID (예약·재배·완료 동안 유지)</summary>
        public string seedId = "";
        public FieldState state = FieldState.Empty;
        /// <summary>재배 시작 시각 (Unix 초)</summary>
        public long startUnix;
        /// <summary>재배에 걸리는 시간 (초, 시작할 때 효율 반영해 확정)</summary>
        public long durationSeconds;
        /// <summary>재배 시간 배율 (시작할 때 확정, 노션 5-5). 0이면 예전 세이브: 저장된 시간 ÷ 기본 시간으로 구한다</summary>
        public float timeMultiplier;
        /// <summary>완료 시 받을 작물 ID·개수 (시작할 때 확정)</summary>
        public string yieldCropId = "";
        public int yieldAmount;
        /// <summary>씨앗이 모자라 자동 재배가 멈춘 밭</summary>
        public bool autoStopped;

        public bool HasPet => !string.IsNullOrEmpty(petInstanceId);
        public bool HasSeed => !string.IsNullOrEmpty(seedId);
        public long EndUnix => startUnix + durationSeconds;
    }

    /// <summary>농장 전체 저장 데이터 (모든 페이지 공용, 페이지별 사본 없음).</summary>
    [Serializable]
    public class FarmSaveData
    {
        public const int CurrentVersion = 1;
        public int version = CurrentVersion;
        /// <summary>첫 방문 처리(튜토리얼 펫 배치)를 했는지</summary>
        public bool initialized;
        public bool autoCultivation = true;
        public List<FieldSave> fields = new List<FieldSave>();

        public FieldSave Get(string fieldId) => fields.Find(f => f != null && f.fieldId == fieldId);

        public FieldSave FindByPet(string petInstanceId) =>
            string.IsNullOrEmpty(petInstanceId) ? null : fields.Find(f => f != null && f.petInstanceId == petInstanceId);

        public void EnsureDefaults()
        {
            fields ??= new List<FieldSave>();
            fields.RemoveAll(f => f == null || string.IsNullOrEmpty(f.fieldId));
            foreach (var f in fields)
            {
                f.petInstanceId ??= "";
                f.seedId ??= "";
                f.yieldCropId ??= "";
            }
        }
    }
}
