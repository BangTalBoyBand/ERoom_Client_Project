using System.Collections.Generic;
using UI.Components;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.Controllers
{
    /// <summary>
    /// 해상도 설정을 제어하는 컨트롤러
    /// </summary>
    public class ResolutionController : MonoBehaviour
    {
        [SerializeField] private bool applyResolutionImmediately = true;

        private VisualElement root;
        private ResolutionSlider resolutionSlider;
        private Button applyButton;

        // 기본 해상도(FHD)
        private Vector2 defaultResolution = new Vector2(1920, 1080);

        // 화면 스케일 UI 요소
        private readonly Dictionary<string, float> uiScales = new Dictionary<string, float>()
        {
            {"SD", 0.8f},
            {"HD", 0.9f},
            {"FHD", 1.0f},
            {"QHD", 1.2f},
            {"4K", 1.5f}
        };

        /// <summary>
        /// 초기화
        /// </summary>
        public void Initialize(VisualElement rootElement)
        {
            root = rootElement;

            // 설정 팝업 찾기
            var settingsPopup = root.Q<VisualElement>("settings-popup");
            if (settingsPopup == null)
            {
                Debug.LogError("[ResolutionController] settings-popup을 찾을 수 없습니다!");
                return;
            }

            // 해상도 섹션 찾기
            var resolutionSection = settingsPopup.Q<VisualElement>("resolution-section");
            if (resolutionSection == null)
            {
                Debug.LogError("[ResolutionController] resolution-section을 찾을 수 없습니다!");
                return;
            }

            // 슬라이더 컨테이너 찾기
            var sliderContainer = resolutionSection.Q<VisualElement>("resolution-slider-container");
            if (sliderContainer == null)
            {
                Debug.LogError("[ResolutionController] resolution-slider-container를 찾을 수 없습니다!");
                return;
            }

            // 슬라이더 추가
            resolutionSlider = new ResolutionSlider();
            sliderContainer.Add(resolutionSlider);

            // 이벤트 등록
            resolutionSlider.OnResolutionChanged += OnResolutionChanged;

            // 적용 버튼 (필요한 경우)
            if (!applyResolutionImmediately)
            {
                applyButton = new Button(ApplyResolution)
                {
                    text = "적용",
                    name = "apply-resolution-button"
                };
                applyButton.AddToClassList("btn-primary");
                applyButton.style.alignSelf = Align.FlexEnd;
                applyButton.style.marginTop = 10;
                resolutionSection.Add(applyButton);
            }

            // 이벤트 등록
            resolutionSlider.OnResolutionChanged += OnResolutionChanged;

            Debug.Log("[ResolutionController] 초기화 완료");
        }

        /// <summary>
        /// 해상도 변경 시 호출
        /// </summary>
        private void OnResolutionChanged(ResolutionSlider.Resolution resolution)
        {
            Debug.Log($"[ResolutionController] 해상도 변경: {resolution}");

            if (applyResolutionImmediately)
            {
                ApplyResolution(resolution);
            }
        }

        /// <summary>
        /// 버튼 클릭 시 해상도 적용
        /// </summary>
        private void ApplyResolution()
        {
            if (resolutionSlider == null) return;
            var currentResolution = GetSelectedResolutionFromSlider();
            ApplyResolution(currentResolution);
        }

        /// <summary>
        /// 슬라이더에서 현재 선택된 해상도 가져오기
        /// </summary>
        private ResolutionSlider.Resolution GetSelectedResolutionFromSlider()
        {
            // 리플렉션으로 현재 선택된 해상도 가져오기
            System.Type type = resolutionSlider.GetType();
            System.Reflection.FieldInfo currentIndexField = type.GetField("currentIndex", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            System.Reflection.FieldInfo resolutionsField = type.GetField("resolutions", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            int currentIndex = (int)currentIndexField.GetValue(resolutionSlider);
            var resolutions = (List<ResolutionSlider.Resolution>)resolutionsField.GetValue(resolutionSlider);

            return resolutions[currentIndex];
        }

        /// <summary>
        /// 해상도 적용
        /// </summary>
        private void ApplyResolution(ResolutionSlider.Resolution resolution)
        {
            // 해상도 설정
            Screen.SetResolution(resolution.width, resolution.height, Screen.fullScreen);

            // UI 스케일 조정
            float scale = GetUIScale(resolution.name);
            ApplyUIScale(scale);

            Debug.Log($"[ResolutionController] 해상도 적용: {resolution.width}x{resolution.height}, UI 스케일: {scale}");
        }

        /// <summary>
        /// 현재 선택된 해상도 가져오기
        /// </summary>
        private ResolutionSlider.Resolution GetCurrentResolution()
        {
            // 리플렉션이나 다른 방법으로 현재 선택된 해상도 가져오기
            // 여기서는 임시로 FHD 반환
            return new ResolutionSlider.Resolution("FHD", 1920, 1080);
        }

        /// <summary>
        /// 해상도 이름에 따른 UI 스케일 가져오기
        /// </summary>
        private float GetUIScale(string resolutionName)
        {
            if (uiScales.TryGetValue(resolutionName, out float scale))
            {
                return scale;
            }
            return 1.0f; // 기본값
        }

        /// <summary>
        /// UI 스케일 적용
        /// </summary>
        private void ApplyUIScale(float scale)
        {
            // 모든 주요 UI 컨테이너 스케일 조정
            ScaleUIElement(root.Q<VisualElement>("main-container"), scale);
        }

        /// <summary>
        /// UI 요소 스케일 설정
        /// </summary>
        private void ScaleUIElement(VisualElement element, float scale)
        {
            if (element == null) return;

            // 스케일 적용 (transform 사용)
            //element.style.scale = new StyleScale(new Scale(new Vector2(scale, scale)));

            // 폰트 크기 조정
            AdjustFontSizes(element, scale);
        }

        /// <summary>
        /// 폰트 크기 조정
        /// </summary>
        private void AdjustFontSizes(VisualElement element, float scale)
        {
            // 현재 요소가 Label이면 폰트 크기 조정
            if (element is Label label)
            {
                var currentSize = label.style.fontSize.value.value;
                label.style.fontSize = new StyleLength(new Length(currentSize * scale));
            }

            // 모든 자식 요소에 대해 재귀적으로 처리
            foreach (var child in element.Children())
            {
                AdjustFontSizes(child, scale);
            }
        }
    }
}
