using UnityEngine;
using UnityEngine.UIElements;

namespace UI.Utils
{
    /// <summary>
    /// 화면 해상도에 따른 UI 클래스 적용 관리자
    /// </summary>
    public class ScreenResolutionManager : MonoBehaviour
    {
        // UI Document 참조
        private UIDocument uiDocument;
        private VisualElement root;

        // 해상도 구분 범위
        private const int SD_MAX = 1280;
        private const int HD_MAX = 1366;
        private const int FHD_MAX = 1920;
        private const int QHD_MAX = 2560;

        // 해상도 클래스
        private const string CLASS_SD = "screen-sd";
        private const string CLASS_HD = "screen-hd";
        private const string CLASS_FHD = "screen-fhd";
        private const string CLASS_QHD = "screen-qhd";
        private const string CLASS_4K = "screen-4k";

        // 현재 적용된 클래스
        private string currentResolutionClass = "";

        private void Awake()
        {
            uiDocument = GetComponent<UIDocument>();
            if (uiDocument == null)
            {
                Debug.LogError("[ScreenResolutionManager] UIDocument 컴포넌트를 찾을 수 없습니다.");
                return;
            }

            // UI Document가 초기화된 후 실행되도록 지연
            Invoke(nameof(Initialize), 0.1f);
        }

        private void Initialize()
        {
            root = uiDocument.rootVisualElement;
            if (root == null)
            {
                Debug.LogError("[ScreenResolutionManager] Root VisualElement를 찾을 수 없습니다.");
                return;
            }

            // 초기 해상도 설정
            UpdateResolutionClass();

            // 해상도 변경 모니터링
            InvokeRepeating(nameof(CheckResolutionChange), 1f, 1f);

            Debug.Log("[ScreenResolutionManager] 초기화 완료. 현재 해상도 클래스: " + currentResolutionClass);
        }

        /// <summary>
        /// 해상도 변경 확인 및 클래스 갱신
        /// </summary>
        private void CheckResolutionChange()
        {
            if (Screen.width != PlayerPrefs.GetInt("LastScreenWidth") || 
                Screen.height != PlayerPrefs.GetInt("LastScreenHeight"))
            {
                UpdateResolutionClass();

                // 마지막 해상도 저장
                PlayerPrefs.SetInt("LastScreenWidth", Screen.width);
                PlayerPrefs.SetInt("LastScreenHeight", Screen.height);
            }
        }

        /// <summary>
        /// 현재 해상도에 맞는 클래스 적용
        /// </summary>
        private void UpdateResolutionClass()
        {
            if (root == null) return;

            // 기존 클래스 제거
            if (!string.IsNullOrEmpty(currentResolutionClass))
            {
                root.RemoveFromClassList(currentResolutionClass);
            }

            // 현재 해상도에 맞는 클래스 결정
            string newClass;
            int width = Screen.width;

            if (width <= SD_MAX)
            {
                newClass = CLASS_SD;
            }
            else if (width <= HD_MAX)
            {
                newClass = CLASS_HD;
            }
            else if (width <= FHD_MAX)
            {
                newClass = CLASS_FHD;
            }
            else if (width <= QHD_MAX)
            {
                newClass = CLASS_QHD;
            }
            else
            {
                newClass = CLASS_4K;
            }

            // 새 클래스 적용
            root.AddToClassList(newClass);
            currentResolutionClass = newClass;

            Debug.Log($"[ScreenResolutionManager] 해상도 클래스 업데이트됨: {newClass}, 화면 크기: {Screen.width}x{Screen.height}");
        }

        /// <summary>
        /// 수동으로 해상도 클래스 갱신
        /// </summary>
        public void RefreshResolutionClass()
        {
            UpdateResolutionClass();
        }
    }
}
