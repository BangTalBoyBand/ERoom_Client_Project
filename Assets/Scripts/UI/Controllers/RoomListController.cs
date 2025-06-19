using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UI.Data;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.Controllers
{
    /// <summary>
    /// 방 목록을 표시하고 관리하는 컨트롤러 (검색 기능 추가)
    /// </summary>
    public class RoomListController : MonoBehaviour
    {
        // UI 요소
        private VisualElement root;
        private VisualElement roomListScreen;
        private VisualElement roomGrid;
        private ScrollView roomGridScroll;
        private VisualElement filterContainer;
        private Label totalRoomsLabel;
        private VisualElement loadingIndicator;
        private VisualElement emptyStateMessage;

        // 필터 버튼들
        private Dictionary<string, Button> filterButtons;

        // 데이터
        private RoomDatabase roomDatabase;
        private List<RoomData> allRooms;
        private List<RoomData> currentRooms;
        private List<VisualElement> roomCards;

        // 필터 상태
        private string currentThemeFilter = null;
        private Difficulty? currentDifficultyFilter = null;
        private string currentSortMethod = "popularity"; // popularity, recent, playcount
        private string currentSearchQuery = null;

        // 페이징
        private int itemsPerPage = 12;
        private int currentPage = 0;

        // 드래그 스크롤 관련
        private bool isDragging = false;
        private Vector2 lastMousePosition;
        private float scrollVelocity = 0f;
        private const float DRAG_THRESHOLD = 2f; // 드래그로 인식하는 최소 거리
        private const float SCROLL_FRICTION = 0.92f; // 스크롤 감속 계수
        private const float SCROLL_ELASTICITY = 0.4f; // 경계에서의 탄성 계수
        private const float SNAP_BACK_SPEED = 8f; // 스냅백 속도

        // 이벤트
        public event Action<RoomData> OnRoomSelected;

        /// <summary>
        /// 컨트롤러 초기화
        /// </summary>
        public void Initialize(VisualElement rootElement, RoomDatabase database)
        {
            Debug.Log("[RoomListController] Initialize 시작");

            root = rootElement;
            roomDatabase = database;
            roomCards = new List<VisualElement>();
            filterButtons = new Dictionary<string, Button>();

            FindUIElements();

            if (roomGrid == null)
            {
                Debug.LogError("[RoomListController] 필수 UI 요소를 찾지 못했습니다!");
                return;
            }

            SetupFilters();
            SetupDragScroll();

            // 초기화 직후 바로 로드하지 않고 지연 실행
            StartCoroutine(DelayedLoadRooms());

            Debug.Log("[RoomListController] 초기화 완료");
        }

        /// <summary>
        /// 지연된 방 목록 로드
        /// </summary>
        private IEnumerator DelayedLoadRooms()
        {
            yield return new WaitForSeconds(0.1f); // 100ms 대기
            LoadRooms();
        }

        /// <summary>
        /// UI 요소 찾기 (수정된 버전)
        /// </summary>
        private void FindUIElements()
        {
            roomListScreen = root.Q<VisualElement>("room-list-screen");
            if (roomListScreen == null)
            {
                Debug.LogError("[RoomListController] room-list-screen을 찾을 수 없습니다!");
                return;
            }

            roomGridScroll = roomListScreen.Q<ScrollView>("room-grid-scroll");
            if (roomGridScroll != null)
            {
                // scroll-content-wrapper 안에서 찾기
                var contentWrapper = roomGridScroll.Q<VisualElement>("scroll-content-wrapper");
                if (contentWrapper != null)
                {
                    roomGrid = contentWrapper.Q<VisualElement>("room-grid");
                    emptyStateMessage = contentWrapper.Q<VisualElement>("empty-state");
                }
                else
                {
                    // wrapper가 없으면 직접 찾기 (구버전 호환)
                    roomGrid = roomGridScroll.Q<VisualElement>("room-grid");
                    emptyStateMessage = roomGridScroll.Q<VisualElement>("empty-state");
                }

                if (emptyStateMessage == null)
                {
                    Debug.LogWarning("[RoomListController] empty-state 요소를 찾을 수 없습니다!");
                }
            }

            filterContainer = roomListScreen.Q<VisualElement>("filter-container");
            totalRoomsLabel = roomListScreen.Q<Label>("total-rooms");
            loadingIndicator = roomListScreen.Q<VisualElement>("loading-indicator");

            // 초기 상태 설정
            if (loadingIndicator != null)
                loadingIndicator.style.display = DisplayStyle.None;
        }

        /// <summary>
        /// 드래그 스크롤 설정
        /// </summary>
        private void SetupDragScroll()
        {
            if (roomGridScroll == null) return;

            // 스크롤 모드를 Vertical로 설정
            roomGridScroll.mode = ScrollViewMode.Vertical;

            // 스크롤바 표시 설정
            roomGridScroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            roomGridScroll.verticalScrollerVisibility = ScrollerVisibility.Auto;

            // 마우스 휠 스크롤 설정
            roomGridScroll.mouseWheelScrollSize = 100;

            // 마우스 이벤트 등록
            roomGridScroll.RegisterCallback<MouseDownEvent>(OnMouseDown);
            roomGridScroll.RegisterCallback<MouseMoveEvent>(OnMouseMove);
            roomGridScroll.RegisterCallback<MouseUpEvent>(OnMouseUp);
            roomGridScroll.RegisterCallback<MouseLeaveEvent>(OnMouseLeave);

            // 전역 마우스 업 이벤트 - 마우스가 UI 밖에서 놓였을 때도 처리
            roomGridScroll.RegisterCallback<MouseCaptureOutEvent>(OnMouseCaptureOut);

            // 휠 스크롤도 부드럽게
            roomGridScroll.RegisterCallback<WheelEvent>(OnWheel);

            // 관성 스크롤 업데이트를 위한 코루틴 시작
            StartCoroutine(UpdateInertialScroll());
        }

        /// <summary>
        /// 마우스 다운 이벤트
        /// </summary>
        private void OnMouseDown(MouseDownEvent evt)
        {
            isDragging = true;
            lastMousePosition = evt.localMousePosition;
            scrollVelocity = 0f;

            // 마우스 캡처 - 마우스가 영역 밖으로 나가도 이벤트를 받음
            roomGridScroll.CaptureMouse();

            // 드래그 중 텍스트 선택 방지
            evt.StopPropagation();
        }

        /// <summary>
        /// 마우스 이동 이벤트 (개선된 버전)
        /// </summary>
        private void OnMouseMove(MouseMoveEvent evt)
        {
            if (!isDragging) return;

            Vector2 currentMousePosition = evt.localMousePosition;
            float deltaY = currentMousePosition.y - lastMousePosition.y;
            lastMousePosition = currentMousePosition;

            if (Mathf.Abs(deltaY) > 0.1f)
            {
                float currentOffset = roomGridScroll.scrollOffset.y;
                float contentHeight = roomGridScroll.contentContainer.layout.height;
                float viewportHeight = roomGridScroll.layout.height;
                float maxScroll = Mathf.Max(0, contentHeight - viewportHeight);

                // 새로운 스크롤 위치 계산
                float newScrollOffset = currentOffset - deltaY;

                // 경계에서만 탄성 효과 적용
                if (newScrollOffset < 0)
                {
                    // 상단 경계 - 저항 증가
                    float resistance = 1f - Mathf.Min(0.8f, Mathf.Abs(newScrollOffset) / 200f);
                    newScrollOffset = currentOffset - (deltaY * resistance * SCROLL_ELASTICITY);
                    newScrollOffset = Mathf.Max(newScrollOffset, -100f); // 최대 바운스 제한
                }
                else if (newScrollOffset > maxScroll)
                {
                    // 하단 경계 - 저항 증가
                    float excess = newScrollOffset - maxScroll;
                    float resistance = 1f - Mathf.Min(0.8f, excess / 200f);
                    newScrollOffset = currentOffset - (deltaY * resistance * SCROLL_ELASTICITY);
                    newScrollOffset = Mathf.Min(newScrollOffset, maxScroll + 100f); // 최대 바운스 제한
                }

                roomGridScroll.scrollOffset = new Vector2(0, newScrollOffset);

                // 속도 계산 (관성 스크롤용)
                scrollVelocity = -deltaY * 2f;
            }

            evt.StopPropagation();
        }

        /// <summary>
        /// 마우스 업 이벤트
        /// </summary>
        private void OnMouseUp(MouseUpEvent evt)
        {
            if (isDragging)
            {
                isDragging = false;

                // 마우스 캡처 해제
                roomGridScroll.ReleaseMouse();

                // 경계를 벗어난 경우 원위치로 스냅백
                StartCoroutine(CheckAndSnapBack());
            }

            evt.StopPropagation();
        }

        /// <summary>
        /// 마우스 떠남 이벤트
        /// </summary>
        private void OnMouseLeave(MouseLeaveEvent evt)
        {
            // 마우스 캡처 중에는 아무것도 하지 않음
            // 드래그는 마우스 버튼을 놓을 때까지 계속됨
        }

        /// <summary>
        /// 마우스 캡처 해제 이벤트
        /// </summary>
        private void OnMouseCaptureOut(MouseCaptureOutEvent evt)
        {
            if (isDragging)
            {
                isDragging = false;
                StartCoroutine(CheckAndSnapBack());
            }
        }

        /// <summary>
        /// 휠 스크롤 이벤트
        /// </summary>
        private void OnWheel(WheelEvent evt)
        {
            // 부드러운 휠 스크롤
            float scrollAmount = evt.delta.y * 50f; // 스크롤 속도 조정
            float currentOffset = roomGridScroll.scrollOffset.y;
            float newOffset = currentOffset + scrollAmount;

            // 경계 제한 - 휠에서는 바운스 없음
            float maxScroll = Mathf.Max(0,
                roomGridScroll.contentContainer.layout.height - roomGridScroll.layout.height);
            newOffset = Mathf.Clamp(newOffset, 0, maxScroll);

            roomGridScroll.scrollOffset = new Vector2(0, newOffset);

            evt.StopPropagation();
        }

        /// <summary>
        /// 경계 체크 및 스냅백 (개선된 버전)
        /// </summary>
        private IEnumerator CheckAndSnapBack()
        {
            float currentOffset = roomGridScroll.scrollOffset.y;
            float maxScroll = Mathf.Max(0,
                roomGridScroll.contentContainer.layout.height - roomGridScroll.layout.height);

            // 경계를 벗어난 경우에만 스냅백
            if (currentOffset < 0 || currentOffset > maxScroll)
            {
                float targetOffset = Mathf.Clamp(currentOffset, 0, maxScroll);
                yield return StartCoroutine(AnimateScrollTo(targetOffset, 0.3f));

                // 스냅백 후 속도 초기화
                scrollVelocity = 0f;
            }
        }

        /// <summary>
        /// 스크롤 애니메이션 (개선된 버전)
        /// </summary>
        private IEnumerator AnimateScrollTo(float targetOffset, float duration)
        {
            float startOffset = roomGridScroll.scrollOffset.y;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                // Ease out cubic
                t = 1f - Mathf.Pow(1f - t, 3f);

                float currentOffset = Mathf.Lerp(startOffset, targetOffset, t);
                roomGridScroll.scrollOffset = new Vector2(0, currentOffset);

                yield return null;
            }

            // 정확히 타겟 위치에 설정
            roomGridScroll.scrollOffset = new Vector2(0, targetOffset);
        }

        /// <summary>
        /// 관성 스크롤 업데이트 (개선된 버전)
        /// </summary>
        private IEnumerator UpdateInertialScroll()
        {
            while (true)
            {
                if (!isDragging && Mathf.Abs(scrollVelocity) > 0.5f)
                {
                    float currentOffset = roomGridScroll.scrollOffset.y;
                    float contentHeight = roomGridScroll.contentContainer.layout.height;
                    float viewportHeight = roomGridScroll.layout.height;
                    float maxScroll = Mathf.Max(0, contentHeight - viewportHeight);

                    float newOffset = currentOffset + scrollVelocity;

                    // 경계에 도달하면 속도 감소 및 정지
                    if (newOffset < 0)
                    {
                        newOffset = 0;
                        scrollVelocity = 0f;
                    }
                    else if (newOffset > maxScroll)
                    {
                        newOffset = maxScroll;
                        scrollVelocity = 0f;
                    }
                    else
                    {
                        // 정상 범위에서는 관성 스크롤 적용
                        roomGridScroll.scrollOffset = new Vector2(0, newOffset);
                        scrollVelocity *= SCROLL_FRICTION;
                    }
                }

                yield return null;
            }
        }

        /// <summary>
        /// 필터 설정
        /// </summary>
        private void SetupFilters()
        {
            if (filterContainer == null) return;

            // 난이도 필터
            CreateFilterButton("filter-all", "전체", () => SetDifficultyFilter(null));
            CreateFilterButton("filter-easy", "쉬움", () => SetDifficultyFilter(Difficulty.Easy));
            CreateFilterButton("filter-medium", "보통", () => SetDifficultyFilter(Difficulty.Medium));
            CreateFilterButton("filter-hard", "어려움", () => SetDifficultyFilter(Difficulty.Hard));

            // 정렬 필터
            CreateFilterButton("sort-popularity", "인기순", () => SetSortMethod("popularity"));
            CreateFilterButton("sort-recent", "최신순", () => SetSortMethod("recent"));
            CreateFilterButton("sort-playcount", "플레이순", () => SetSortMethod("playcount"));

            // 기본 선택
            if (filterButtons.ContainsKey("filter-all"))
                filterButtons["filter-all"].AddToClassList("active");

            if (filterButtons.ContainsKey("sort-popularity"))
                filterButtons["sort-popularity"].AddToClassList("active");
        }

        /// <summary>
        /// 필터 버튼 생성
        /// </summary>
        private void CreateFilterButton(string id, string text, Action onClick)
        {
            var button = filterContainer.Q<Button>(id);

            if (button == null)
            {
                button = new Button();
                button.name = id;
                button.text = text;
                button.AddToClassList("filter-chip");
                filterContainer.Add(button);
            }

            button.clicked += onClick;
            filterButtons[id] = button;

            // 호버 효과
            button.RegisterCallback<MouseEnterEvent>(evt => button.AddToClassList("hovered"));
            button.RegisterCallback<MouseLeaveEvent>(evt => button.RemoveFromClassList("hovered"));
        }

        /// <summary>
        /// 방 데이터 로드
        /// </summary>
        private void LoadRooms()
        {
            Debug.Log("[RoomListController] LoadRooms 시작");

            if (roomDatabase == null)
            {
                Debug.LogError("[RoomListController] RoomDatabase가 설정되지 않았습니다!");
                return;
            }

            ShowLoading(true);

            // 데이터 로드
            allRooms = roomDatabase.GetAllRooms();
            Debug.Log($"[RoomListController] 데이터베이스에서 {allRooms.Count}개의 방 로드됨");

            // 데이터가 없으면 샘플 데이터 생성
            if (allRooms.Count == 0)
            {
                Debug.LogWarning("[RoomListController] 방 데이터가 없습니다. 샘플 데이터를 생성합니다.");
                CreateSampleRooms();
            }

            currentRooms = new List<RoomData>(allRooms);
            ApplyFiltersAndSort();
            ShowLoading(false);
        }

        /// <summary>
        /// 샘플 방 데이터 생성
        /// </summary>
        private void CreateSampleRooms()
        {
            var sampleRooms = new List<RoomData>
            {
                new RoomData
                {
                    roomId = Guid.NewGuid().ToString(),
                    roomTitle = "비밀의 맨션",
                    roomDescription = "어둠 속에 숨겨진 비밀을 찾아서...",
                    themeName = "저택",
                    difficulty = Difficulty.Medium,
                    likeCount = 150,
                    playCount = 500,
                    commentCount = 25,
                    currentPlayers = 3,
                    creatorName = "TestPlayer",
                    createdDate = DateTime.Now.AddDays(-5),
                    lastUpdated = DateTime.Now
                },
                new RoomData
                {
                    roomId = Guid.NewGuid().ToString(),
                    roomTitle = "우주 정거장 13",
                    roomDescription = "산소가 떨어지기 전에 탈출하세요!",
                    themeName = "우주선",
                    difficulty = Difficulty.Hard,
                    likeCount = 320,
                    playCount = 1200,
                    commentCount = 45,
                    currentPlayers = 2,
                    creatorName = "SpaceGamer",
                    createdDate = DateTime.Now.AddDays(-10),
                    lastUpdated = DateTime.Now
                },
                new RoomData
                {
                    roomId = Guid.NewGuid().ToString(),
                    roomTitle = "감옥에서의 탈출",
                    roomDescription = "경비병의 눈을 피해 자유를 찾아라!",
                    themeName = "감옥",
                    difficulty = Difficulty.Easy,
                    likeCount = 89,
                    playCount = 234,
                    commentCount = 12,
                    currentPlayers = 1,
                    creatorName = "PrisonBreaker",
                    createdDate = DateTime.Now.AddDays(-3),
                    lastUpdated = DateTime.Now
                },
                new RoomData
                {
                    roomId = Guid.NewGuid().ToString(),
                    roomTitle = "마녀의 저주",
                    roomDescription = "저주받은 숲에서 살아남을 수 있을까?",
                    themeName = "판타지",
                    difficulty = Difficulty.Hard,
                    likeCount = 567,
                    playCount = 1567,
                    commentCount = 78,
                    currentPlayers = 4,
                    creatorName = "MagicMaster",
                    createdDate = DateTime.Now.AddDays(-15),
                    lastUpdated = DateTime.Now
                }
            };

            foreach (var room in sampleRooms)
            {
                roomDatabase.AddRoom(room);
            }

            allRooms = roomDatabase.GetAllRooms();
        }

        /// <summary>
        /// 필터 및 정렬 적용
        /// </summary>
        private void ApplyFiltersAndSort()
        {
            var filteredRooms = currentRooms.AsEnumerable();

            // 검색 쿼리 필터
            if (!string.IsNullOrWhiteSpace(currentSearchQuery))
            {
                string searchLower = currentSearchQuery.ToLower();
                filteredRooms = filteredRooms.Where(r =>
                {
                    // 제목에서 검색
                    if (r.roomTitle.ToLower().Contains(searchLower))
                        return true;

                    // 설명에서 검색
                    if (r.roomDescription.ToLower().Contains(searchLower))
                        return true;

                    // 테마에서 검색
                    if (r.themeName.ToLower().Contains(searchLower))
                        return true;

                    return false;
                });
            }

            // 테마 필터
            if (!string.IsNullOrEmpty(currentThemeFilter))
            {
                filteredRooms = filteredRooms.Where(r => r.themeName == currentThemeFilter);
            }

            // 난이도 필터
            if (currentDifficultyFilter.HasValue)
            {
                filteredRooms = filteredRooms.Where(r => r.difficulty == currentDifficultyFilter.Value);
            }

            // 정렬
            switch (currentSortMethod)
            {
                case "popularity":
                    filteredRooms = filteredRooms.OrderByDescending(r => r.likeCount);
                    break;
                case "recent":
                    filteredRooms = filteredRooms.OrderByDescending(r => r.createdDate);
                    break;
                case "playcount":
                    filteredRooms = filteredRooms.OrderByDescending(r => r.playCount);
                    break;
            }

            var roomList = filteredRooms.ToList();
            DisplayRooms(roomList);
            UpdateTotalCount(roomList.Count);
        }

        /// <summary>
        /// 방 목록 표시 (개선된 버전)
        /// </summary>
        private void DisplayRooms(List<RoomData> rooms)
        {
            Debug.Log($"[RoomListController] DisplayRooms 호출: {rooms.Count}개의 방");

            if (roomGrid == null)
            {
                Debug.LogError("[RoomListController] roomGrid가 null입니다!");
                return;
            }

            // 기존 카드 제거
            roomGrid.Clear();
            roomCards.Clear();

            // 빈 상태 확인
            if (rooms.Count == 0)
            {
                Debug.Log("[RoomListController] 표시할 방이 없습니다.");
                ShowEmptyState(true);
                return;
            }

            // 방이 있으면 empty-state 숨기기
            ShowEmptyState(false);

            // rooms 리스트의 실제 개수만큼만 카드 생성
            for (int i = 0; i < rooms.Count; i++)
            {
                try
                {
                    CreateRoomCard(rooms[i], i);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[RoomListController] 방 카드 생성 실패: {e.Message}");
                }
            }

            // 실제 생성된 카드 수 로그
            Debug.Log($"[RoomListController] 실제 생성된 카드 수: {roomCards.Count}");

            // MainUIController에 동적 요소 폰트 적용 요청
            StartCoroutine(RequestFontUpdate());

            // 스크롤 위치 초기화
            if (roomGridScroll != null)
            {
                roomGridScroll.scrollOffset = Vector2.zero;
            }
        }

        /// <summary>
        /// 폰트 업데이트 요청 (지연 실행)
        /// </summary>
        private IEnumerator RequestFontUpdate()
        {
            yield return null; // 1프레임 대기

            var mainController = GetComponent<MainUIController>();
            if (mainController != null)
            {
                foreach (var card in roomCards)
                {
                    mainController.ApplyFontToDynamicElement(card);
                }
            }
        }

        /// <summary>
        /// 방 카드 생성
        /// </summary>
        private void CreateRoomCard(RoomData roomData, int index)
        {
            // UXML 템플릿 로드 방식으로 변경
            var cardTemplate = Resources.Load<VisualTreeAsset>("UI/RoomCard");

            VisualElement card = null;

            if (cardTemplate != null)
            {
                // UXML 템플릿에서 카드 생성
                card = cardTemplate.CloneTree();
                var roomCardElement = card.Q<VisualElement>("room-card-template");
                if (roomCardElement != null)
                {
                    card = roomCardElement;
                }
            }
            else
            {
                // 템플릿이 없으면 코드로 생성
                card = CreateRoomCardManually(roomData);
            }

            // RoomCard 컴포넌트 설정
            if (card != null)
            {
                // 카드 데이터 설정
                SetupRoomCardData(card, roomData);

                // 클릭 이벤트 등록 - 드래그와 구분
                card.RegisterCallback<ClickEvent>(evt =>
                {
                    // 드래그 중이 아닐 때만 클릭 처리
                    if (!isDragging)
                    {
                        OnRoomCardClicked(roomData);
                    }
                });

                roomGrid.Add(card);
                roomCards.Add(card);

                // 진입 애니메이션
                PlayCardEnterAnimation(card, index * 0.05f);
            }
        }

        /// <summary>
        /// 수동으로 방 카드 생성
        /// </summary>
        private VisualElement CreateRoomCardManually(RoomData roomData)
        {
            var card = new VisualElement();
            card.AddToClassList("room-card");

            // 썸네일
            var thumbnail = new VisualElement();
            thumbnail.name = "thumbnail";
            thumbnail.AddToClassList("room-thumbnail");

            // 썸네일 스타일 설정
            int styleIndex = Math.Abs(roomData.roomId.GetHashCode()) % 6 + 1;
            thumbnail.AddToClassList($"style{styleIndex}");

            // 방 정보 컨테이너
            var roomInfo = new VisualElement();
            roomInfo.name = "room-info";
            roomInfo.AddToClassList("room-info");

            // 제목
            var titleLabel = new Label(roomData.roomTitle);
            titleLabel.name = "room-title";
            titleLabel.AddToClassList("room-title");
            roomInfo.Add(titleLabel);

            // 제작자 정보
            var creatorInfo = new VisualElement();
            creatorInfo.AddToClassList("creator-info");

            var creatorPrefix = new Label("by ");
            creatorPrefix.AddToClassList("creator-prefix");
            creatorInfo.Add(creatorPrefix);

            var creatorName = new Button(() => { });
            creatorName.text = roomData.creatorName;
            creatorName.AddToClassList("creator-link");
            creatorInfo.Add(creatorName);

            roomInfo.Add(creatorInfo);

            // 설명
            var description = new Label(roomData.GetTruncatedDescription(2, 30));
            description.name = "room-description";
            description.AddToClassList("room-description");
            roomInfo.Add(description);

            // 통계
            var stats = CreateStatsSection(roomData);
            roomInfo.Add(stats);

            // 플레이어 배지
            var playersBadge = CreatePlayersBadge(roomData);
            thumbnail.Add(playersBadge);

            // 난이도 배지
            var difficultyBadge = CreateDifficultyBadge(roomData);
            thumbnail.Add(difficultyBadge);

            card.Add(thumbnail);
            card.Add(roomInfo);

            return card;
        }

        /// <summary>
        /// 카드 데이터 설정 (UXML 템플릿 사용 시)
        /// </summary>
        private void SetupRoomCardData(VisualElement card, RoomData roomData)
        {
            // 썸네일 설정
            var thumbnail = card.Q<VisualElement>("thumbnail");
            if (thumbnail != null)
            {
                int styleIndex = Math.Abs(roomData.roomId.GetHashCode()) % 6 + 1;
                thumbnail.AddToClassList($"style{styleIndex}");
            }

            // 텍스트 설정
            var titleLabel = card.Q<Label>("room-title");
            if (titleLabel != null) titleLabel.text = roomData.roomTitle;

            var descLabel = card.Q<Label>("room-description");
            if (descLabel != null) descLabel.text = roomData.GetTruncatedDescription(2, 30);

            var creatorLabel = card.Q<Button>("creator-name");
            if (creatorLabel != null) creatorLabel.text = roomData.creatorName;

            // 통계 설정
            var likeCount = card.Q<Label>("like-count");
            if (likeCount != null) likeCount.text = roomData.GetFormattedLikeCount();

            var playCount = card.Q<Label>("play-count");
            if (playCount != null) playCount.text = roomData.GetFormattedPlayCount();

            var commentCount = card.Q<Label>("comment-count");
            if (commentCount != null) commentCount.text = roomData.GetFormattedCommentCount();

            // 플레이어 수
            var playerCount = card.Q<Label>("player-count");
            if (playerCount != null) playerCount.text = $"{roomData.currentPlayers}";

            // 난이도 설정
            var difficultyBadge = card.Q<VisualElement>("difficulty-badge");
            if (difficultyBadge != null)
            {
                string difficultyClass = $"difficulty-{roomData.difficulty.ToString().ToLower()}";
                difficultyBadge.AddToClassList(difficultyClass);

                var difficultyText = difficultyBadge.Q<Label>("difficulty-text");
                if (difficultyText != null)
                {
                    difficultyText.text = GetDifficultyText(roomData.difficulty);
                }
            }
        }

        /// <summary>
        /// 통계 섹션 생성
        /// </summary>
        private VisualElement CreateStatsSection(RoomData roomData)
        {
            var stats = new VisualElement();
            stats.name = "room-stats";
            stats.AddToClassList("room-stats");

            // 좋아요
            stats.Add(CreateStatItem("좋아요", roomData.GetFormattedLikeCount()));

            // 플레이 수
            stats.Add(CreateStatItem("플레이", roomData.GetFormattedPlayCount()));

            // 댓글 수
            stats.Add(CreateStatItem("댓글", roomData.GetFormattedCommentCount()));

            return stats;
        }

        private VisualElement CreateStatItem(string label, string value)
        {
            var item = new VisualElement();
            item.AddToClassList("stat-item");

            var fullText = new Label($"{label} {value}");
            fullText.AddToClassList("stat-value");
            item.Add(fullText);

            return item;
        }

        /// <summary>
        /// 플레이어 배지 생성
        /// </summary>
        private VisualElement CreatePlayersBadge(RoomData roomData)
        {
            var badge = new VisualElement();
            badge.name = "players-badge";
            badge.AddToClassList("players-badge");

            var countText = new Label($"{roomData.currentPlayers}");
            countText.AddToClassList("player-count-text");
            badge.Add(countText);

            var label = new Label(" 플레이 중");
            label.AddToClassList("player-label");
            badge.Add(label);

            return badge;
        }

        /// <summary>
        /// 난이도 배지 생성
        /// </summary>
        private VisualElement CreateDifficultyBadge(RoomData roomData)
        {
            var badge = new VisualElement();
            badge.name = "difficulty-badge";
            badge.AddToClassList("difficulty-badge");
            badge.AddToClassList($"difficulty-{roomData.difficulty.ToString().ToLower()}");

            var text = new Label(GetDifficultyText(roomData.difficulty));
            text.AddToClassList("difficulty-text");
            badge.Add(text);

            return badge;
        }

        private string GetDifficultyText(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return "쉬움";
                case Difficulty.Medium: return "보통";
                case Difficulty.Hard: return "어려움";
                default: return "보통";
            }
        }

        /// <summary>
        /// 카드 애니메이션
        /// </summary>
        private void PlayCardEnterAnimation(VisualElement card, float delay)
        {
            card.style.opacity = 0;
            card.style.translate = new Translate(0, 20, 0);

            card.schedule.Execute(() =>
            {
                card.style.opacity = 1;
                card.style.translate = new Translate(0, 0, 0);
            }).StartingIn((long)(delay * 1000));
        }

        /// <summary>
        /// 방 카드 클릭 처리
        /// </summary>
        private void OnRoomCardClicked(RoomData room)
        {
            Debug.Log($"[RoomListController] 방 선택됨: {room.roomTitle}");
            OnRoomSelected?.Invoke(room);
        }

        /// <summary>
        /// 검색
        /// </summary>
        public void SearchRooms(string query)
        {
            Debug.Log($"[RoomListController] 검색 실행: {query}");

            currentSearchQuery = query;
            currentPage = 0;

            // 검색어가 있으면 전체 방에서 검색, 없으면 모든 방 표시
            if (!string.IsNullOrWhiteSpace(query))
            {
                currentRooms = new List<RoomData>(allRooms);
            }
            else
            {
                currentRooms = new List<RoomData>(allRooms);
                currentSearchQuery = null;
            }

            ApplyFiltersAndSort();
        }

        /// <summary>
        /// 테마 필터링
        /// </summary>
        public void FilterByTheme(string themeName)
        {
            Debug.Log($"[RoomListController] 테마 필터: {themeName ?? "전체"}");

            currentThemeFilter = themeName;
            currentPage = 0; // 페이지 초기화
            ApplyFiltersAndSort();
        }

        /// <summary>
        /// 난이도 필터 설정
        /// </summary>
        private void SetDifficultyFilter(Difficulty? difficulty)
        {
            currentDifficultyFilter = difficulty;
            currentPage = 0;

            // 버튼 상태 업데이트
            UpdateFilterButtonStates("filter", difficulty?.ToString() ?? "all");

            ApplyFiltersAndSort();
        }

        /// <summary>
        /// 정렬 방법 설정
        /// </summary>
        private void SetSortMethod(string method)
        {
            currentSortMethod = method;
            currentPage = 0;

            // 버튼 상태 업데이트
            UpdateFilterButtonStates("sort", method);

            ApplyFiltersAndSort();
        }

        /// <summary>
        /// 필터 버튼 상태 업데이트
        /// </summary>
        private void UpdateFilterButtonStates(string group, string activeId)
        {
            foreach (var kvp in filterButtons)
            {
                if (kvp.Key.StartsWith(group))
                {
                    if (kvp.Key.Contains(activeId.ToLower()))
                    {
                        kvp.Value.AddToClassList("active");
                    }
                    else
                    {
                        kvp.Value.RemoveFromClassList("active");
                    }
                }
            }
        }

        /// <summary>
        /// 총 방 개수 업데이트
        /// </summary>
        private void UpdateTotalCount(int count)
        {
            if (totalRoomsLabel != null)
            {
                totalRoomsLabel.text = $"총 {count}개의 방";
            }
        }

        /// <summary>
        /// 로딩 표시
        /// </summary>
        private void ShowLoading(bool show)
        {
            if (loadingIndicator != null)
            {
                loadingIndicator.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            }

            if (roomGrid != null && show)
            {
                roomGrid.style.opacity = 0.5f;
            }
            else if (roomGrid != null)
            {
                roomGrid.style.opacity = 1f;
            }
        }

        /// <summary>
        /// 빈 상태 메시지 표시 (수정된 버전)
        /// </summary>
        private void ShowEmptyState(bool show)
        {
            if (emptyStateMessage != null)
            {
                emptyStateMessage.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;

                if (show)
                {
                    var messageLabel = emptyStateMessage.Q<Label>("empty-message");
                    if (messageLabel != null)
                    {
                        if (!string.IsNullOrWhiteSpace(currentSearchQuery))
                        {
                            messageLabel.text = $"'{currentSearchQuery}'에 대한 검색 결과가 없습니다.";
                        }
                        else if (!string.IsNullOrEmpty(currentThemeFilter))
                        {
                            messageLabel.text = $"'{currentThemeFilter}' 테마의 방이 없습니다.";
                        }
                        else if (currentDifficultyFilter.HasValue)
                        {
                            string difficultyText = GetDifficultyText(currentDifficultyFilter.Value);
                            messageLabel.text = $"'{difficultyText}' 난이도의 방이 없습니다.";
                        }
                        else
                        {
                            messageLabel.text = "아직 생성된 방이 없습니다.";
                        }
                    }

                    // 빈 상태 아이콘에 애니메이션 추가
                    var emptyIcon = emptyStateMessage.Q<Label>("empty-icon");
                    if (emptyIcon != null)
                    {
                        emptyIcon.style.scale = new Scale(new Vector3(0.8f, 0.8f, 1f));
                        emptyIcon.schedule.Execute(() => { emptyIcon.style.scale = new Scale(Vector3.one); })
                            .StartingIn(100);
                    }
                }
            }
            else
            {
                Debug.LogWarning("[RoomListController] emptyStateMessage 요소를 찾을 수 없습니다!");
            }
        }

        /// <summary>
        /// 방 목록 새로고침
        /// </summary>
        public void RefreshRoomList()
        {
            Debug.Log("[RoomListController] 방 목록 새로고침");
            LoadRooms();
        }
    }
}