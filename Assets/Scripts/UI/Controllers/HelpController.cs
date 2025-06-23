using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.Controllers
{
    /// <summary>
    /// 도움말 UI를 제어하는 컨트롤러 (페이지 전환 애니메이션 위치 문제 수정)
    /// </summary>
    public class HelpController : MonoBehaviour
    {
        // UI 요소
        private VisualElement root;
        private VisualElement helpScreen;
        private ScrollView helpContent;
        private VisualElement pageIndicator;
        private Button prevButton;
        private Button nextButton;
        private Label pageNumberLabel;

        // 도움말 페이지 데이터
        private List<HelpPage> helpPages;
        private int currentPageIndex = 0;

        // 이벤트
        public event Action<int> OnPageChanged;

        /// <summary>
        /// 도움말 페이지 데이터 클래스
        /// </summary>
        [Serializable]
        public class HelpPage
        {
            public string title;
            public string content;
            public Texture2D image;
            public string imageDescription;
            public List<string> bulletPoints;
        }

        /// <summary>
        /// 컨트롤러 초기화
        /// </summary>
        public void Initialize(VisualElement rootElement)
        {
            try
            {
                root = rootElement;

                FindUIElements();
                SetupHelpPages();
                SetupEventHandlers();

                Debug.Log("[HelpController] 초기화 완료");
            }
            catch (Exception e)
            {
                Debug.LogError($"[HelpController] 초기화 오류: {e.Message}");
            }
        }

        /// <summary>
        /// UI 요소 찾기
        /// </summary>
        private void FindUIElements()
        {
            helpScreen = root?.Q<VisualElement>("help-screen");
            if (helpScreen == null)
            {
                Debug.LogError("[HelpController] help-screen을 찾을 수 없습니다!");
                return;
            }

            helpContent = helpScreen.Q<ScrollView>("help-content");
            pageIndicator = helpScreen.Q<VisualElement>("page-indicator");
            prevButton = helpScreen.Q<Button>("prev-button");
            nextButton = helpScreen.Q<Button>("next-button");
            pageNumberLabel = helpScreen.Q<Label>("page-number");
        }

        /// <summary>
        /// 도움말 페이지 설정
        /// </summary>
        private void SetupHelpPages()
        {
            helpPages = new List<HelpPage>
            {
                new HelpPage
                {
                    title = "EROOM에 오신 것을 환영합니다",
                    content = "당신은 이제 흥미진진한 방탈출의 세계로 들어섰습니다. " +
                              "당신이 원하는 구도의 방탈출 맵을 직접 만들 수도있고, " +
                              "다른 사용자가 만든 멋지고 다양한 맵들을 체험해볼 수 있습니다.",
                    bulletPoints = new List<string>
                    {
                        "무한히 많아지는 다양한 방탈출 맵들",
                        "각기 다른 테마와 난이도의 퍼즐",
                        "단서를 찾고 수수께끼를 해결하세요",
                        "상상의 나래를 펼쳐 그 무엇이던 만들어보세요"
                    }
                },
                new HelpPage
                {
                    title = "룸 입장하기",
                    content = "각 방은 고유한 테마와 비밀을 품고 있습니다. " +
                              "신중하게 선택하고, 준비가 되면 문을 열어보세요.",
                    bulletPoints = new List<string>
                    {
                        "방 목록에서 흥미로운 룸을 선택합니다",
                        "방의 난이도와 설명을 주의깊게 읽어보세요",
                        "입장 버튼을 눌러 방탈출을 시작합니다",
                        "ESC 키로 언제든 일시정지할 수 있습니다"
                    }
                },
                new HelpPage
                {
                    title = "게임 플레이 조작 방법",
                    content = "훌륭한 탐정이 되기 위한 기본 조작법입니다.",
                    bulletPoints = new List<string>
                    {
                        "이동: WASD 또는 방향키로 조심스럽게 이동",
                        "조사: 왼클릭 혹은 우클릭",
                        "시선: 마우스로 주변을 둘러보기"
                    }
                },
                new HelpPage
                {
                    title = "에디터 조작 방법",
                    content = "훌륭한 맵을 제작하기 위한 기본 조작법입니다.",
                    bulletPoints = new List<string>
                    {
                        "이동: WASD 또는 방향키로 이동",
                        "물체: R로 회전, 스크롤로 스케일 조정, 왼클릭으로 설치, 우클릭으로 취소",
                        "UI: Q로 UI 토글"
                    }
                },
                new HelpPage
                {
                    title = "크레딧",
                    content = "크레딧은 EROOM에서의 화폐입니다.",
                    bulletPoints = new List<string>
                    {
                        "자신이 만든 룸이 좋아요를 1000개 이상 받을 시 50크레딧을 지급 받습니다",
                        "이후 좋아요 500개당 10 크레딧을 무한으로 지급 받습니다",
                        "이벤트와 출석체크로도 크레딧을 얻을 수 있습니다",
                        "크레딧은 유료 모델을 이용하거나 프로필을 멋지게 꾸밀때 사용할 수 있습니다",
                        "* 추후 방카드도 꾸밀 수 있을 예정입니다",
                        "** 최초 좋아요 1000개는 방 생성우 7일간만 유효합니다"
                    }
                },
                new HelpPage
                {
                    title = "탐정들의 질문",
                    content = "자주 묻는 질문과 답변을 정리했습니다.",
                    bulletPoints = new List<string>
                    {
                        "Q: 막혔어요! → A: 조금 더 쉬운 난이도의 방부터 차근차근 도전해 보세요",
                        "Q: 저장은 어떻게 하나요? → A: 시간제한이 있기때문에 나갈경우 게임은 바로 종료됩니다",
                        "Q: 시간 제한이 있나요? → A: 대부분의 방은 제한이 있지만 일부는 없을 수 있습니다",
                        "Q: 같은 방을 다시 플레이할 수 있나요? → A: 물론입니다. 다른 해법을 찾아보세요",
                        "Q: 내가 만든 방을 수정할 수 있나요? → A: 언제든지 수정하고 개선할 수 있습니다"
                    }
                }
            };
        }

        /// <summary>
        /// 이벤트 핸들러 설정
        /// </summary>
        private void SetupEventHandlers()
        {
            try
            {
                if (prevButton != null)
                {
                    prevButton.clicked += ShowPreviousPage;
                }

                if (nextButton != null)
                {
                    nextButton.clicked += ShowNextPage;
                }

                // 키보드 네비게이션
                SetupKeyboardNavigation();
            }
            catch (Exception e)
            {
                Debug.LogError($"[HelpController] 이벤트 핸들러 설정 오류: {e.Message}");
            }
        }

        private void SetupKeyboardNavigation()
        {
            if (helpScreen == null) return;

            // 키보드 이벤트
            helpScreen.RegisterCallback<KeyDownEvent>(evt =>
            {
                try
                {
                    if (evt.keyCode == KeyCode.LeftArrow)
                    {
                        ShowPreviousPage();
                        evt.StopPropagation();
                    }
                    else if (evt.keyCode == KeyCode.RightArrow)
                    {
                        ShowNextPage();
                        evt.StopPropagation();
                    }
                }
                catch (Exception e)
                {
                    Debug.LogError($"[HelpController] 키보드 네비게이션 오류: {e.Message}");
                }
            }, TrickleDown.TrickleDown);

            // helpScreen이 포커스를 받을 수 있도록 설정
            helpScreen.focusable = true;
            helpScreen.RegisterCallback<AttachToPanelEvent>(evt => { helpScreen.Focus(); });
        }

        /// <summary>
        /// 첫 페이지 표시
        /// </summary>
        public void ShowFirstPage()
        {
            try
            {
                currentPageIndex = 0;
                ShowPage(currentPageIndex);

                // helpScreen에 포커스 주기
                helpScreen?.Focus();
            }
            catch (Exception e)
            {
                Debug.LogError($"[HelpController] 첫 페이지 표시 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 특정 페이지 표시
        /// </summary>
        private void ShowPage(int pageIndex)
        {
            if (helpContent == null || pageIndex < 0 || pageIndex >= helpPages.Count)
                return;

            try
            {
                // ScrollView의 스크롤 위치를 맨 위로 초기화
                helpContent.scrollOffset = Vector2.zero;
                helpContent.Clear();

                var page = helpPages[pageIndex];

                // 제목
                var titleLabel = new Label(page.title);
                titleLabel.AddToClassList("help-title");
                helpContent.Add(titleLabel);

                // 내용
                if (!string.IsNullOrEmpty(page.content))
                {
                    var contentLabel = new Label(page.content);
                    contentLabel.AddToClassList("help-content-text");
                    helpContent.Add(contentLabel);
                }

                // 이미지 (있는 경우)
                if (page.image != null)
                {
                    AddImageSection(page);
                }

                // 불릿 포인트
                if (page.bulletPoints != null && page.bulletPoints.Count > 0)
                {
                    AddBulletPointsSection(page.bulletPoints);
                }

                // 페이지 인디케이터 업데이트
                UpdatePageIndicator();

                // 버튼 상태 업데이트
                UpdateNavigationButtons();

                // 페이지 전환 애니메이션 (위치 문제 수정)
                PlayPageTransition();

                // 이벤트 발생
                OnPageChanged?.Invoke(pageIndex);
            }
            catch (Exception e)
            {
                Debug.LogError($"[HelpController] 페이지 표시 오류: {e.Message}");
            }
        }

        private void AddImageSection(HelpPage page)
        {
            var imageElement = new VisualElement();
            imageElement.AddToClassList("help-image");
            imageElement.style.backgroundImage = new StyleBackground(page.image);
            helpContent.Add(imageElement);

            if (!string.IsNullOrEmpty(page.imageDescription))
            {
                var imageDesc = new Label(page.imageDescription);
                imageDesc.AddToClassList("image-description");
                helpContent.Add(imageDesc);
            }
        }

        private void AddBulletPointsSection(List<string> bulletPoints)
        {
            var bulletContainer = new VisualElement();
            bulletContainer.AddToClassList("bullet-container");

            foreach (var bullet in bulletPoints)
            {
                var bulletItem = new Label($"• {bullet}");
                bulletItem.AddToClassList("bullet-item");
                bulletContainer.Add(bulletItem);
            }

            helpContent.Add(bulletContainer);
        }

        /// <summary>
        /// 이전 페이지 표시
        /// </summary>
        private void ShowPreviousPage()
        {
            try
            {
                if (currentPageIndex > 0)
                {
                    currentPageIndex--;
                    ShowPage(currentPageIndex);
                    Debug.Log($"[HelpController] 이전 페이지로 이동: {currentPageIndex + 1}/{helpPages.Count}");
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[HelpController] 이전 페이지 표시 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 다음 페이지 표시
        /// </summary>
        private void ShowNextPage()
        {
            try
            {
                if (currentPageIndex < helpPages.Count - 1)
                {
                    currentPageIndex++;
                    ShowPage(currentPageIndex);
                    Debug.Log($"[HelpController] 다음 페이지로 이동: {currentPageIndex + 1}/{helpPages.Count}");
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[HelpController] 다음 페이지 표시 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 페이지 인디케이터 업데이트
        /// </summary>
        private void UpdatePageIndicator()
        {
            try
            {
                if (pageNumberLabel != null)
                {
                    pageNumberLabel.text = $"{currentPageIndex + 1} / {helpPages.Count}";
                }

                if (pageIndicator != null)
                {
                    pageIndicator.Clear();

                    for (int i = 0; i < helpPages.Count; i++)
                    {
                        var dot = new VisualElement();
                        dot.AddToClassList("page-dot");

                        if (i == currentPageIndex)
                        {
                            dot.AddToClassList("active");
                        }

                        int pageIndex = i; // 클로저를 위한 복사
                        dot.RegisterCallback<ClickEvent>(evt =>
                        {
                            try
                            {
                                currentPageIndex = pageIndex;
                                ShowPage(currentPageIndex);
                            }
                            catch (Exception e)
                            {
                                Debug.LogError($"[HelpController] 페이지 인디케이터 클릭 오류: {e.Message}");
                            }
                        });

                        pageIndicator.Add(dot);
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[HelpController] 페이지 인디케이터 업데이트 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 네비게이션 버튼 상태 업데이트
        /// </summary>
        private void UpdateNavigationButtons()
        {
            try
            {
                if (prevButton != null)
                {
                    prevButton.SetEnabled(currentPageIndex > 0);
                    prevButton.style.opacity = currentPageIndex > 0 ? 1f : 0.3f;
                }

                if (nextButton != null)
                {
                    nextButton.SetEnabled(currentPageIndex < helpPages.Count - 1);
                    nextButton.style.opacity = currentPageIndex < helpPages.Count - 1 ? 1f : 0.3f;
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[HelpController] 네비게이션 버튼 업데이트 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 페이지 전환 애니메이션 (위치 문제 수정)
        /// </summary>
        private void PlayPageTransition()
        {
            if (helpContent == null) return;

            // 즉시 최종 위치로 설정 후 페이드인만 적용
            helpContent.style.translate = new Translate(0, 0, 0);
            helpContent.style.opacity = 0;

            // Schedule를 사용하여 페이드인
            helpContent.schedule.Execute(() => { helpContent.style.opacity = 1; }).StartingIn(50);
        }

        /// <summary>
        /// 특정 주제로 이동
        /// </summary>
        public void NavigateToTopic(string topic)
        {
            try
            {
                for (int i = 0; i < helpPages.Count; i++)
                {
                    if (helpPages[i].title.Contains(topic))
                    {
                        currentPageIndex = i;
                        ShowPage(currentPageIndex);
                        break;
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[HelpController] 주제 네비게이션 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 도움말 초기화
        /// </summary>
        public void ResetHelp()
        {
            try
            {
                currentPageIndex = 0;
                ShowPage(0);
            }
            catch (Exception e)
            {
                Debug.LogError($"[HelpController] 도움말 초기화 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 페이지 검색 기능
        /// </summary>
        public void SearchInPages(string keyword)
        {
            if (string.IsNullOrEmpty(keyword)) return;

            try
            {
                keyword = keyword.ToLower();

                for (int i = 0; i < helpPages.Count; i++)
                {
                    var page = helpPages[i];

                    // 제목에서 검색
                    if (page.title.ToLower().Contains(keyword))
                    {
                        currentPageIndex = i;
                        ShowPage(currentPageIndex);
                        return;
                    }

                    // 내용에서 검색
                    if (!string.IsNullOrEmpty(page.content) && page.content.ToLower().Contains(keyword))
                    {
                        currentPageIndex = i;
                        ShowPage(currentPageIndex);
                        return;
                    }

                    // 불릿 포인트에서 검색
                    if (page.bulletPoints != null)
                    {
                        foreach (var bullet in page.bulletPoints)
                        {
                            if (bullet.ToLower().Contains(keyword))
                            {
                                currentPageIndex = i;
                                ShowPage(currentPageIndex);
                                return;
                            }
                        }
                    }
                }

                Debug.Log($"[HelpController] '{keyword}' 검색 결과 없음");
            }
            catch (Exception e)
            {
                Debug.LogError($"[HelpController] 페이지 검색 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 페이지 북마크 기능
        /// </summary>
        public void BookmarkCurrentPage()
        {
            try
            {
                PlayerPrefs.SetInt("HelpController_Bookmark", currentPageIndex);
                Debug.Log($"[HelpController] 페이지 {currentPageIndex + 1} 북마크됨");
            }
            catch (Exception e)
            {
                Debug.LogError($"[HelpController] 북마크 저장 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 북마크된 페이지로 이동
        /// </summary>
        public void GoToBookmark()
        {
            try
            {
                if (PlayerPrefs.HasKey("HelpController_Bookmark"))
                {
                    int bookmarkedPage = PlayerPrefs.GetInt("HelpController_Bookmark");
                    if (bookmarkedPage >= 0 && bookmarkedPage < helpPages.Count)
                    {
                        currentPageIndex = bookmarkedPage;
                        ShowPage(currentPageIndex);
                        Debug.Log($"[HelpController] 북마크된 페이지 {bookmarkedPage + 1}로 이동");
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[HelpController] 북마크 이동 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 읽기 진행상황 저장
        /// </summary>
        public void SaveReadingProgress()
        {
            try
            {
                PlayerPrefs.SetInt("HelpController_ReadProgress", currentPageIndex);
            }
            catch (Exception e)
            {
                Debug.LogError($"[HelpController] 읽기 진행상황 저장 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 읽기 진행상황 복원
        /// </summary>
        public void RestoreReadingProgress()
        {
            try
            {
                if (PlayerPrefs.HasKey("HelpController_ReadProgress"))
                {
                    currentPageIndex = PlayerPrefs.GetInt("HelpController_ReadProgress");
                    ShowPage(currentPageIndex);
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[HelpController] 읽기 진행상황 복원 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 현재 페이지 정보 가져오기
        /// </summary>
        public HelpPage GetCurrentPage()
        {
            if (currentPageIndex >= 0 && currentPageIndex < helpPages.Count)
            {
                return helpPages[currentPageIndex];
            }

            return null;
        }

        /// <summary>
        /// 전체 페이지 수 가져오기
        /// </summary>
        public int GetTotalPageCount()
        {
            return helpPages?.Count ?? 0;
        }

        /// <summary>
        /// 현재 페이지 인덱스 가져오기
        /// </summary>
        public int GetCurrentPageIndex()
        {
            return currentPageIndex;
        }

        /// <summary>
        /// 특정 페이지로 직접 이동
        /// </summary>
        public void GoToPage(int pageIndex)
        {
            try
            {
                if (pageIndex >= 0 && pageIndex < helpPages.Count)
                {
                    currentPageIndex = pageIndex;
                    ShowPage(currentPageIndex);
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[HelpController] 페이지 이동 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 페이지 진행률 가져오기
        /// </summary>
        public float GetReadingProgress()
        {
            return helpPages.Count > 0 ? (float)(currentPageIndex + 1) / helpPages.Count : 0f;
        }

        private void OnDestroy()
        {
            try
            {
                // 코루틴 정리
                StopAllCoroutines();

                // 리소스 정리
                helpPages?.Clear();
            }
            catch (Exception e)
            {
                Debug.LogError($"[HelpController] 정리 오류: {e.Message}");
            }
        }
    }
}