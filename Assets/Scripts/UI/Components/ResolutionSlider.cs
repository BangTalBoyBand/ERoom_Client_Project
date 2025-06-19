using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.Components
{
    /// <summary>
    /// 해상도 슬라이더 커스텀 컨트롤
    /// </summary>
    public class ResolutionSlider : VisualElement
    {
        // 해상도 정의
        private readonly List<Resolution> resolutions = new List<Resolution>()
        {
            new Resolution("SD", 1280, 720),    // 0%
            new Resolution("HD", 1366, 768),    // 25%
            new Resolution("FHD", 1920, 1080),  // 50% (기본값)
            new Resolution("QHD", 2560, 1440),  // 75%
            new Resolution("4K", 3840, 2160)    // 100%
        };

        // UI 요소
        private VisualElement sliderTrack;
        private VisualElement sliderHandle;
        private Label currentResolutionLabel;
        private List<VisualElement> marks = new List<VisualElement>();

        // 상태
        private int currentIndex = 2; // FHD 기본값
        private bool isDragging = false;
        private float lastX;

        // 이벤트
        public event Action<Resolution> OnResolutionChanged;

        /// <summary>
        /// 생성자
        /// </summary>
        public ResolutionSlider()
        {
            // 슬라이더 클래스 추가
            AddToClassList("resolution-slider");

            // UI 구성
            BuildUI();
            RegisterCallbacks();

            // 초기 해상도 확인 및 설정
            DetectCurrentResolution();
        }

        /// <summary>
        /// 현재 화면 해상도 감지하여 슬라이더 위치 설정
        /// </summary>
        private void DetectCurrentResolution()
        {
            int currentWidth = Screen.width;
            int currentHeight = Screen.height;

            // 가장 가까운 해상도 찾기
            int bestMatchIndex = 2; // 기본값 (FHD)
            int minDifference = int.MaxValue;

            for (int i = 0; i < resolutions.Count; i++)
            {
                var res = resolutions[i];
                int difference = Math.Abs(res.width - currentWidth) + Math.Abs(res.height - currentHeight);

                if (difference < minDifference)
                {
                    minDifference = difference;
                    bestMatchIndex = i;
                }
            }

            // 현재 인덱스 업데이트
            SetResolution(bestMatchIndex);
        }

        /// <summary>
        /// UI 구성
        /// </summary>
        private void BuildUI()
        {
            // 트랙 생성
            sliderTrack = new VisualElement { name = "slider-track" };
            sliderTrack.AddToClassList("slider-track");
            Add(sliderTrack);

            // 마크 포인트 생성
            for (int i = 0; i < resolutions.Count; i++)
            {
                float percent = i / (float)(resolutions.Count - 1);
                var mark = CreateMark(i, percent);
                marks.Add(mark);
                Add(mark);

                // 레이블 추가
                var label = new Label(resolutions[i].name);
                label.AddToClassList("resolution-label");
                label.style.left = new Length(percent * 100, LengthUnit.Percent);
                Add(label);
            }

            // 핸들 생성
            sliderHandle = new VisualElement { name = "slider-handle" };
            sliderHandle.AddToClassList("slider-handle");

            // 호버 효과 추가 (CSS 커서 속성 대신 사용)
            sliderHandle.RegisterCallback<MouseEnterEvent>(_ => {
                sliderHandle.AddToClassList("hovered");
            });

            sliderHandle.RegisterCallback<MouseLeaveEvent>(_ => {
                sliderHandle.RemoveFromClassList("hovered");
            });

            Add(sliderHandle);

            // 현재 해상도 표시 레이블
            currentResolutionLabel = new Label();
            currentResolutionLabel.AddToClassList("current-resolution");
            Add(currentResolutionLabel);

            // 초기 위치 설정 (FHD)
            UpdateHandlePosition(currentIndex);
            UpdateCurrentResolutionLabel();

            // 활성 마크에 글로우 효과 추가
            Color glowColor = new Color(0.54f, 0.71f, 0.69f, 0.7f); // primary-color와 유사
            UI.Utils.UIEffects.AddGlowEffect(marks[currentIndex], glowColor, 0.7f);
        }

        /// <summary>
        /// 마크 생성
        /// </summary>
        private VisualElement CreateMark(int index, float percent)
        {
            var mark = new VisualElement();
            mark.AddToClassList("resolution-mark");
            mark.style.left = new Length(percent * 100, LengthUnit.Percent);

            if (index == currentIndex)
                mark.AddToClassList("active");

            int markIndex = index; // 클로저 내에서 사용하기 위한 복사

            // 마크에 호버 효과 추가 (CSS 커서 속성 대신 사용)
            mark.RegisterCallback<MouseEnterEvent>(_ => {
                mark.AddToClassList("hovered");
            });

            mark.RegisterCallback<MouseLeaveEvent>(_ => {
                mark.RemoveFromClassList("hovered");
            });

            // 마크 클릭 시 해상도 설정
            mark.RegisterCallback<MouseDownEvent>(_ => {
                SetResolution(markIndex);
                // 슬라이더 핸들을 바로 마크 위치로 이동
                UpdateHandlePosition(markIndex);
            });

            return mark;
        }

        /// <summary>
        /// 레이아웃 변경 시 핸들 위치 조정
        /// </summary>
        protected override void ExecuteDefaultAction(EventBase evt)
        {
            base.ExecuteDefaultAction(evt);

            if (evt is GeometryChangedEvent && sliderHandle != null)
            {
                // 레이아웃 변경 시 핸들 위치 재조정
                schedule.Execute(() => UpdateHandlePosition(currentIndex));
            }
        }

        /// <summary>
        /// 이벤트 등록
        /// </summary>
        private void RegisterCallbacks()
        {
            // 마우스 다운 이벤트
            sliderHandle.RegisterCallback<MouseDownEvent>(OnMouseDown);
            this.RegisterCallback<MouseMoveEvent>(OnMouseMove);
            this.RegisterCallback<MouseUpEvent>(OnMouseUp);
        }

        /// <summary>
        /// 마우스 다운 처리
        /// </summary>
        private void OnMouseDown(MouseDownEvent evt)
        {
            isDragging = true;
            lastX = evt.localMousePosition.x;
            sliderHandle.CaptureMouse();
            evt.StopPropagation();
        }

        /// <summary>
        /// 마우스 이동 처리
        /// </summary>
        private void OnMouseMove(MouseMoveEvent evt)
        {
            if (!isDragging) return;

            // 마우스 위치 기준으로 슬라이더 상의 위치 계산
            float mouseX = evt.localMousePosition.x;
            float sliderWidth = this.layout.width;
            float percent = Mathf.Clamp(mouseX / sliderWidth, 0, 1);

            // 가장 가까운 마크 찾기
            int closestMarkIndex = FindClosestMarkIndex(percent);

            // 가장 가까운 마크로 핸들 이동 및 해당 마크 활성화
            if (closestMarkIndex != currentIndex)
            {
                // 이전 마크 비활성화
                marks[currentIndex].RemoveFromClassList("active");

                // 새 마크 활성화
                marks[closestMarkIndex].AddToClassList("active");
                currentIndex = closestMarkIndex;

                // 핸들 이동
                UpdateHandlePosition(closestMarkIndex);

                // 현재 해상도 레이블 업데이트
                UpdateCurrentResolutionLabel();
            }

            evt.StopPropagation();
            lastX = mouseX; // 마지막 위치 업데이트
        }

        /// <summary>
        /// 마우스 업 처리
        /// </summary>
        private void OnMouseUp(MouseUpEvent evt)
        {
            if (!isDragging) return;

            isDragging = false;
            sliderHandle.ReleaseMouse();

            // 현재 위치에서 가장 가까운 마크 찾기
            float percent = sliderHandle.style.left.value.value / this.layout.width;
            int newIndex = FindClosestMarkIndex(percent);

            SetResolution(newIndex);
            evt.StopPropagation();
        }

        /// <summary>
        /// 가장 가까운 마크 인덱스 찾기
        /// </summary>
        private int FindClosestMarkIndex(float percent)
        {
            float minDistance = float.MaxValue;
            int closestIndex = currentIndex;

            for (int i = 0; i < resolutions.Count; i++)
            {
                float markPercent = i / (float)(resolutions.Count - 1);
                float distance = Mathf.Abs(percent - markPercent);

                if (distance < minDistance)
                {
                    minDistance = distance;
                    closestIndex = i;
                }
            }

            // 디버그 로그 추가
            Debug.Log($"[ResolutionSlider] 선택된 마크 인덱스: {closestIndex}, 위치: {percent * 100}%");
            return closestIndex;
        }

        /// <summary>
        /// 핸들 위치 업데이트
        /// </summary>
        private void UpdateHandlePosition(int index)
        {
            if (sliderHandle == null || resolutions.Count == 0) return;

            float percent = index / (float)(resolutions.Count - 1);

            // 핸들의 중앙이 마크 중앙에 위치하도록 퍼센트 기반 위치 사용
            sliderHandle.style.left = new Length(percent * 100, LengthUnit.Percent);

            // 핸들의 가운데가 마크와 일치하도록 위치 조정
            sliderHandle.style.translate = new StyleTranslate(new Translate(-50f, 0f, 0f));
        }

        /// <summary>
        /// 해상도 설정
        /// </summary>
        public void SetResolution(int index)
        {
            if (index == currentIndex) return;

            // 이전 마크에서 활성 클래스 제거 및 글로우 효과 제거
            marks[currentIndex].RemoveFromClassList("active");
            UI.Utils.UIEffects.RemoveGlowEffect(marks[currentIndex]);

            currentIndex = index;
            UpdateHandlePosition(currentIndex);
            UpdateCurrentResolutionLabel();

            // 새 마크에 활성 클래스 추가 및 글로우 효과 추가
            marks[currentIndex].AddToClassList("active");
            Color glowColor = new Color(0.54f, 0.71f, 0.69f, 0.7f); // primary-color와 유사
            UI.Utils.UIEffects.AddGlowEffect(marks[currentIndex], glowColor, 0.7f);

            // 이벤트 발생
            OnResolutionChanged?.Invoke(resolutions[currentIndex]);
        }

        /// <summary>
        /// 현재 해상도 레이블 업데이트
        /// </summary>
        private void UpdateCurrentResolutionLabel()
        {
            var resolution = resolutions[currentIndex];
            currentResolutionLabel.text = $"{resolution.name} ({resolution.width}x{resolution.height})";

            // 이벤트 발생 (선택 변경 시)
            OnResolutionChanged?.Invoke(resolution);
        }

        /// <summary>
        /// 해상도 구조체
        /// </summary>
        public struct Resolution
        {
            public string name;
            public int width;
            public int height;

            public Resolution(string name, int width, int height)
            {
                this.name = name;
                this.width = width;
                this.height = height;
            }

            public override string ToString() => $"{name} ({width}x{height})";
        }
    }
}
