using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.Controllers
{
    /// <summary>
    /// 도움말 UI를 제어하는 컨트롤러 - Mystery Theme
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
            root = rootElement;

            FindUIElements();
            SetupHelpPages();
            SetupEventHandlers();

            Debug.Log("[HelpController] 초기화 완료");
        }

        /// <summary>
        /// UI 요소 찾기 (수정됨)
        /// </summary>
        private void FindUIElements()
        {
            helpScreen = root.Q<VisualElement>("help-screen");
            if (helpScreen == null)
            {
                Debug.LogError("[HelpController] help-screen을 찾을 수 없습니다!");
                return;
            }

            // Q<VisualElement> -> Q<ScrollView> 로 변경
            helpContent = helpScreen.Q<ScrollView>("help-content");
            pageIndicator = helpScreen.Q<VisualElement>("page-indicator");
            prevButton = helpScreen.Q<Button>("prev-button");
            nextButton = helpScreen.Q<Button>("next-button");
            pageNumberLabel = helpScreen.Q<Label>("page-number");
        }

        /// <summary>
        /// 도움말 페이지 설정 - Mystery Theme
        /// </summary>
        private void SetupHelpPages()
        {
            helpPages = new List<HelpPage>
            {
                new HelpPage
                {
                    title = "🕵️ EROOM에 오신 것을 환영합니다",
                    content = "당신은 이제 미스터리한 방탈출의 세계로 들어섰습니다. " +
                              "각 방은 숨겨진 비밀과 수수께끼로 가득 차 있으며, " +
                              "오직 예리한 관찰력과 추리력만이 당신을 탈출로 이끌 것입니다.",
                    bulletPoints = new List<string>
                    {
                        "수백 개의 미스터리한 방들",
                        "각기 다른 테마와 난이도의 퍼즐",
                        "단서를 찾고 수수께끼를 해결하세요",
                        "혼자 또는 동료 탐정들과 함께"
                    }
                },
                new HelpPage
                {
                    title = "🚪 미스터리 입장하기",
                    content = "각 방은 고유한 이야기와 비밀을 품고 있습니다. " +
                              "신중하게 선택하고, 준비가 되면 문을 열어보세요.",
                    bulletPoints = new List<string>
                    {
                        "방 목록에서 흥미로운 미스터리를 선택합니다",
                        "방의 난이도와 설명을 주의깊게 읽어보세요",
                        "'입장' 버튼을 눌러 조사를 시작합니다",
                        "ESC 키로 언제든 일시정지할 수 있습니다"
                    }
                },
                new HelpPage
                {
                    title = "🔍 조사 방법",
                    content = "훌륭한 탐정이 되기 위한 기본 조작법입니다.",
                    bulletPoints = new List<string>
                    {
                        "이동: WASD 또는 방향키로 조심스럽게 이동",
                        "조사: E 키 또는 클릭으로 물건 조사",
                        "수첩: TAB 키로 발견한 단서 확인",
                        "단서: H 키로 막혔을 때 힌트 요청",
                        "시선: 마우스로 주변을 둘러보기",
                        "달리기: Shift를 누르고 이동 (소리에 주의)"
                    }
                },
                new HelpPage
                {
                    title = "🧩 수수께끼 해결 비법",
                    content = "미스터리를 풀어내는 탐정의 지혜를 공유합니다.",
                    bulletPoints = new List<string>
                    {
                        "모든 것을 의심하세요 - 평범해 보이는 물건도 단서가 될 수 있습니다",
                        "패턴을 찾으세요 - 숫자, 기호, 색상의 반복에 주목",
                        "메모하세요 - 발견한 모든 정보를 기록하고 연결점을 찾으세요",
                        "다른 관점으로 보세요 - 때로는 뒤로 물러서서 전체를 봐야 합니다",
                        "논리적으로 추리하세요 - 모든 퍼즐에는 합리적인 해답이 있습니다"
                    }
                },
                new HelpPage
                {
                    title = "🏗️ 미스터리 제작하기",
                    content = "당신만의 미스터리한 방을 만들어 다른 탐정들에게 도전장을 내밀어보세요.",
                    bulletPoints = new List<string>
                    {
                        "'방 만들기'를 선택하여 제작을 시작합니다",
                        "흥미로운 배경 스토리를 구상하세요",
                        "적절한 난이도의 퍼즐을 배치합니다",
                        "분위기에 맞는 오브젝트와 단서를 숨깁니다",
                        "테스트 플레이로 완성도를 확인한 후 공개합니다"
                    }
                },
                new HelpPage
                {
                    title = "💰 탐정 도구와 보상",
                    content = "성공적인 조사는 보상으로 이어집니다. 크레딧을 모아 더 나은 탐정이 되세요.",
                    bulletPoints = new List<string>
                    {
                        "미스터리 해결 시 크레딧을 획득합니다",
                        "난이도가 높을수록 더 많은 보상을 받습니다",
                        "빠른 시간 내 해결하면 보너스를 받습니다",
                        "크레딧으로 특별한 조사 도구를 구매할 수 있습니다",
                        "희귀한 테마와 특별한 방을 잠금 해제하세요"
                    }
                },
                new HelpPage
                {
                    title = "👥 협동 조사",
                    content = "때로는 혼자보다 함께할 때 더 많은 것을 발견할 수 있습니다.",
                    bulletPoints = new List<string>
                    {
                        "최대 4명의 탐정이 함께 조사할 수 있습니다",
                        "각자 다른 구역을 맡아 효율적으로 수색하세요",
                        "발견한 단서는 즉시 공유됩니다",
                        "음성 채팅으로 실시간 의견을 나누세요",
                        "모든 탐정이 탈출해야 미션이 완료됩니다"
                    }
                },
                new HelpPage
                {
                    title = "❓ 탐정들의 질문",
                    content = "자주 묻는 질문과 답변을 정리했습니다.",
                    bulletPoints = new List<string>
                    {
                        "Q: 막혔어요! → A: H키로 힌트를 요청하거나 다른 곳을 조사해보세요",
                        "Q: 저장은 어떻게 하나요? → A: 자동으로 진행상황이 저장됩니다",
                        "Q: 시간 제한이 있나요? → A: 대부분의 방은 제한이 없지만 일부는 있을 수 있습니다",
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
            if (prevButton != null)
            {
                prevButton.clicked += ShowPreviousPage;
            }

            if (nextButton != null)
            {
                nextButton.clicked += ShowNextPage;
            }

            // 키보드 네비게이션
            helpScreen?.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode == KeyCode.LeftArrow)
                {
                    ShowPreviousPage();
                }
                else if (evt.keyCode == KeyCode.RightArrow)
                {
                    ShowNextPage();
                }
            });
        }

        /// <summary>
        /// 첫 페이지 표시
        /// </summary>
        public void ShowFirstPage()
        {
            currentPageIndex = 0;
            ShowPage(currentPageIndex);
        }

        /// <summary>
        /// 특정 페이지 표시
        /// </summary>
        private void ShowPage(int pageIndex)
        {
            if (helpContent == null || pageIndex < 0 || pageIndex >= helpPages.Count)
                return;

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

            // 불릿 포인트
            if (page.bulletPoints != null && page.bulletPoints.Count > 0)
            {
                var bulletContainer = new VisualElement();
                bulletContainer.AddToClassList("bullet-container");

                foreach (var bullet in page.bulletPoints)
                {
                    var bulletItem = new Label($"• {bullet}");
                    bulletItem.AddToClassList("bullet-item");
                    bulletContainer.Add(bulletItem);
                }

                helpContent.Add(bulletContainer);
            }

            // 페이지 인디케이터 업데이트
            UpdatePageIndicator();

            // 버튼 상태 업데이트
            UpdateNavigationButtons();

            // 페이지 전환 애니메이션
            PlayPageTransition();

            // 이벤트 발생
            OnPageChanged?.Invoke(pageIndex);
        }

        /// <summary>
        /// 이전 페이지 표시
        /// </summary>
        private void ShowPreviousPage()
        {
            if (currentPageIndex > 0)
            {
                currentPageIndex--;
                ShowPage(currentPageIndex);
                Debug.Log($"[HelpController] 이전 페이지로 이동: {currentPageIndex + 1}/{helpPages.Count}");
            }
        }

        /// <summary>
        /// 다음 페이지 표시
        /// </summary>
        private void ShowNextPage()
        {
            if (currentPageIndex < helpPages.Count - 1)
            {
                currentPageIndex++;
                ShowPage(currentPageIndex);
                Debug.Log($"[HelpController] 다음 페이지로 이동: {currentPageIndex + 1}/{helpPages.Count}");
            }
        }

        /// <summary>
        /// 페이지 인디케이터 업데이트
        /// </summary>
        private void UpdatePageIndicator()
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
                        currentPageIndex = pageIndex;
                        ShowPage(currentPageIndex);
                    });

                    pageIndicator.Add(dot);
                }
            }
        }

        /// <summary>
        /// 네비게이션 버튼 상태 업데이트
        /// </summary>
        private void UpdateNavigationButtons()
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

        /// <summary>
        /// 페이지 전환 애니메이션 - Mystery Theme
        /// </summary>
        private void PlayPageTransition()
        {
            if (helpContent == null) return;

            // 부드러운 페이드 인 애니메이션
            helpContent.style.opacity = 0;
            helpContent.style.translate = new Translate(10, 0, 0);

            helpContent.schedule.Execute(() =>
            {
                helpContent.style.opacity = 1;
                helpContent.style.translate = new Translate(0, 0, 0);
            }).StartingIn(50);
        }

        /// <summary>
        /// 특정 주제로 이동
        /// </summary>
        public void NavigateToTopic(string topic)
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

        /// <summary>
        /// 도움말 초기화
        /// </summary>
        public void ResetHelp()
        {
            currentPageIndex = 0;
            ShowPage(0);
        }
    }
}