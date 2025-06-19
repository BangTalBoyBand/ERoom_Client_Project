using System.Collections.Generic;
using System.Linq;
using Data;
using Data.Models;
using UI.Components;
using UI.Extensions;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.Screens
{
    /// <summary>
    /// 방 목록 화면 컨트롤러
    /// </summary>
    public class RoomListScreen : MonoBehaviour
    {
        [SerializeField] private UIDocument document;
        [SerializeField] private RoomDataProvider dataProvider;

        private VisualElement root;
        private VisualElement roomGrid;
        private VisualElement emptyState;
        private Button refreshButton;
        private TextField searchField;
        private string currentTheme = "all";

        private List<RoomData> roomsData = new List<RoomData>();

        private void OnEnable()
        {
            root = document.rootVisualElement;

            // 필요한 UI 요소 참조 가져오기
            roomGrid = root.Q<VisualElement>("rooms-grid");
            emptyState = root.Q<VisualElement>("empty-state");
            refreshButton = root.Q<Button>("refresh-button");
            searchField = root.Q<TextField>("search-field");

            // 이벤트 리스너 등록
            refreshButton.clicked += RefreshRooms;
            searchField.RegisterValueChangedCallback(OnSearchChanged);

            // 테마 버튼 이벤트 리스너 등록
            var themeButtons = root.Query<Button>(className: "theme-button").ToList();
            foreach (var button in themeButtons)
            {
                button.clicked += () => OnThemeSelected(button.name.Replace("-theme", ""));
            }

            // 초기 데이터 로드
            LoadRooms();
        }

        private void OnDisable()
        {
            // 이벤트 리스너 제거
            if (refreshButton != null) refreshButton.clicked -= RefreshRooms;
            if (searchField != null) searchField.UnregisterValueChangedCallback(OnSearchChanged);
        }

        private void LoadRooms()
        {
            // 데이터 가져오기
            roomsData = dataProvider.GetRooms();

            // UI 업데이트
            UpdateRoomList();
        }

        private void UpdateRoomList()
        {
            // 기존 카드 모두 제거
            roomGrid.Clear();

            // 필터링
            var filteredRooms = FilterRooms(roomsData);

            // 빈 상태 표시 여부 설정
            bool isEmpty = filteredRooms.Count == 0;
            emptyState.style.display = isEmpty ? DisplayStyle.Flex : DisplayStyle.None;

            if (!isEmpty)
            {
                LoadRoomCards(filteredRooms);
            }

            // 테마별 방 개수 업데이트
            UpdateThemeCounts();
        }

        private void LoadRoomCards(List<RoomData> rooms)
        {
            // 방 생성
            foreach (var roomData in rooms)
            {
                var roomCard = RoomCardFactory.CreateRoomCard(roomData);

                // 확장 메서드 사용 예시 - CSS border 단축 속성 대체
                // roomCard.WithBorder(1f, new Color(0.54f, 0.71f, 0.69f, 0.3f));

                roomGrid.Add(roomCard);
            }
        }

        private List<RoomData> FilterRooms(List<RoomData> rooms)
        {
            // 검색어 필터링
            string search = searchField?.value?.ToLower() ?? "";
            var filtered = string.IsNullOrEmpty(search)
                ? rooms
                : rooms.Where(r => r.title.ToLower().Contains(search) ||
                                   r.creator.ToLower().Contains(search) ||
                                   r.description.ToLower().Contains(search)).ToList();

            // 테마 필터링
            if (currentTheme != "all")
            {
                filtered = filtered.Where(r => r.theme == currentTheme).ToList();
            }

            return filtered;
        }

        private void UpdateThemeCounts()
        {
            var themes = roomsData
                .GroupBy(r => r.theme)
                .ToDictionary(g => g.Key, g => g.Count());

            // 전체 방 개수
            var totalCount = roomsData.Count;
            var allThemeCount = root.Q<Label>("all-theme-count");
            if (allThemeCount != null) allThemeCount.text = totalCount.ToString();

            // 각 테마별 방 개수
            foreach (var theme in themes)
            {
                var countLabel = root.Q<Label>($"{theme.Key}-theme-count");
                if (countLabel != null) countLabel.text = theme.Value.ToString();
            }
        }

        private void OnThemeSelected(string theme)
        {
            // 이전 선택 해제
            var prevButton = root.Q<Button>($"{currentTheme}-theme");
            if (prevButton != null) prevButton.RemoveFromClassList("selected");

            // 새 선택 활성화
            currentTheme = theme;
            var newButton = root.Q<Button>($"{theme}-theme");
            if (newButton != null) newButton.AddToClassList("selected");

            // 목록 업데이트
            UpdateRoomList();
        }

        private void OnSearchChanged(ChangeEvent<string> evt)
        {
            UpdateRoomList();
        }

        private void RefreshRooms()
        {
            // 애니메이션 효과
            refreshButton.AddToClassList("rotating");

            // 실제 앱에서는 서버에서 새로운 데이터를 가져오는 로직 구현
            LoadRooms();

            // 애니메이션 제거 (딜레이 후)
            this.DelayedCall(1f, () => { refreshButton.RemoveFromClassList("rotating"); });
        }
    }
}