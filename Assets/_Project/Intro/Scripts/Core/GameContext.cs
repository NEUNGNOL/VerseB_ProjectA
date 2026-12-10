using ProjectA.Data.Master;
using ProjectA.Save;
using ProjectA.UI;

namespace ProjectA.Core
{
    /// <summary>화면들이 공유하는 서비스 묶음. GameBootstrap이 만들어 각 화면에 주입한다.</summary>
    public class GameContext
    {
        public SaveService Save { get; }
        public ScreenRouter Router { get; }
        public ToastView Toast { get; }
        public ModalPopup Modal { get; }
        public SettingsPopup Settings { get; }
        public ProfileEditPopup ProfileEdit { get; }
        public MasterDatabase Master { get; }
        public PrologueData Prologue { get; }
        public CharacterAppearanceData Appearance { get; }

        public GameContext(SaveService save, ScreenRouter router, ToastView toast, ModalPopup modal,
            SettingsPopup settings, ProfileEditPopup profileEdit, MasterDatabase master,
            PrologueData prologue, CharacterAppearanceData appearance)
        {
            Save = save; Router = router; Toast = toast; Modal = modal; Settings = settings;
            ProfileEdit = profileEdit; Master = master; Prologue = prologue; Appearance = appearance;
        }

        /// <summary>저장 상태에 따라 진입할 화면을 고른다.</summary>
        public ScreenId ResolveEntryScreen()
        {
            var data = Save.Data;
            if (data == null || !data.prologueCompleted) return ScreenId.Prologue;
            if (!data.profileComplete) return ScreenId.CharacterCreate;
            return ScreenId.Lobby;
        }
    }
}
