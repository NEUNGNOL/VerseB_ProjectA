using ProjectA.Data.Master;
using TMPro;
using UnityEngine;

namespace ProjectA.UI
{
    /// <summary>프롤로그 CUT 01~10. 컷 데이터(이미지·내레이션)는 PrologueData 에셋에서 읽는다.</summary>
    public class PrologueScreen : UIScreen
    {
        [SerializeField] private ImagePlaceholder illustration;
        [SerializeField] private TMP_Text narrationText;
        [Tooltip("대사창 우측 하단의 진행 안내 문구")]
        [SerializeField] private TMP_Text continueHint;

        [Header("문구")]
        [Tooltip("{0}=현재 컷 번호, {1}=전체 컷 수")]
        [SerializeField] private string continueText = "터치하여 계속 ▼";
        [SerializeField] private string lastCutText = "터치하여 시작 ▶";
        [Tooltip("이미지가 없을 때 플레이스홀더 라벨. {0}=컷 번호, {1}=연출 메모")]
        [SerializeField] private string placeholderFormat = "CUT {0:00} 일러스트\n<size=70%>{1}</size>";
        [SerializeField] private string saveFailTitle = "저장 실패";
        [SerializeField] private string saveFailBody = "진행 상황을 저장하지 못했어요.";
        [SerializeField] private string okLabel = "확인";

        private int index;
        private bool finishing;

        public override ScreenId Id => ScreenId.Prologue;
        private int Count => Ctx.Prologue != null ? Ctx.Prologue.Cuts.Count : 0;

        public override void OnShow()
        {
            index = 0;
            finishing = false;
            if (Count == 0)
            {
                Debug.LogWarning("[Prologue] 컷 데이터가 없어 건너뜁니다.");
                Finish();
                return;
            }
            Render();
        }

        private void Render()
        {
            PrologueCut cut = Ctx.Prologue.Cuts[index];
            narrationText.text = cut.narration;
            illustration.SetSprite(cut.illustration, string.Format(placeholderFormat, index + 1, cut.placeholderNote));
            continueHint.text = index == Count - 1 ? lastCutText : continueText;
        }

        /// <summary>대사창(NarrationPanel) 클릭/터치 시 다음 컷으로 진행.</summary>
        public void OnClickNext()
        {
            if (index < Count - 1) { index++; Render(); }
            else Finish();
        }

        public void OnClickSkip() => Finish();

        private void Finish()
        {
            if (finishing) return;
            finishing = true;
            if (!Ctx.Save.CompletePrologue())
            {
                finishing = false;
                Ctx.Modal.Show(saveFailTitle, Ctx.Save.LastError ?? saveFailBody, okLabel, null);
                return;
            }
            Ctx.Router.Show(ScreenId.CharacterCreate);
        }
    }
}
