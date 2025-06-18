using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Input
{
    /// <summary>
    /// 새로운 Input System을 사용한 UI 입력 처리 (Tab 제거, 화살표키 제한)
    /// </summary>
    public class UIInputHandler : MonoBehaviour
    {
        [Header("Input Settings")]
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private float navigationRepeatDelay = 0.5f;
        [SerializeField] private float navigationRepeatRate = 0.1f;
        
        // Input Actions
        private InputAction navigateAction;
        private InputAction submitAction;
        private InputAction cancelAction;
        private InputAction pointAction;
        private InputAction clickAction;
        private InputAction scrollAction;
        
        // UI Document
        private UIDocument uiDocument;
        private VisualElement rootElement;
        
        // Navigation - 방 카드만 대상으로
        private List<VisualElement> roomCards = new List<VisualElement>();
        private int currentFocusIndex = -1;
        private float lastNavigationTime;
        private bool isNavigating = false;
        
        // 현재 화면이 방 목록인지 확인
        private bool isRoomListActive = false;
        
        // 이벤트
        public event Action<Vector2> OnNavigate;
        public event Action OnSubmit;
        public event Action OnCancel;
        
        private void Awake()
        {
            // UI Document 찾기
            uiDocument = GetComponent<UIDocument>();
            if (uiDocument == null)
            {
                Debug.LogError("[UIInputHandler] UIDocument를 찾을 수 없습니다!");
                return;
            }
            
            // Input Actions 설정
            SetupInputActions();
        }
        
        private void OnEnable()
        {
            // Input Actions 활성화
            EnableInputActions();
            
            // UI 초기화
            if (uiDocument != null && uiDocument.rootVisualElement != null)
            {
                rootElement = uiDocument.rootVisualElement;
                UpdateRoomCards();
            }
        }
        
        private void OnDisable()
        {
            // Input Actions 비활성화
            DisableInputActions();
        }
        
        /// <summary>
        /// Input Actions 설정
        /// </summary>
        private void SetupInputActions()
        {
            if (inputActions == null)
            {
                Debug.LogError("[UIInputHandler] InputActionAsset이 설정되지 않았습니다!");
                return;
            }
            
            var uiActionMap = inputActions.FindActionMap("UI");
            if (uiActionMap == null)
            {
                Debug.LogError("[UIInputHandler] UI ActionMap을 찾을 수 없습니다!");
                return;
            }
            
            // 액션 가져오기
            navigateAction = uiActionMap.FindAction("Navigate");
            submitAction = uiActionMap.FindAction("Submit");
            cancelAction = uiActionMap.FindAction("Cancel");
            // Tab 액션은 제거
            pointAction = uiActionMap.FindAction("Point");
            clickAction = uiActionMap.FindAction("Click");
            scrollAction = uiActionMap.FindAction("ScrollWheel");
        }
        
        /// <summary>
        /// Input Actions 활성화
        /// </summary>
        private void EnableInputActions()
        {
            if (navigateAction != null)
            {
                navigateAction.performed += OnNavigatePerformed;
                navigateAction.canceled += OnNavigateCanceled;
                navigateAction.Enable();
            }
            
            if (submitAction != null)
            {
                submitAction.performed += OnSubmitPerformed;
                submitAction.Enable();
            }
            
            if (cancelAction != null)
            {
                cancelAction.performed += OnCancelPerformed;
                cancelAction.Enable();
            }
            
            // Tab 액션 제거됨
            
            if (pointAction != null)
            {
                pointAction.performed += OnPointPerformed;
                pointAction.Enable();
            }
            
            if (clickAction != null)
            {
                clickAction.performed += OnClickPerformed;
                clickAction.Enable();
            }
            
            if (scrollAction != null)
            {
                scrollAction.performed += OnScrollPerformed;
                scrollAction.Enable();
            }
        }
        
        /// <summary>
        /// Input Actions 비활성화
        /// </summary>
        private void DisableInputActions()
        {
            if (navigateAction != null)
            {
                navigateAction.performed -= OnNavigatePerformed;
                navigateAction.canceled -= OnNavigateCanceled;
                navigateAction.Disable();
            }
            
            if (submitAction != null)
            {
                submitAction.performed -= OnSubmitPerformed;
                submitAction.Disable();
            }
            
            if (cancelAction != null)
            {
                cancelAction.performed -= OnCancelPerformed;
                cancelAction.Disable();
            }
            
            if (pointAction != null)
            {
                pointAction.performed -= OnPointPerformed;
                pointAction.Disable();
            }
            
            if (clickAction != null)
            {
                clickAction.performed -= OnClickPerformed;
                clickAction.Disable();
            }
            
            if (scrollAction != null)
            {
                scrollAction.performed -= OnScrollPerformed;
                scrollAction.Disable();
            }
        }
        
        /// <summary>
        /// 방 카드만 업데이트
        /// </summary>
        public void UpdateRoomCards()
        {
            if (rootElement == null) return;
            
            roomCards.Clear();
            
            // 방 목록 화면이 활성화되어 있는지 확인
            var roomListScreen = rootElement.Q<VisualElement>("room-list-screen");
            if (roomListScreen == null || roomListScreen.style.display == DisplayStyle.None)
            {
                isRoomListActive = false;
                return;
            }
            
            isRoomListActive = true;
            
            // 방 카드만 찾기
            rootElement.Query<VisualElement>(className: "room-card")
                .Where(e => e.visible && e.enabledInHierarchy)
                .ForEach(e => roomCards.Add(e));
            
            // 위치별로 정렬 (위에서 아래, 왼쪽에서 오른쪽)
            roomCards.Sort((a, b) =>
            {
                var aRect = a.worldBound;
                var bRect = b.worldBound;
                
                // Y 좌표 비교 (위에서 아래)
                if (Math.Abs(aRect.y - bRect.y) > 10)
                {
                    return aRect.y.CompareTo(bRect.y);
                }
                
                // X 좌표 비교 (왼쪽에서 오른쪽)
                return aRect.x.CompareTo(bRect.x);
            });
            
            Debug.Log($"[UIInputHandler] 방 카드: {roomCards.Count}개");
        }
        
        /// <summary>
        /// 현재 화면 변경 감지
        /// </summary>
        public void OnScreenChanged(string screenName)
        {
            isRoomListActive = (screenName == "room-list");
            if (isRoomListActive)
            {
                UpdateRoomCards();
            }
            else
            {
                roomCards.Clear();
                currentFocusIndex = -1;
            }
        }
        
        // Input Event Handlers
        private void OnNavigatePerformed(InputAction.CallbackContext context)
        {
            // 방 목록 화면이 아니면 무시
            if (!isRoomListActive || roomCards.Count == 0)
            {
                return;
            }
            
            Vector2 navigation = context.ReadValue<Vector2>();
            
            // 반복 입력 제어
            if (Time.time - lastNavigationTime < navigationRepeatDelay && !isNavigating)
            {
                return;
            }
            
            if (isNavigating && Time.time - lastNavigationTime < navigationRepeatRate)
            {
                return;
            }
            
            isNavigating = true;
            lastNavigationTime = Time.time;
            
            NavigateRoomCards(navigation);
            OnNavigate?.Invoke(navigation);
        }
        
        private void OnNavigateCanceled(InputAction.CallbackContext context)
        {
            isNavigating = false;
        }
        
        private void OnSubmitPerformed(InputAction.CallbackContext context)
        {
            Debug.Log("[UIInputHandler] Submit 입력");
            
            // 방 카드가 포커스되어 있으면 클릭 이벤트 발생
            if (isRoomListActive && currentFocusIndex >= 0 && currentFocusIndex < roomCards.Count)
            {
                var roomCard = roomCards[currentFocusIndex];
                using (var evt = ClickEvent.GetPooled())
                {
                    evt.target = roomCard;
                    roomCard.SendEvent(evt);
                }
            }
            
            OnSubmit?.Invoke();
        }
        
        private void OnCancelPerformed(InputAction.CallbackContext context)
        {
            Debug.Log("[UIInputHandler] Cancel 입력");
            OnCancel?.Invoke();
        }
        
        private void OnPointPerformed(InputAction.CallbackContext context)
        {
            Vector2 position = context.ReadValue<Vector2>();
            // 마우스 위치에 따른 호버 효과는 UI Toolkit이 자동 처리
        }
        
        private void OnClickPerformed(InputAction.CallbackContext context)
        {
            // 클릭은 UI Toolkit이 자동 처리
        }
        
        private void OnScrollPerformed(InputAction.CallbackContext context)
        {
            Vector2 scroll = context.ReadValue<Vector2>();
            
            // 방 목록 스크롤 뷰 찾기
            if (isRoomListActive)
            {
                var scrollView = rootElement.Q<ScrollView>("room-grid-scroll");
                if (scrollView != null)
                {
                    scrollView.scrollOffset += new Vector2(0, -scroll.y * 30);
                }
            }
        }
        
        /// <summary>
        /// 방 카드 네비게이션
        /// </summary>
        private void NavigateRoomCards(Vector2 direction)
        {
            if (roomCards.Count == 0) return;
            
            // 현재 포커스가 없으면 첫 번째 카드에 포커스
            if (currentFocusIndex == -1)
            {
                currentFocusIndex = 0;
                HighlightCard(roomCards[0]);
                return;
            }
            
            var currentCard = roomCards[currentFocusIndex];
            VisualElement nextCard = null;
            
            if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
            {
                // 수평 이동
                if (direction.x > 0)
                    nextCard = FindNextCardRight(currentCard);
                else
                    nextCard = FindNextCardLeft(currentCard);
            }
            else
            {
                // 수직 이동
                if (direction.y > 0)
                    nextCard = FindNextCardUp(currentCard);
                else
                    nextCard = FindNextCardDown(currentCard);
            }
            
            if (nextCard != null)
            {
                var nextIndex = roomCards.IndexOf(nextCard);
                if (nextIndex >= 0)
                {
                    // 이전 카드 하이라이트 제거
                    UnhighlightCard(roomCards[currentFocusIndex]);
                    
                    currentFocusIndex = nextIndex;
                    HighlightCard(nextCard);
                    
                    // 스크롤 뷰에 보이도록
                    EnsureCardVisible(nextCard);
                }
            }
        }
        
        /// <summary>
        /// 카드 하이라이트
        /// </summary>
        private void HighlightCard(VisualElement card)
        {
            card.AddToClassList("focused");
        }
        
        /// <summary>
        /// 카드 하이라이트 제거
        /// </summary>
        private void UnhighlightCard(VisualElement card)
        {
            card.RemoveFromClassList("focused");
        }
        
        /// <summary>
        /// 카드가 보이도록 스크롤
        /// </summary>
        private void EnsureCardVisible(VisualElement card)
        {
            var scrollView = rootElement.Q<ScrollView>("room-grid-scroll");
            if (scrollView != null)
            {
                scrollView.ScrollTo(card);
            }
        }
        
        // 방향별 다음 카드 찾기 메서드들
        private VisualElement FindNextCardRight(VisualElement current)
        {
            var currentRect = current.worldBound;
            VisualElement bestCandidate = null;
            float bestScore = float.MaxValue;
            
            foreach (var card in roomCards)
            {
                if (card == current) continue;
                
                var cardRect = card.worldBound;
                
                // 오른쪽에 있는지 확인
                if (cardRect.x > currentRect.xMax)
                {
                    // 수직 정렬 확인
                    float verticalOverlap = GetVerticalOverlap(currentRect, cardRect);
                    if (verticalOverlap > 0)
                    {
                        float distance = cardRect.x - currentRect.xMax;
                        float score = distance / verticalOverlap;
                        
                        if (score < bestScore)
                        {
                            bestScore = score;
                            bestCandidate = card;
                        }
                    }
                }
            }
            
            return bestCandidate;
        }
        
        private VisualElement FindNextCardLeft(VisualElement current)
        {
            var currentRect = current.worldBound;
            VisualElement bestCandidate = null;
            float bestScore = float.MaxValue;
            
            foreach (var card in roomCards)
            {
                if (card == current) continue;
                
                var cardRect = card.worldBound;
                
                // 왼쪽에 있는지 확인
                if (cardRect.xMax < currentRect.x)
                {
                    float verticalOverlap = GetVerticalOverlap(currentRect, cardRect);
                    if (verticalOverlap > 0)
                    {
                        float distance = currentRect.x - cardRect.xMax;
                        float score = distance / verticalOverlap;
                        
                        if (score < bestScore)
                        {
                            bestScore = score;
                            bestCandidate = card;
                        }
                    }
                }
            }
            
            return bestCandidate;
        }
        
        private VisualElement FindNextCardUp(VisualElement current)
        {
            var currentRect = current.worldBound;
            VisualElement bestCandidate = null;
            float bestScore = float.MaxValue;
            
            foreach (var card in roomCards)
            {
                if (card == current) continue;
                
                var cardRect = card.worldBound;
                
                // 위에 있는지 확인
                if (cardRect.yMax < currentRect.y)
                {
                    float horizontalOverlap = GetHorizontalOverlap(currentRect, cardRect);
                    if (horizontalOverlap > 0)
                    {
                        float distance = currentRect.y - cardRect.yMax;
                        float score = distance / horizontalOverlap;
                        
                        if (score < bestScore)
                        {
                            bestScore = score;
                            bestCandidate = card;
                        }
                    }
                }
            }
            
            return bestCandidate;
        }
        
        private VisualElement FindNextCardDown(VisualElement current)
        {
            var currentRect = current.worldBound;
            VisualElement bestCandidate = null;
            float bestScore = float.MaxValue;
            
            foreach (var card in roomCards)
            {
                if (card == current) continue;
                
                var cardRect = card.worldBound;
                
                // 아래에 있는지 확인
                if (cardRect.y > currentRect.yMax)
                {
                    float horizontalOverlap = GetHorizontalOverlap(currentRect, cardRect);
                    if (horizontalOverlap > 0)
                    {
                        float distance = cardRect.y - currentRect.yMax;
                        float score = distance / horizontalOverlap;
                        
                        if (score < bestScore)
                        {
                            bestScore = score;
                            bestCandidate = card;
                        }
                    }
                }
            }
            
            return bestCandidate;
        }
        
        private float GetVerticalOverlap(Rect a, Rect b)
        {
            float overlapStart = Mathf.Max(a.y, b.y);
            float overlapEnd = Mathf.Min(a.yMax, b.yMax);
            return Mathf.Max(0, overlapEnd - overlapStart);
        }
        
        private float GetHorizontalOverlap(Rect a, Rect b)
        {
            float overlapStart = Mathf.Max(a.x, b.x);
            float overlapEnd = Mathf.Min(a.xMax, b.xMax);
            return Mathf.Max(0, overlapEnd - overlapStart);
        }
    }
}