using System;
using System.Collections.Generic;

namespace ProjectA.Knowledge
{
    /// <summary>
    /// 레스토랑 등 다른 시스템이 "이 종족에 대해 무엇을 알고 있는가"를 묻는 창구.
    /// 실제 진행도는 FeatureUnlockService, 테스트용은 MockRaceKnowledge가 구현한다.
    /// </summary>
    public interface IRaceKnowledgeQuery
    {
        /// <summary>특정 단계(1부터)를 해금했는지.</summary>
        bool IsStageUnlocked(string raceId, int stageNumber);

        /// <summary>종족 정보를 보여 줘도 되는지 (기본 데이터에서는 1단계).</summary>
        bool CanShowRaceInfo(string raceId);

        /// <summary>비선호 재료 안내를 보여 줘도 되는지 (기본 데이터에서는 3단계).</summary>
        bool CanShowDislikedIngredients(string raceId);

        /// <summary>비선호 재료 ID. 아직 안내할 수 없으면 빈 목록.</summary>
        IReadOnlyList<string> GetDislikedIngredientIds(string raceId);

        /// <summary>종족의 지식 해금 상태가 바뀌었을 때. 인자는 종족 ID.</summary>
        event Action<string> KnowledgeChanged;
    }
}
