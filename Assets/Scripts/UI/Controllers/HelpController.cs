using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace UI.Controllers
{
    /// <summary>
    /// 도움말 화면을 제어하는 컨트롤러
    /// </summary>
    public class HelpController : MonoBehaviour
    {
        // UI 요소
        private VisualElement root;
        private VisualElement helpScreen;
        private ScrollView helpContent;
        private Button prevButton;
        private Button nextButton;
        private Label pageNumber;
        private VisualElement pageIndicator;

        // 페이지 데이터
        private List<HelpPage> helpPages;
        private int currentPageIndex = 0;

        // 도움말 페이지 구조
        private class HelpPage
        {
            public string title;
            public string content;
            public string imagePath;
            public string imageDescription;
        }

        /// <summary>
        /// 컨트롤러 초기화
        /// </summary>
        public void Initialize(VisualElement rootElement)
        {
            root = rootElement;

            FindUIElements();
            CreateHelpPages();
            SetupEventHandlers();

            // 첫 페이지 표시
            ShowFirstPage();

            Debug.Log("[HelpController] 초기화 완료");
        }

        /// <summary>
        /// UI 요소 찾기
        /// </summary>
        private void FindUIElements()
        {
            helpScreen = root.Q<VisualElement>("help-screen");
            if (helpScreen == null)
            {
                Debug.LogError("[HelpController] help-screen을 찾을 수 없습니다!");
                return;
            }

            helpContent = helpScreen.Q<ScrollView>("help-content");
            prevButton = helpScreen.Q<Button>("prev-button");
            nextButton = helpScreen.Q<Button>("next-button");
            pageNumber = helpScreen.Q<Label>("page-number");
            pageIndicator = helpScreen.Q<VisualElement>("page-indicator");
        }

        /// <summary>
        /// 도움말 페이지 생성
        /// </summary>
        private void CreateHelpPages()
        {
            helpPages = new List<HelpPage>
            {
                new HelpPage
                {
                    title = "ERoom에 오신 것을 환영합니다!",
                    content = "ERoom은 창의적인 방탈출 게임을 만들고 플레이할 수 있는 플랫폼입니다.\n\n" +
                              "다양한 테마의 방을 탐험하고, 퍼즐을 풀며, 다른 플레이어들과 함께 즐겨보세요!",
                    imagePath = "Images/help_welcome",
                    imageDescription = "ERoom 메인 화면"
                },
                new HelpPage
                {
                    title = "방 둘러보기",
                    content = "메인 화면에서 다양한 방을 둘러볼 수 있습니다:\n\n" +
                              "• 테마별로 방을 필터링하세요\n" +
                              "• 난이도에 따라 선택하세요\n" +
                              "• 인기순, 최신순으로 정렬하세요\n" +
                              "• 마음에 드는 방을 클릭해 입장하세요",
                    imagePath = "Images/help_browse",
                    imageDescription = "방 목록 화면"
                },
                new HelpPage
                {
                    title = "방 만들기",
                    content = "나만의 방탈출 게임을 만들어보세요:\n\n" +
                              "1. '방 만들기' 버튼을 클릭하세요\n" +
                              "2. 방 제목과 설명을 입력하세요\n" +
                              "3. 테마와 난이도를 선택하세요\n" +
                              "4. 썸네일 이미지를 업로드하세요\n" +
                              "5. '방 생성' 버튼을 클릭하세요",
                    imagePath = "Images/help_create",
                    imageDescription = "방 만들기 화면"
                },
                new HelpPage
                {
                    title = "게임 플레이",
                    content = "방에 입장하면 다음과 같은 요소들을 만날 수 있습니다:\n\n" +
                              "• 숨겨진 단서 찾기\n" +
                              "• 퍼즐 해결하기\n" +
                              "• 아이템 수집 및 사용\n" +
                              "• 제한 시간 내 탈출하기",
                    imagePath = "Images/help_play",
                    imageDescription = "게임 플레이 화면"
                },
                new HelpPage
                {
                    title = "크레딧 시스템",
                    content = "크레딧을 사용해 더 많은 콘텐츠를 즐기세요:\n\n" +
                              "• 방을 클리어하면 크레딧 획득\n" +
                              "• 일일 보너스로 추가 크레딧\n" +
                              "• 상점에서 아이템 구매 가능\n" +
                              "• 특별한 테마 잠금 해제",
                    imagePath = "Images/help_credits",
                    imageDescription = "크레딧 상점"
                },
                new HelpPage
                {
                    title = "프로필 관리",
                    content = "프로필에서 당신의 진행 상황을 확인하세요:\n\n" +
                              "• 해결한 룸 수\n" +
                              "• 제작한 방 목록\n" +
                              "• 총 플레이 시간\n" +
                              "• 획득한 업적\n" +
                              "• 레벨 및 경험치",
                    imagePath = "Images/help_profile",
                    imageDescription = "프로필 화면"
                },
                new HelpPage
                {
                    title = "팁과 트릭",
                    content = "더 나은 게임 경험을 위한 팁:\n\n" +
                              "• 모든 곳을 클릭해보세요\n" +
                              "• 힌트를 잘 읽어보세요\n" +
                              "• 다른 플레이어의 리뷰를 참고하세요\n" +
                              "• 정기적으로 새로운 방을 확인하세요\n" +
                              "• 친구들과 함께 플레이하면 더 재미있어요!",
                    imagePath = "Images/help_tips",
                    imageDescription = "게임 팁"
                },
                new HelpPage
                {
                    title = "문의하기",
                    content = "도움이 필요하신가요?\n\n" +
                              "• 게임 내 버그 신고\n" +
                              "• 새로운 기능 제안\n" +
                              "• 커뮤니티 포럼 방문\n" +
                              "• 이메일: support@eroom.game\n\n" +
                              "즐거운 게임 되세요!",
                    imagePath = "Images/help_contact",
                    imageDescription = "문의하기"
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
        }

        /// <summary>
        /// 현재 페이지 표시
        /// </summary>
        private void ShowPage(int index)
        {
            // 인덱스 유효성 검사
            if (index < 0 || index >= helpPages.Count)
            {
                Debug.LogWarning($"[HelpController] 잘못된 페이지 인덱스: {index}");
                return;
            }

            currentPageIndex = index;
            var page = helpPages[index];

            if (helpContent != null)
            {
                helpContent.Clear();

                // 제목
                var titleLabel = new Label(page.title);
                titleLabel.AddToClassList("help-title");
                helpContent.Add(titleLabel);

                // 내용
                if (page.content.Contains("•"))
                {
                    // 불릿 포인트가 있는 경우
                    var lines = page.content.Split('\n');
                    foreach (var line in lines)
                    {
                        if (line.StartsWith("•"))
                        {
                            var bulletItem = new Label(line);
                            bulletItem.AddToClassList("bullet-item");
                            helpContent.Add(bulletItem);
                        }
                        else if (!string.IsNullOrWhiteSpace(line))
                        {
                            var textLabel = new Label(line);
                            textLabel.AddToClassList("help-content-text");
                            helpContent.Add(textLabel);
                        }
                    }
                }
                else
                {
                    // 일반 텍스트
                    var contentLabel = new Label(page.content);
                    contentLabel.AddToClassList("help-content-text");
                    helpContent.Add(contentLabel);
                }

                // 이미지 (있는 경우)
                if (!string.IsNullOrEmpty(page.imagePath))
                {
                    var image = new VisualElement();
                    image.AddToClassList("help-image");
                    // 실제 이미지 로드는 Resources.Load 등을 사용
                    helpContent.Add(image);

                    if (!string.IsNullOrEmpty(page.imageDescription))
                    {
                        var imageDesc = new Label(page.imageDescription);
                        imageDesc.AddToClassList("image-description");
                        helpContent.Add(imageDesc);
                    }
                }
            }

            UpdatePageIndicator();
            UpdateNavigationButtons();
        }

        /// <summary>
        /// 페이지 표시기 업데이트
        /// </summary>
        private void UpdatePageIndicator()
        {
            if (pageNumber != null)
            {
                pageNumber.text = $"{currentPageIndex + 1} / {helpPages.Count}";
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

                    int pageIndex = i;
                    dot.RegisterCallback<ClickEvent>(evt => ShowPage(pageIndex));

                    pageIndicator.Add(dot);
                }
            }
        }

        /// <summary>
        /// 네비게이션 버튼 상태 업데이트 (수정됨)
        /// </summary>
        private void UpdateNavigationButtons()
        {
            if (prevButton != null)
            {
                // 첫 페이지에서도 이전 버튼 활성화 (마지막 페이지로 순환)
                prevButton.SetEnabled(true);
                prevButton.style.opacity = 1f;
            }

            if (nextButton != null)
            {
                // 마지막 페이지에서도 다음 버튼 활성화 (첫 페이지로 순환)
                nextButton.SetEnabled(true);
                nextButton.style.opacity = 1f;
            }
        }

        /// <summary>
        /// 이전 페이지 표시 (수정됨)
        /// </summary>
        public void ShowPreviousPage()
        {
            if (currentPageIndex > 0)
            {
                ShowPage(currentPageIndex - 1);
            }
            else
            {
                // 첫 페이지에서 이전 버튼 클릭 시 마지막 페이지로
                ShowPage(helpPages.Count - 1);
            }
        }

        /// <summary>
        /// 다음 페이지 표시 (수정됨)
        /// </summary>
        public void ShowNextPage()
        {
            if (currentPageIndex < helpPages.Count - 1)
            {
                ShowPage(currentPageIndex + 1);
            }
            else
            {
                // 마지막 페이지에서 다음 버튼 클릭 시 첫 페이지로
                ShowPage(0);
            }
        }

        /// <summary>
        /// 첫 페이지 표시
        /// </summary>
        public void ShowFirstPage()
        {
            ShowPage(0);
        }

        /// <summary>
        /// 특정 페이지로 이동
        /// </summary>
        public void GoToPage(int pageIndex)
        {
            if (pageIndex >= 0 && pageIndex < helpPages.Count)
            {
                ShowPage(pageIndex);
            }
        }

        /// <summary>
        /// 키보드 입력 처리 (화살표 키)
        /// </summary>
        private void Update()
        {
            // 도움말 화면이 활성화되어 있을 때만 처리
            if (helpScreen != null && helpScreen.style.display == DisplayStyle.Flex)
            {
                if (Keyboard.current.leftArrowKey.wasPressedThisFrame)
                {
                    ShowPreviousPage();
                }
                else if (Keyboard.current.rightArrowKey.wasPressedThisFrame)
                {
                    ShowNextPage();
                }
            }
        }
    }
}