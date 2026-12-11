using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UI.Components;
using UI.Data;
using UnityEngine;
using UnityEngine.UIElements;
using Manager;
using RoomDataModel = UI.Data.RoomData;

namespace UI.Controllers
{
    /// <summary>
    /// 방 목록을 표시하고 관리하는 컨트롤러 (마우스 트래킹 제거, 기본 스크롤뷰 사용)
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
        private List<RoomDataModel> currentRooms;
        private List<RoomDataModel> allRooms;
        private List<VisualElement> roomCards;

        // 필터 상태
        private string currentThemeFilter = null;
        private Difficulty? currentDifficultyFilter = null;
        private string currentSortMethod = "popularity";
        private string currentSearchQuery = "";

        // 템플릿 관련
        private VisualTreeAsset roomCardTemplate;

        // 이벤트
        public event Action<RoomDataModel> OnRoomSelected;

        // 1. 멤버 변수 추가
        private float lastRefreshTime = -999f;

        /// <summary>
        /// 컨트롤러 초기화
        /// </summary>
        public void Initialize(VisualElement rootElement, RoomDatabase database)
        {
            try
            {
                Debug.Log("[RoomListController] Initialize 시작");

                root = rootElement;
                roomDatabase = database;
                roomCards = new List<VisualElement>();
                filterButtons = new Dictionary<string, Button>();

                LoadRoomCardTemplate();
                FindUIElements();

                if (roomGrid == null)
                {
                    Debug.LogError("[RoomListController] 필수 UI 요소를 찾지 못했습니다!");
                    return;
                }

                SetupFilters();
                SetupScrollView();
                StartCoroutine(DelayedLoadRooms());

                var refreshButton = root.Q<Button>("refresh-button");
                if (refreshButton != null)
                    refreshButton.clicked += OnRefreshButtonClicked;

                Debug.Log("[RoomListController] 초기화 완료");
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomListController] 초기화 오류: {e.Message}");
            }
        }

        private void LoadRoomCardTemplate()
        {
            try
            {
                roomCardTemplate = Resources.Load<VisualTreeAsset>("UI/Templates/RoomCard");
                if (roomCardTemplate == null)
                {
                    Debug.LogWarning("[RoomListController] RoomCard 템플릿을 찾을 수 없습니다. 코드로 생성합니다.");
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[RoomListController] 템플릿 로드 오류: {e.Message}");
            }
        }

        private IEnumerator DelayedLoadRooms()
        {
            yield return new WaitForSeconds(0.1f);
            LoadRooms();
        }

        private void FindUIElements()
        {
            roomListScreen = root?.Q<VisualElement>("room-list-screen");
            if (roomListScreen == null)
            {
                Debug.LogError("[RoomListController] room-list-screen을 찾을 수 없습니다!");
                return;
            }

            roomGridScroll = roomListScreen.Q<ScrollView>("room-grid-scroll");
            if (roomGridScroll != null)
            {
                var contentWrapper = roomGridScroll.Q<VisualElement>("scroll-content-wrapper");
                if (contentWrapper != null)
                {
                    roomGrid = contentWrapper.Q<VisualElement>("room-grid");
                    emptyStateMessage = contentWrapper.Q<VisualElement>("empty-state");
                }
                else
                {
                    roomGrid = roomGridScroll.Q<VisualElement>("room-grid");
                    emptyStateMessage = roomGridScroll.Q<VisualElement>("empty-state");
                }
            }

            filterContainer = roomListScreen.Q<VisualElement>("filter-container");
            totalRoomsLabel = roomListScreen.Q<Label>("total-rooms");
            loadingIndicator = roomListScreen.Q<VisualElement>("loading-indicator");

            // 초기 상태 설정
            if (loadingIndicator != null)
                loadingIndicator.style.display = DisplayStyle.None;
        }

        private void SetupScrollView()
        {
            if (roomGridScroll == null) return;

            try
            {
                // Unity UI Toolkit의 기본 스크롤 기능만 사용
                roomGridScroll.mode = ScrollViewMode.Vertical;
                roomGridScroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
                roomGridScroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
                roomGridScroll.mouseWheelScrollSize = 50f; // 마우스 휠 스크롤 속도

                Debug.Log("[RoomListController] 스크롤뷰 설정 완료 (기본 스크롤 기능 사용)");
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomListController] 스크롤뷰 설정 오류: {e.Message}");
            }
        }

        private void SetupFilters()
        {
            if (filterContainer == null) return;

            try
            {
                // 난이도 필터
                CreateFilterButton("filter-all", "전체", () => SetDifficultyFilter(null));
                CreateFilterButton("filter-easy", "쉬움", () => SetDifficultyFilter(Difficulty.easy));
                CreateFilterButton("filter-medium", "보통", () => SetDifficultyFilter(Difficulty.normal));
                CreateFilterButton("filter-hard", "어려움", () => SetDifficultyFilter(Difficulty.hard));

                // 정렬 필터
                CreateFilterButton("sort-popularity", "인기순", () => SetSortMethod("popularity"));
                CreateFilterButton("sort-recent", "최신순", () => SetSortMethod("recent"));
                CreateFilterButton("sort-playcount", "플레이순", () => SetSortMethod("playcount"));

                // 기본 선택
                SetFilterButtonActive("filter-all");
                SetFilterButtonActive("sort-popularity");
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomListController] 필터 설정 오류: {e.Message}");
            }
        }

        private void CreateFilterButton(string id, string text, Action onClick)
        {
            try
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
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomListController] 필터 버튼 생성 오류 ({id}): {e.Message}");
            }
        }

        private void SetFilterButtonActive(string id)
        {
            if (filterButtons.ContainsKey(id))
            {
                filterButtons[id].AddToClassList("active");
            }
        }

        private void LoadRooms()
        {
            try
            {
                Debug.Log("[RoomListController] LoadRooms 시작");

                if (roomDatabase == null)
                {
                    Debug.LogError("[RoomListController] RoomDatabase가 설정되지 않았습니다!");
                    return;
                }

                ShowLoading(true);

                allRooms = roomDatabase.GetAllRooms() ?? new List<RoomDataModel>();
                currentRooms = new List<RoomDataModel>(allRooms);

                Debug.Log($"[RoomListController] 데이터베이스에서 {currentRooms.Count}개의 방 로드됨");

                if (currentRooms.Count == 0)
                {
                    Debug.LogWarning("[RoomListController] 방 데이터가 없습니다.");
                }

                ApplyFiltersAndSort();
                ShowLoading(false);
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomListController] 방 로드 오류: {e.Message}");
                ShowLoading(false);
            }
        }

        private void ApplyFiltersAndSort()
        {
            try
            {
                var filteredRooms = allRooms.AsEnumerable();

                // 검색 필터
                if (!string.IsNullOrEmpty(currentSearchQuery))
                {
                    string query = currentSearchQuery.ToLower();
                    filteredRooms = filteredRooms.Where(r =>
                        (r.roomTitle?.ToLower().Contains(query) ?? false) ||
                        (r.roomDescription?.ToLower().Contains(query) ?? false) ||
                        (r.themeName?.ToLower().Contains(query) ?? false) ||
                        (r.creatorName?.ToLower().Contains(query) ?? false));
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
                filteredRooms = currentSortMethod switch
                {
                    "popularity" => filteredRooms.OrderByDescending(r => r.likeCount),
                    "recent" => filteredRooms.OrderByDescending(r => r.createdDate),
                    "playcount" => filteredRooms.OrderByDescending(r => r.playCount),
                    _ => filteredRooms.OrderByDescending(r => r.likeCount)
                };

                var roomList = filteredRooms.ToList();
                DisplayRooms(roomList);
                UpdateTotalCount(roomList.Count);
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomListController] 필터 적용 오류: {e.Message}");
            }
        }

        private void DisplayRooms(List<RoomDataModel> rooms)
        {
            try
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
                    ShowEmptyState(true);
                    return;
                }

                ShowEmptyState(false);

                // 방 카드 생성
                for (int i = 0; i < rooms.Count; i++)
                {
                    try
                    {
                        CreateRoomCard(rooms[i], i);
                    }
                    catch (Exception e)
                    {
                        Debug.LogError($"[RoomListController] 방 카드 생성 실패 (인덱스 {i}): {e.Message}");
                    }
                }

                // 스크롤 위치 초기화
                if (roomGridScroll != null)
                {
                    roomGridScroll.scrollOffset = Vector2.zero;
                }

                Debug.Log($"[RoomListController] {roomCards.Count}개의 방 카드 표시 완료");
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomListController] 방 표시 오류: {e.Message}");
            }
        }

        private void CreateRoomCard(RoomDataModel roomData, int index)
        {
            if (roomData == null) return;

            try
            {
                VisualElement card = null;

                // UXML 템플릿 사용
                if (roomCardTemplate != null)
                {
                    card = roomCardTemplate.CloneTree();
                    var roomCardElement = card.Q<VisualElement>("room-card-template");
                    if (roomCardElement != null)
                    {
                        card = roomCardElement;
                    }
                }
                else
                {
                    card = CreateRoomCardManually(roomData);
                }

                if (card != null)
                {
                    SetupRoomCardData(card, roomData);
                    SetupRoomCardEvents(card, roomData);

                    roomGrid.Add(card);
                    roomCards.Add(card);

                    // 진입 애니메이션
                    PlayCardEnterAnimation(card, index * 0.05f);
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomListController] 방 카드 생성 오류: {e.Message}");
            }
        }

        private VisualElement CreateRoomCardManually(RoomDataModel roomData)
        {
            var card = new VisualElement();
            card.AddToClassList("room-card");

            // 썸네일
            var thumbnail = new VisualElement();
            thumbnail.name = "thumbnail";
            thumbnail.AddToClassList("room-thumbnail");

            int styleIndex = Math.Abs(roomData.roomId?.GetHashCode() ?? 0) % 6 + 1;
            thumbnail.AddToClassList($"style{styleIndex}");

            // 방 정보
            var roomInfo = new VisualElement();
            roomInfo.name = "room-info";
            roomInfo.AddToClassList("room-info");

            // 제목
            var titleLabel = new Label(roomData.roomTitle ?? "제목 없음");
            titleLabel.name = "room-title";
            titleLabel.AddToClassList("room-title");
            roomInfo.Add(titleLabel);

            // 제작자
            var creatorInfo = new VisualElement();
            creatorInfo.AddToClassList("creator-info");

            var creatorPrefix = new Label("by ");
            creatorPrefix.AddToClassList("creator-prefix");
            creatorInfo.Add(creatorPrefix);

            var creatorName = new Button();
            creatorName.text = roomData.creatorName ?? "Unknown";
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

            // 배지들
            thumbnail.Add(CreatePlayersBadge(roomData));
            thumbnail.Add(CreateDifficultyBadge(roomData));

            card.Add(thumbnail);
            card.Add(roomInfo);

            return card;
        }

        private VisualElement CreateStatsSection(RoomDataModel roomData)
        {
            var stats = new VisualElement();
            stats.name = "room-stats";
            stats.AddToClassList("room-stats");

            // K, M 사용하지 않고 전체 숫자 표시
            stats.Add(CreateStatItem("L", roomData.likeCount.ToString("#,##0")));
            stats.Add(CreateStatItem("P", roomData.currentPlayers.ToString("#,##0")));
            stats.Add(CreateStatItem("C", roomData.commentCount.ToString("#,##0")));

            return stats;
        }

        private VisualElement CreateStatItem(string icon, string value)
        {
            var item = new VisualElement();
            item.AddToClassList("stat-item");

            var iconLabel = new Label(icon);
            iconLabel.AddToClassList("stat-icon");
            item.Add(iconLabel);

            var valueLabel = new Label(value);
            valueLabel.AddToClassList("stat-value");
            item.Add(valueLabel);

            return item;
        }

        private VisualElement CreatePlayersBadge(RoomDataModel roomData)
        {
            var badge = new VisualElement();
            badge.name = "players-badge";
            badge.AddToClassList("players-badge");

            var countText = new Label($"{roomData.playCount}");
            countText.AddToClassList("player-count-text");
            badge.Add(countText);

            var label = new Label(" 플레이 중");
            label.AddToClassList("player-label");
            badge.Add(label);

            return badge;
        }

        private VisualElement CreateDifficultyBadge(RoomDataModel roomData)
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
            return difficulty switch
            {
                Difficulty.easy => "쉬움",
                Difficulty.normal => "보통",
                Difficulty.hard => "어려움",
                _ => "보통"
            };
        }

        private void SetupRoomCardData(VisualElement card, RoomDataModel roomData)
        {
            try
            {
                // 썸네일 설정
                var thumbnail = card.Q<VisualElement>("thumbnail");
                if (thumbnail != null)
                {
                    int styleIndex = Math.Abs(roomData.roomId?.GetHashCode() ?? 0) % 6 + 1;
                    thumbnail.AddToClassList($"style{styleIndex}");
                }

                // 텍스트 설정
                SetLabelText(card, "room-title", roomData.roomTitle);
                SetLabelText(card, "room-description", roomData.GetTruncatedDescription(2, 30));

                var creatorButton = card.Q<Button>("creator-name");
                if (creatorButton != null) creatorButton.text = roomData.creatorName ?? "Unknown";

                // 통계 설정 - K, M 사용하지 않고 전체 숫자 표시
                SetLabelText(card, "like-count", roomData.likeCount.ToString("#,##0"));
                SetLabelText(card, "play-count", roomData.currentPlayers.ToString("#,##0"));
                SetLabelText(card, "comment-count", roomData.commentCount.ToString("#,##0"));
                SetLabelText(card, "play-count", roomData.currentPlayers.ToString());

                // 난이도 설정
                var difficultyBadge = card.Q<VisualElement>("difficulty-badge");
                if (difficultyBadge != null)
                {
                    string difficultyClass = $"difficulty-{roomData.difficulty.ToString().ToLower()}";
                    difficultyBadge.AddToClassList(difficultyClass);

                    SetLabelText(difficultyBadge, "difficulty-text", GetDifficultyText(roomData.difficulty));
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomListController] 카드 데이터 설정 오류: {e.Message}");
            }
        }

        private void SetLabelText(VisualElement parent, string name, string text)
        {
            var label = parent.Q<Label>(name);
            if (label != null) label.text = text ?? "";
        }

        private void SetupRoomCardEvents(VisualElement card, RoomDataModel roomData)
        {
            card.RegisterCallback<ClickEvent>(evt =>
            {
                Debug.Log($"[RoomListController] 방 카드 클릭: {roomData.roomTitle}");
                OnRoomSelected?.Invoke(roomData);
                evt.StopPropagation();
            });
        }

        private void PlayCardEnterAnimation(VisualElement card, float delay)
        {
            StartCoroutine(AnimateCardEnter(card, delay));
        }

        private IEnumerator AnimateCardEnter(VisualElement card, float delay)
        {
            if (card == null) yield break;

            card.style.opacity = 0;
            card.style.translate = new Translate(0, 20);

            yield return new WaitForSeconds(delay);

            if (card.parent != null) // 카드가 아직 존재하는지 확인
            {
                card.style.opacity = 1;
                card.style.translate = new Translate(0, 0);
            }
        }

        public void FilterByTheme(string themeName)
        {
            Debug.Log($"[RoomListController] 테마 필터: {themeName ?? "전체"}");

            currentThemeFilter = themeName;
            ApplyFiltersAndSort();
        }

        public void SearchRooms(string query)
        {
            Debug.Log($"[RoomListController] 검색: '{query}'");

            currentSearchQuery = query?.Trim() ?? "";
            ApplyFiltersAndSort();
        }

        private void SetDifficultyFilter(Difficulty? difficulty)
        {
            currentDifficultyFilter = difficulty;
            UpdateFilterButtonStates("filter", difficulty?.ToString() ?? "all");
            ApplyFiltersAndSort();
        }

        private void SetSortMethod(string method)
        {
            currentSortMethod = method;
            UpdateFilterButtonStates("sort", method);
            ApplyFiltersAndSort();
        }

        private void UpdateFilterButtonStates(string group, string activeId)
        {
            try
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
            catch (Exception e)
            {
                Debug.LogError($"[RoomListController] 필터 버튼 상태 업데이트 오류: {e.Message}");
            }
        }

        private void UpdateTotalCount(int count)
        {
            if (totalRoomsLabel != null)
            {
                totalRoomsLabel.text = $"총 {count}개의 방";
            }
        }

        private void ShowLoading(bool show)
        {
            if (loadingIndicator != null)
            {
                loadingIndicator.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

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
                        messageLabel.text = GetEmptyStateMessage();
                    }
                }
            }
        }

        private string GetEmptyStateMessage()
        {
            if (!string.IsNullOrEmpty(currentSearchQuery))
            {
                return $"'{currentSearchQuery}' 검색 결과가 없습니다.";
            }
            else if (!string.IsNullOrEmpty(currentThemeFilter))
            {
                return $"'{currentThemeFilter}' 테마의 방이 없습니다.";
            }
            else if (currentDifficultyFilter.HasValue)
            {
                string difficultyText = GetDifficultyText(currentDifficultyFilter.Value);
                return $"'{difficultyText}' 난이도의 방이 없습니다.";
            }
            else
            {
                return "아직 생성된 방이 없습니다.";
            }
        }

        public void RefreshRoomList()
        {
            Debug.Log("[RoomListController] 방 목록 새로고침");
            LoadRooms();
        }

        private void OnDestroy()
        {
            try
            {
                // 리소스 정리
                roomCards?.Clear();
                filterButtons?.Clear();

                // 코루틴 정리
                StopAllCoroutines();
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomListController] 정리 오류: {e.Message}");
            }
        }

        private async void OnRefreshButtonClicked()
        {
            // 쿨타임 체크
            if (Time.realtimeSinceStartup - lastRefreshTime < 3f)
            {
                Debug.Log("새로고침 쿨타임: 3초 대기 중");
                return;
            }
            lastRefreshTime = Time.realtimeSinceStartup;

            roomDatabase.clearRooms();

            var (rooms, lastDoc) = await FirebaseDataService.Instance.LoadRoomList(20);
            Debug.Log($"서버에서 받아온 방 개수: {rooms?.Count ?? -1}");

            var uiRooms = rooms.Select(r => ConvertToUIRoomData(r)).ToList();
            Debug.Log($"변환된 UI 방 개수: {uiRooms.Count}");

            foreach (var room in uiRooms)
            {
                Debug.Log($"roomId: {room.roomId}, roomTitle: {room.roomTitle}");
            }

            roomDatabase.AddRooms(uiRooms);
            Debug.Log($"RoomDatabase에 추가된 방 개수: {roomDatabase.GetAllRooms().Count}");

            LoadRooms();
        }

        private UI.Data.RoomData ConvertToUIRoomData(Manager.RoomData m)
        {
            return new UI.Data.RoomData
            {
                roomId = m.RoomId,
                roomTitle = m.RoomTitle,
                roomDescription = m.RoomDescription,
                themeName = m.Theme,
                likeCount = m.LikeCount,
                // commentCount = m.CommentCount,
                difficulty = Enum.TryParse<UI.Data.Difficulty>(m.Difficulty, out var difficulty) ? difficulty : UI.Data.Difficulty.easy, // enum이면 변환 필요
                currentPlayers = m.PlayCount,
                creatorName = m.CreatorId,
                createdDate = m.CreatedDate != null ? m.CreatedDate.ToDateTime() : DateTime.Now,
                lastUpdated = m.LastUpdated != null ? m.LastUpdated.ToDateTime() : DateTime.Now
            };
        }
    }
}