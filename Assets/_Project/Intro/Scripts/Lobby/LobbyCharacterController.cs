using ProjectA.Data.Master;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectA.Lobby
{
    /// <summary>
    /// 로비 전신 이미지를 현재 로비 캐릭터로 맞춘다.
    /// 공통 위치·크기는 LobbyCharacterContainer의 RectTransform(Inspector)에서 정하고 코드는 건드리지 않는다.
    /// 캐릭터별 보정은 characterImage에만, 항상 처음 값을 기준으로 적용하므로 누적되지 않는다.
    /// </summary>
    public class LobbyCharacterController : MonoBehaviour
    {
        [SerializeField] private Image characterImage;
        [Tooltip("캐릭터에 로비 이미지가 없거나 보유 캐릭터가 없을 때 쓰는 이미지")]
        [SerializeField] private Sprite placeholderSprite;
        [Tooltip("보유 캐릭터가 하나도 없을 때 켜지는 안내")]
        [SerializeField] private GameObject emptyNotice;

        private ICharacterCollectionProvider provider;
        private MasterDatabase master;
        private Vector2 basePosition;
        private Vector3 baseScale;

        public void Initialize(ICharacterCollectionProvider characterProvider, MasterDatabase masterDatabase)
        {
            provider = characterProvider;
            master = masterDatabase;
            var rt = characterImage.rectTransform;
            basePosition = rt.anchoredPosition;
            baseScale = rt.localScale;
            provider.LobbyCharacterChanged += OnLobbyCharacterChanged;
            provider.CollectionChanged += Refresh;
        }

        private void OnDestroy()
        {
            if (provider == null) return;
            provider.LobbyCharacterChanged -= OnLobbyCharacterChanged;
            provider.CollectionChanged -= Refresh;
        }

        private void OnLobbyCharacterChanged(string _) => Refresh();

        public void Refresh()
        {
            string id = provider.LobbyCharacterId;
            var data = master != null ? master.Get<CharacterData>(id) : null;

            var sprite = data != null && data.LobbySprite != null ? data.LobbySprite : placeholderSprite;
            characterImage.sprite = sprite;
            characterImage.enabled = sprite != null; // 빈 Image는 흰 사각형으로 보이므로 끈다

            var rt = characterImage.rectTransform;
            rt.anchoredPosition = basePosition + (data != null ? data.LobbyOffset : Vector2.zero);
            rt.localScale = baseScale * (data != null ? data.LobbyScale : 1f);

            if (emptyNotice != null) emptyNotice.SetActive(id == null);
        }
    }
}
