using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

namespace RoomCreateScripts
{
    public class ObjectListManager : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private ScrollRect scrollView;
        [SerializeField] private Transform contentParent; // ScrollView의 Content
        [SerializeField] private GameObject objectToUIItemPrefab; // 리스트 아이템 프리팹
        
        [Header("Placement UI")]
        [SerializeField] private Canvas placementUICanvas; // UI 캔버스
        [SerializeField] private TextMeshProUGUI placementText; // "Press E Key to place" 텍스트
        
        [Header("Object Placement Settings")]
        [SerializeField] private Material validPlacementMaterial;  // 초록색 머티리얼 (놓을 수 있는 상태)
        [SerializeField] private Material invalidPlacementMaterial; // 빨간색 머티리얼 (놓을 수 없는 상태)
        [SerializeField] private float followDistance = 2f; // 캐릭터 앞 고정 거리
        [SerializeField] private LayerMask obstacleLayerMask = -1; // 충돌 검사할 레이어
        [SerializeField] private float objectRadius = 0.5f; // 오브젝트 크기 (충돌 검사용)
        [SerializeField] private float maxPlacementDistance = 2f;
        [SerializeField] private float minDistanceFromOtherObjects = 0.1f; // 다른 오브젝트와 최소 거리
        [SerializeField] private LayerMask objectLayerMask = -1; // 다른 오브젝트 검사용 레이어
        [SerializeField] private float minDistanceFromPlayer = 1f; // 플레이어와 최소 거리
        [SerializeField] private float maxDistanceFromPlayer = 2f; // 플레이어와 최대 거리

        [Header("Position Smoothing")]
        [SerializeField] private float positionUpdateThreshold = 0.05f; // 더 작은 임계값
        [SerializeField] private float positionSmoothSpeed = 6f; // 더 부드러운 이동
        [SerializeField] private float positionStabilityTime = 0.3f; // 더 긴 안정화 시간
        [SerializeField] private bool useMouseMovementThreshold = true;
        [SerializeField] private float mouseMovementThreshold = 10f; // 더 큰 마우스 움직임 임계값
        [SerializeField] private float cameraFollowDistance = 3f; // 카메라 앞 거리
        [SerializeField] private float cameraFollowHeight = 0f; // 카메라 높이 오프셋

        [Header("Rotation & Scaling Settings")]
        [SerializeField] private float rotationAngle = 90f;            // R키 한 번에 회전할 각도
        [SerializeField] private float scaleSpeed = 0.1f;              // 스크롤 한 눈금당 스케일 변경 비율
        [SerializeField] private Vector2 scaleLimits = new Vector2(0.1f, 10f); // 최소·최대 스케일
        
        // 위치 안정화 관련 변수 추가
        private Vector3 smoothVelocity = Vector3.zero; // SmoothDamp용 velocity
        private float positionLockTimer = 0f; // 위치 잠금 타이머
        private bool isPositionLocked = false; // 위치 잠금 상태
        
        // 오브젝트 이동 관련 추가 변수
        private bool isPositionBlocked = false;
        private Vector3 lastValidPosition;
        private float positionCheckRadius = 0.8f; // 위치 검사 반경
        private Transform playerTransform; // 플레이어 Transform 참조

        // 위치 안정화 관련 변수
        private Vector3 targetObjectPosition;
        private Vector3 lastMousePosition;
        private float lastPositionUpdateTime;
        private bool isPositionStable = true;
        private Vector3 stablePosition;
        
        // 오브젝트와 UI 아이템 연결
        private Dictionary<GameObject, ObjectItemController> objectToUIItem = new Dictionary<GameObject, ObjectItemController>();
        private Dictionary<ObjectItemController, GameObject> uiItemToObject = new Dictionary<ObjectItemController, GameObject>();
        private List<ObjectItemController> allListItems = new List<ObjectItemController>();
        
        // 현재 선택된 오브젝트
        private GameObject currentSelectedObject;
        private ObjectItemController currentSelectedUIItem;

        // 오브젝트 배치 관련
        private GameObject carriedObject;
        private InteractableObject carriedInteractable;
        private Material originalMaterial;
        private Renderer carriedObjectRenderer;
        private Camera playerCamera;
        private PlayerInput playerInput;
        private Mouse mouse;
        private Keyboard keyboard;

        private float scaleValue;
        
        // 원래 오브젝트 설정 저장
        private bool originalKinematic;
        private bool originalIsTrigger;
        private bool originalUseGravity;
        private Vector3 originalPosition;
        private Quaternion originalRotation;
        
        private bool isCarrying = false;
        private bool canPlace = false;
        private bool isEditModeActive = false; // Q키 편집 모드 상태
        private bool isObjectPlaced = false; // 오브젝트가 배치된 상태인지 확인

        private bool isStickingToSurface = false;
        private Vector3 stickingSurfaceNormal = Vector3.zero;
        private Vector3 stickingSurfacePoint = Vector3.zero;
        private float maxStickingDistance = 3f; // 카메라와의 최대 거리
        
        // 이벤트
        public System.Action<GameObject> OnObjectSelected;
        public System.Action<GameObject> OnObjectDeselected;
        public System.Action<GameObject> OnObjectPlaced;
        public System.Action<GameObject> OnObjectCarryStarted;
        public System.Action<GameObject> OnObjectCarryCancelled;
        
        private Dictionary<GameObject, Texture2D> pendingThumbnails = new Dictionary<GameObject, Texture2D>();

        private InputAction editModeAction;
        private InputAction placeAction;
        private InputAction cancelAction;
        
        private void Awake()
        {
            var spawner = FindFirstObjectByType<AutoScriptSpawner>();
            if (spawner != null)
            {
                spawner.OnObjectSpawned += obj => AddObjectToList(obj, CleanName(obj.name));
                spawner.OnObjectDestroyed += RemoveObjectFromList;
            }
        }

        private void Start()
        {
            if (contentParent == null && scrollView != null)
            {
                contentParent = scrollView.content;
            }

            // Initialize input actions
            editModeAction = new InputAction("EditMode", binding: "<Keyboard>/q");
            placeAction = new InputAction("Place", binding: "<Keyboard>/e");
            cancelAction = new InputAction("Cancel", binding: "<Keyboard>/escape");
    
            editModeAction.Enable();
            placeAction.Enable();
            cancelAction.Enable();
            
            // 카메라 찾기
            playerCamera = Camera.main;
            if (playerCamera == null)
                playerCamera = FindObjectOfType<Camera>();
            
            playerTransform = playerCamera.transform;
            
            // Input System 초기화
            mouse = Mouse.current;
            keyboard = Keyboard.current;
            playerInput = FindObjectOfType<PlayerInput>();
            
            // 기본 머티리얼 생성 (HDRP용)
            CreateDefaultPlacementMaterials();
            
            // Placement UI 초기화
            CreatePlacementUI();
        }

        private void OnDestroy()
        {
            Dispose();
        }
    
        public void Dispose()
        {
            // Clean up input actions
            editModeAction?.Disable();
            placeAction?.Disable();
            cancelAction?.Disable();
        
            // Clear dictionaries
            objectToUIItem?.Clear();
            uiItemToObject?.Clear();
            allListItems?.Clear();
            pendingThumbnails?.Clear();
        }
        
        private void HandleEditModeInput()
        {
            if (keyboard == null) return;
            
            // Q키로 편집 모드 토글
            if (keyboard.qKey.wasPressedThisFrame)
            {
                Debug.Log($"Q key pressed! Edit mode was: {isEditModeActive}, Carrying: {isCarrying}");
                
                if (isEditModeActive)
                {
                    // 편집 모드를 끄는 경우 - 완전 취소
                    Debug.Log("🔴 Turning OFF edit mode - CANCELLING everything");
                    isEditModeActive = false;
                    
                    if (isCarrying)
                    {
                        CompleteCancelCarrying();
                    }
                }
                else
                {
                    // 편집 모드를 키는 경우
                    Debug.Log("🟢 Turning ON edit mode");
                    isEditModeActive = true;
                }
            }
        }

        private void Update()
        {
            if (isEditModeActive)
            {
                HandleEditModeInput();
        
                if (isCarrying && carriedObject != null)
                {
                    UpdateCarriedObjectState();
                }
            }
    
            UpdatePlacementUI();
        }

        private void UpdateCarriedObjectState()
        {
            UpdateObjectPosition();
            CheckPlacementValidity();
            HandlePlacementInput();
            
            
            HandleRotationAndScalingInput();    // ← 이 줄을 추가
        }

        private void CreateDefaultPlacementMaterials()
        {
            if (validPlacementMaterial == null)
            {
                validPlacementMaterial = new Material(Shader.Find("HDRP/Lit"));
                validPlacementMaterial.SetColor("_BaseColor", new Color(0, 1, 0, 0.7f)); // 반투명 초록색
                validPlacementMaterial.SetFloat("_Metallic", 0f);
                validPlacementMaterial.SetFloat("_Smoothness", 0.5f);
                validPlacementMaterial.SetFloat("_SurfaceType", 1); // Transparent
            }
            
            if (invalidPlacementMaterial == null)
            {
                invalidPlacementMaterial = new Material(Shader.Find("HDRP/Lit"));
                invalidPlacementMaterial.SetColor("_BaseColor", new Color(1, 0, 0, 0.7f)); // 반투명 빨간색
                invalidPlacementMaterial.SetFloat("_Metallic", 0f);
                invalidPlacementMaterial.SetFloat("_Smoothness", 0.5f);
                invalidPlacementMaterial.SetFloat("_SurfaceType", 1); // Transparent
            }
        }
        
        private void CreatePlacementUI()
        {
            // 캔버스가 없으면 자동으로 생성
            if (placementUICanvas == null)
            {
                GameObject canvasGO = new GameObject("PlacementUI_Canvas");
                placementUICanvas = canvasGO.AddComponent<Canvas>();
                placementUICanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                placementUICanvas.sortingOrder = 1000; // 다른 UI보다 위에 표시
                
                // Canvas Scaler 추가
                CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                
                // GraphicRaycaster 추가
                canvasGO.AddComponent<GraphicRaycaster>();
            }
            
            // 텍스트가 없으면 자동으로 생성
            if (placementText == null)
            {
                GameObject textGO = new GameObject("PlacementText");
                textGO.transform.SetParent(placementUICanvas.transform, false);
                
                // RectTransform 먼저 추가 (UI 오브젝트에는 자동으로 추가되지 않을 수 있음)
                RectTransform rectTransform = textGO.AddComponent<RectTransform>();
                
                placementText = textGO.AddComponent<TextMeshProUGUI>();
                placementText.text = "Press E Key to place";
                placementText.fontSize = 24;
                placementText.color = Color.white;
                placementText.alignment = TextAlignmentOptions.Left;
                
                // Canvas 업데이트 강제 실행
                Canvas.ForceUpdateCanvases();
                
                // 이제 안전하게 RectTransform 설정
                if (rectTransform != null)
                {
                    // 텍스트 위치 설정 (화면 중앙 약간 아래)
                    rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                    rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                    rectTransform.anchoredPosition = Vector2.zero;
                    rectTransform.sizeDelta = new Vector2(400, 50);
                }
                else
                {
                    Debug.LogError("RectTransform을 가져올 수 없습니다!");
                    return;
                }
                
                // 배경 추가 (가독성을 위해)
                Image background = textGO.AddComponent<Image>();
                if (background != null)
                {
                    background.color = new Color(0, 0, 0, 0.7f); // 반투명 검은색
                }
            }
            
            // 처음에는 숨김
            if (placementUICanvas != null)
            {
                placementUICanvas.gameObject.SetActive(false);
            }
        }

        private void UpdatePlacementUI()
        {
            if (placementUICanvas == null || placementText == null) 
            {
                Debug.LogWarning("PlacementUI 컴포넌트가 null입니다. CreatePlacementUI 호출을 재시도합니다.");
                CreatePlacementUI();
                return;
            }
    
            // UI 요소들이 여전히 null인지 재확인
            if (placementUICanvas == null || placementText == null) 
            {
                Debug.LogError("PlacementUI 생성에 실패했습니다.");
                return;
            }
    
            // 편집 모드이고 운반 중일 때만 UI 표시
            bool shouldShowUI = isCarrying && isEditModeActive;

            if (shouldShowUI)
            {
                if (!placementUICanvas.gameObject.activeSelf)
                {
                    placementUICanvas.gameObject.SetActive(true);
                    Debug.Log("🟢 UI shown");
                }

                // 항상 설치 가능하게 표시
                var scale = scaleValue * 100f;
                placementText.text = $"Press E Key to place\nPress R Key to rotate\nScroll to change scale: {scale:F2}%\nPress ESC to cancel";
                placementText.color = Color.green;

                // 카메라 시선 방향에 텍스트 배치
                if (playerCamera != null)
                {
                    // 카메라 중앙에서 약간 위쪽에 배치
                    Vector2 screenCenter = new Vector2(Screen.width * 0.7f, Screen.height * 0.6f);

                    RectTransform rectTransform = placementText.GetComponent<RectTransform>();
                    if (rectTransform != null)
                    {
                        rectTransform.position = screenCenter;
                    }
                    else
                    {
                        Debug.LogError("PlacementText의 RectTransform을 가져올 수 없습니다!");
                    }
                }
            }
            else
            {
                if (placementUICanvas.gameObject.activeSelf)
                {
                    placementUICanvas.gameObject.SetActive(false);
                    Debug.Log("🔴 UI hidden");
                }
            }
        }
        
        private string CleanName(string original)
        {
            var clean = original.Replace("(Clone)", "").Replace("_", " ").Trim();
            return char.ToUpper(clean[0]) + clean.Substring(1);
        }

        /// <summary>
        /// 동적으로 생성된 오브젝트를 리스트에 추가
        /// </summary>
        public void AddObjectToList(GameObject targetObject, string displayName = null)
        {
            if (targetObject == null || objectToUIItem.ContainsKey(targetObject))
                return;

            // 표시할 이름 결정
            string itemName = !string.IsNullOrEmpty(displayName) ? displayName : targetObject.name;

            // UI 아이템 생성
            GameObject uiItemObj = Instantiate(objectToUIItemPrefab, contentParent);
            ObjectItemController listItem = uiItemObj.GetComponent<ObjectItemController>();
            
            if (listItem == null)
            {
                listItem = uiItemObj.AddComponent<ObjectItemController>();
            }

            // 리스트 아이템 초기화
            listItem.Initialize(itemName, targetObject, this);

            // 오브젝트 클릭 이벤트 연결
            listItem.OnObjectItemClicked += OnObjectClickedForPlacement;

            // 딕셔너리에 등록
            objectToUIItem.Add(targetObject, listItem);
            uiItemToObject.Add(listItem, targetObject);
            allListItems.Add(listItem);

            // 썸네일이 대기 중이라면 즉시 적용
            if (pendingThumbnails.TryGetValue(targetObject, out var texture))
            {
                listItem.SetThumbnail(texture);
                pendingThumbnails.Remove(targetObject);
                Debug.Log($"[ObjectListManager] ✅ 대기 중이던 썸네일 적용 완료: {targetObject.name}");
            }
            
            Debug.Log($"[ObjectListManager] Added {itemName} to object list");
        }

        /// <summary>
        /// 오브젝트를 리스트에서 제거
        /// </summary>
        public void RemoveObjectFromList(GameObject targetObject)
        {
            if (targetObject == null || !objectToUIItem.ContainsKey(targetObject))
                return;

            ObjectItemController listItem = objectToUIItem[targetObject];
            
            // 현재 운반 중인 오브젝트라면 운반 취소
            if (carriedObject == targetObject)
            {
                CancelCarrying();
            }
            
            // 선택된 오브젝트였다면 선택 해제
            if (currentSelectedObject == targetObject)
            {
                DeselectObject();
            }

            // 이벤트 연결 해제
            if (listItem != null)
            {
                listItem.OnObjectItemClicked -= OnObjectClickedForPlacement;
            }

            // 딕셔너리에서 제거
            objectToUIItem.Remove(targetObject);
            uiItemToObject.Remove(listItem);
            allListItems.Remove(listItem);

            // UI 오브젝트 삭제
            if (listItem != null && listItem.gameObject != null)
            {
                Destroy(listItem.gameObject);
            }

            Debug.Log($"[ObjectListManager] Removed {targetObject.name} from object list");
        }

        /// <summary>
        /// 모든 오브젝트를 리스트에서 제거
        /// </summary>
        public void ClearObjectList()
        {
            // 운반 중이라면 취소
            if (isCarrying)
            {
                CancelCarrying();
            }

            // 모든 UI 아이템 삭제
            foreach (ObjectItemController item in allListItems)
            {
                if (item != null)
                {
                    item.OnObjectItemClicked -= OnObjectClickedForPlacement;
                    if (item.gameObject != null)
                    {
                        Destroy(item.gameObject);
                    }
                }
            }

            // 딕셔너리와 리스트 클리어
            objectToUIItem.Clear();
            uiItemToObject.Clear();
            allListItems.Clear();
            
            // 선택 상태 초기화
            currentSelectedObject = null;
            currentSelectedUIItem = null;

            Debug.Log("[ObjectListManager] Cleared all objects from list");
        }

        /// <summary>
        /// UI 아이템이 클릭되었을 때 호출됨
        /// </summary>
        public void OnUIItemClicked(ObjectItemController clickedItem)
        {
            if (!uiItemToObject.ContainsKey(clickedItem))
                return;

            GameObject targetObject = uiItemToObject[clickedItem];
            SelectObject(targetObject, clickedItem);
        }

        private void CheckPlacementValidity()
        {
            if (carriedObject == null) return;
    
            Vector3 currentPosition = carriedObject.transform.position;
            bool positionIsValid = IsPositionClearOfOtherObjects(currentPosition);
    
            if (positionIsValid && !canPlace)
            {
                canPlace = true;
                UpdateObjectMaterial();
                Debug.Log("✅ 설치 가능한 위치");
            }
            else if (!positionIsValid && canPlace)
            {
                canPlace = false;
                UpdateObjectMaterial();
                Debug.Log("❌ 설치 불가능한 위치 - 다른 오브젝트와 겹침");
            }
        }

        private void UpdateObjectMaterial()
        {
            if (carriedObjectRenderer == null) return;
            
            // 항상 초록색 (설치 가능) 머티리얼 사용
            if (validPlacementMaterial != null)
            {
                carriedObjectRenderer.material = validPlacementMaterial;
            }
        }

        /// <summary>
        /// 편집 모드 중 R키로 회전, 마우스 휠로 스케일 조정
        /// </summary>
        private void HandleRotationAndScalingInput()
        {
            if (carriedObject == null || keyboard == null || mouse == null || !isEditModeActive)
                return;

            // 1) R키 누르면 Y축으로 회전
            if (keyboard.rKey.wasPressedThisFrame)
            {
                carriedObject.transform.Rotate(0f, rotationAngle, 0f, Space.World);
                Debug.Log($"↻ Rotated by {rotationAngle}° around Y-axis");
            }

            // 2) 마우스 휠 입력으로 스케일 조정
            Vector2 scrollDelta = mouse.scroll.ReadValue();
            if (Mathf.Abs(scrollDelta.y) > 0f)
            {
                // 비율 계산 (스크롤 위로 +, 아래로 -)
                float factor = 1f + scrollDelta.y * scaleSpeed;
                Vector3 currentScale = carriedObject.transform.localScale;
                Vector3 newScale = currentScale * factor;

                // 최소/최대 범위 클램프
                float clamped = Mathf.Clamp(newScale.x, scaleLimits.x, scaleLimits.y);
                newScale = Vector3.one * clamped;

                carriedObject.transform.localScale = newScale;
                scaleValue = newScale.x;
                Debug.Log($"⇱ Scaled to {newScale.x:F2}");
            }
        }
        
        private void HandlePlacementInput()
        {
            if (keyboard == null || !isEditModeActive) return;
    
            try
            {
                if (keyboard.eKey.wasPressedThisFrame)
                {
                    PlaceObject();
                }
        
                if (keyboard.escapeKey.wasPressedThisFrame)
                {
                    CompleteCancelCarrying();
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Error in HandlePlacementInput: {e.Message}");
            }
        }
        
        private void UpdateObjectPosition()
        {
            if (carriedObject == null || mouse == null || playerCamera == null) return;

            Vector2 currentMousePos = mouse.position.ReadValue();
            lastMousePosition = currentMousePos;

            // 새로운 타겟 위치 계산
            Vector3 newTargetPosition = CalculateTargetPosition(currentMousePos);
    
            // 표면 붙기 로직 적용
            newTargetPosition = HandleSurfaceSticking(newTargetPosition);
    
            // 카메라 주변 제약 적용
            newTargetPosition = ConstrainPositionAroundCamera(newTargetPosition);

            targetObjectPosition = newTargetPosition;
            lastPositionUpdateTime = Time.time;
            isPositionStable = false;

            Debug.Log($"🎯 새 타겟 위치: {targetObjectPosition}, 붙기 상태: {isStickingToSurface}");

            UpdateToTargetPosition();
        }
        
        /// <summary>
        /// 표면 붙기 로직 처리
        /// </summary>
        private Vector3 HandleSurfaceSticking(Vector3 targetPos)
        {
            Vector3 cameraPos = playerCamera.transform.position;
            float distanceFromCamera = Vector3.Distance(targetPos, cameraPos);
    
            // 카메라와 너무 멀어지면 붙기 해제
            if (isStickingToSurface && distanceFromCamera > maxStickingDistance)
            {
                Debug.Log("📏 카메라와 거리가 멀어져 표면 붙기 해제");
                isStickingToSurface = false;
                return targetPos;
            }
    
            // 현재 붙어있는 상태라면 표면을 따라 이동
            if (isStickingToSurface)
            {
                return MoveAlongSurface(targetPos);
            }
    
            // 새로운 표면 충돌 체크
            return CheckForNewSurfaceCollision(targetPos);
        }
        
        /// <summary>
        /// 새로운 표면 충돌 체크
        /// </summary>
        private Vector3 CheckForNewSurfaceCollision(Vector3 targetPos)
        {
            if (carriedObject == null) return targetPos;
    
            Vector3 currentPos = carriedObject.transform.position;
            Vector3 direction = (targetPos - currentPos).normalized;
            float distance = Vector3.Distance(currentPos, targetPos);
    
            LayerMask surfaceMask = LayerMask.GetMask("Wall", "Floor", "Ground", "Default");
    
            float objectRadius = GetObjectRadius();
            RaycastHit hit;
    
            // 구체 캐스트로 충돌 감지
            if (Physics.SphereCast(currentPos, objectRadius, direction, out hit, distance, surfaceMask))
            {
                // 표면에 붙기 시작
                isStickingToSurface = true;
                stickingSurfaceNormal = hit.normal;
                stickingSurfacePoint = hit.point;
        
                // 표면에서 살짝 떨어진 위치로 조정
                Vector3 stickPosition = hit.point + hit.normal * (objectRadius + 0.05f);
        
                Debug.Log($"🔗 표면에 붙기 시작: {hit.collider.name}");
                return stickPosition;
            }
    
            return targetPos;
        }

        /// <summary>
        /// 표면을 따라 이동
        /// </summary>
        private Vector3 MoveAlongSurface(Vector3 targetPos)
        {
            if (carriedObject == null) return targetPos;
            
            Vector3 currentPos = carriedObject.transform.position;
            
            // 현재 표면이 여전히 유효한지 체크
            if (!IsCurrentSurfaceValid(currentPos))
            {
                Debug.Log("❌ 현재 표면이 유효하지 않음, 붙기 해제");
                isStickingToSurface = false;
                return targetPos;
            }
            
            // 타겟 위치를 표면에 투영
            Vector3 projectedTarget = ProjectPointOntoSurface(targetPos);
            
            // 표면을 벗어나지 않도록 제한
            float objectRadius = GetObjectRadius();
            Vector3 finalPosition = projectedTarget + stickingSurfaceNormal * (objectRadius + 0.05f);
            
            Debug.Log($"🏃 표면을 따라 이동: {finalPosition}");
            return finalPosition;
        }

        /// <summary>
        /// 현재 표면이 여전히 유효한지 체크
        /// </summary>
        private bool IsCurrentSurfaceValid(Vector3 currentPos)
        {
            LayerMask surfaceMask = LayerMask.GetMask("Wall", "Floor", "Ground", "Default");
            float objectRadius = GetObjectRadius();
            
            // 현재 위치에서 표면 쪽으로 레이캐스트
            RaycastHit hit;
            if (Physics.Raycast(currentPos, -stickingSurfaceNormal, out hit, objectRadius + 0.2f, surfaceMask))
            {
                // 같은 표면인지 확인 (거리와 법선으로 판단)
                float distanceDiff = Vector3.Distance(hit.point, stickingSurfacePoint);
                float normalDiff = Vector3.Angle(hit.normal, stickingSurfaceNormal);
                
                return distanceDiff < 1f && normalDiff < 30f;
            }
            
            return false;
        }

        /// <summary>
        /// 점을 표면에 투영
        /// </summary>
        private Vector3 ProjectPointOntoSurface(Vector3 point)
        {
            // 표면 평면에 점을 투영
            Vector3 pointToSurface = point - stickingSurfacePoint;
            float distanceToPlane = Vector3.Dot(pointToSurface, stickingSurfaceNormal);
            Vector3 projectedPoint = point - stickingSurfaceNormal * distanceToPlane;
            
            return projectedPoint;
        }

        /// <summary>
        /// 오브젝트 반경 계산
        /// </summary>
        private float GetObjectRadius()
        {
            if (carriedObject == null) return 0.5f;
            
            if (carriedObject.TryGetComponent<Collider>(out Collider objCollider))
            {
                return Mathf.Max(objCollider.bounds.size.x, objCollider.bounds.size.z) * 0.5f;
            }
            
            return 0.5f;
        }

        private Vector3 CalculateTargetPosition(Vector2 mousePos)
        {
            Ray ray = playerCamera.ScreenPointToRay(mousePos);
    
            // 카메라 기준으로 위치 계산
            Vector3 cameraPosition = playerCamera.transform.position;
            Vector3 cameraForward = playerCamera.transform.forward;
    
            // 1단계: 바닥 레이캐스트 시도
            RaycastHit hit;
            LayerMask floorOnlyMask = LayerMask.GetMask("Ground", "Floor", "Terrain");
    
            Vector3 targetPosition;
    
            if (Physics.Raycast(ray, out hit, maxPlacementDistance, floorOnlyMask))
            {
                // 바닥에 hit했을 때
                targetPosition = hit.point;
        
                // 카메라에서 너무 멀거나 가까우면 제한
                float distanceFromCamera = Vector3.Distance(cameraPosition, targetPosition);
                if (distanceFromCamera < 1f || distanceFromCamera > maxPlacementDistance)
                {
                    // 카메라 앞 고정 거리로 설정
                    targetPosition = cameraPosition + cameraForward * cameraFollowDistance;
                }
        
                Debug.Log($"🎯 바닥 hit: {targetPosition} (카메라 거리: {distanceFromCamera:F2})");
            }
            else
            {
                // 바닥이 없으면 카메라 앞 고정 거리
                targetPosition = cameraPosition + cameraForward * cameraFollowDistance;
                targetPosition.y += cameraFollowHeight; // 높이 오프셋 적용
                Debug.Log($"🎯 카메라 앞 고정 위치: {targetPosition}");
            }
    
            // 2단계: 벽 회피
            targetPosition = AvoidWallCollision(targetPosition);
    
            // 3단계: 카메라 기준 거리 제한 (플레이어 기준 아님)
            return ConstrainPositionAroundCamera(targetPosition);
        }

        /// <summary>
        /// 카메라 기준으로 위치 제한
        /// </summary>
        private Vector3 ConstrainPositionAroundCamera(Vector3 targetPosition)
        {
            if (playerCamera == null) return targetPosition;
    
            Vector3 cameraPos = playerCamera.transform.position;
            float distanceToTarget = Vector3.Distance(cameraPos, targetPosition);
    
            // 카메라에서 너무 가까우면 조정
            float actualMinDistance = 1.5f; // 카메라 최소 거리
            if (distanceToTarget < actualMinDistance)
            {
                Vector3 directionToTarget = (targetPosition - cameraPos).normalized;
                Vector3 adjustedPosition = cameraPos + directionToTarget * actualMinDistance;
                Debug.Log($"🔧 카메라에서 너무 가까워서 조정: {distanceToTarget:F2} -> {actualMinDistance:F2}");
                return adjustedPosition;
            }
    
            // 카메라에서 너무 멀면 조정
            float actualMaxDistance = maxPlacementDistance;
            if (distanceToTarget > actualMaxDistance)
            {
                Vector3 directionToTarget = (targetPosition - cameraPos).normalized;
                Vector3 adjustedPosition = cameraPos + directionToTarget * actualMaxDistance;
                Debug.Log($"🔧 카메라에서 너무 멀어서 조정: {distanceToTarget:F2} -> {actualMaxDistance:F2}");
                return adjustedPosition;
            }
    
            return targetPosition;
        }

        /// <summary>
        /// 벽과의 충돌을 방지하기 위한 위치 조정
        /// </summary>
        private Vector3 AvoidWallCollision(Vector3 targetPosition)
        {
            if (carriedObject == null) return targetPosition;
            
            // 벽 감지용 레이어마스크 (벽과 장애물만)
            LayerMask wallMask = LayerMask.GetMask("Wall", "Obstacle", "Default");
            
            // 오브젝트 크기 고려
            float objectSize = 0.5f;
            Collider carriedCollider = carriedObject.GetComponent<Collider>();
            if (carriedCollider != null)
            {
                Bounds bounds = carriedCollider.bounds;
                objectSize = Mathf.Max(bounds.size.x, bounds.size.z) * 0.5f;
            }
            
            // 벽과의 충돌 검사
            Collider[] walls = Physics.OverlapSphere(targetPosition, objectSize + 0.2f, wallMask);
            
            if (walls.Length > 0)
            {
                // 벽이 감지되면 플레이어 쪽으로 당기기
                Vector3 playerPos = playerTransform.position;
                Vector3 directionToPlayer = (playerPos - targetPosition).normalized;
                
                // 벽에서 안전한 거리만큼 떨어뜨리기
                Vector3 safePosition = targetPosition + directionToPlayer * (objectSize + 0.5f);
                
                Debug.Log($"🚧 벽 회피: {targetPosition} -> {safePosition}");
                return safePosition;
            }
            
            return targetPosition;
        }

        private void UpdateToTargetPosition()
        {
            if (carriedObject == null || isPositionLocked) return;
    
            Vector3 currentPos = carriedObject.transform.position;
            float timeSinceUpdate = Time.time - lastPositionUpdateTime;
    
            if (!isPositionStable)
            {
                Vector3 desiredPosition = targetObjectPosition;
        
                // 안전성 검사 (간단하게)
                if (IsPositionSafeForPlacement(desiredPosition))
                {
                    // SmoothDamp를 사용한 더 부드러운 이동
                    Vector3 newPosition = Vector3.SmoothDamp(
                        currentPos, 
                        desiredPosition, 
                        ref smoothVelocity, 
                        1f / positionSmoothSpeed, 
                        Mathf.Infinity, 
                        Time.deltaTime
                    );
            
                    carriedObject.transform.position = newPosition;
            
                    // 목표에 도달했는지 확인 (더 관대한 기준)
                    float distanceToTarget = Vector3.Distance(newPosition, desiredPosition);
                    if (distanceToTarget < 0.2f && smoothVelocity.magnitude < 0.5f)
                    {
                        carriedObject.transform.position = desiredPosition;
                        stablePosition = desiredPosition;
                        lastValidPosition = desiredPosition;
                        isPositionStable = true;
                        smoothVelocity = Vector3.zero; // 속도 초기화
                
                        Debug.Log($"✅ 목표 위치 도달 및 안정화: {desiredPosition}");
                    }
                }
                else
                {
                    // 안전하지 않으면 현재 위치에서 안정화
                    Debug.Log($"⚠️ 위치가 안전하지 않음, 현재 위치에서 안정화");
                    stablePosition = currentPos;
                    lastValidPosition = currentPos;
                    isPositionStable = true;
                    smoothVelocity = Vector3.zero;
                }
            }
        }
        
        /// <summary>
        /// 위치가 배치하기에 안전한지 간단히 확인
        /// </summary>
        private bool IsPositionSafeForPlacement(Vector3 position)
        {
            if (carriedObject == null) return true;
    
            // 카메라와의 거리 확인
            if (playerCamera != null)
            {
                float cameraDistance = Vector3.Distance(playerCamera.transform.position, position);
                if (cameraDistance < 1f)
                {
                    return false;
                }
            }
    
            // 다른 오브젝트와의 충돌만 간단히 확인
            float checkRadius = 0.3f; // 더 작은 반경
            LayerMask interactableObjectMask = LayerMask.GetMask("InteractableObject", "Furniture");
            Collider[] overlapping = Physics.OverlapSphere(position, checkRadius, interactableObjectMask);
    
            foreach (Collider col in overlapping)
            {
                if (col.gameObject == carriedObject) continue;
        
                InteractableObject otherInteractable = col.GetComponent<InteractableObject>();
                if (otherInteractable != null)
                {
                    float distance = Vector3.Distance(position, col.transform.position);
                    if (distance < minDistanceFromOtherObjects * 0.8f) // 더 관대하게
                    {
                        return false;
                    }
                }
            }
    
            return true;
        }

        private void CompleteCancelCarrying()
        {
            if (carriedObject == null) 
            {
                Debug.Log("❌ No object to cancel");
                return;
            }
            
            Debug.Log($"🔄 COMPLETE CANCEL for: {carriedObject.name}");
            
            // 원래 위치와 회전으로 즉시 복원
            carriedObject.transform.position = originalPosition;
            carriedObject.transform.rotation = originalRotation;
            
            // 원래 머티리얼로 즉시 복원
            if (carriedObjectRenderer != null && originalMaterial != null)
            {
                carriedObjectRenderer.material = originalMaterial;
                Debug.Log("✅ Material restored");
            }
            
            // 물리 상태 즉시 복원
            Rigidbody rb = carriedObject.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = originalKinematic;
                rb.useGravity = originalUseGravity;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                Debug.Log("✅ Physics restored");
            }
            
            // 충돌체 상태 즉시 복원
            Collider col = carriedObject.GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = originalIsTrigger;
                Debug.Log("✅ Collider restored");
            }

            // UI 상태 즉시 복원
            if (objectToUIItem.TryGetValue(carriedObject, out var uiItem))
            {
                uiItem.OnLinkedObjectReleased();
                Debug.Log("✅ UI item state restored");
            }
            
            // 이벤트 발생
            OnObjectCarryCancelled?.Invoke(carriedObject);
            
            // 모든 상태 완전 초기화
            carriedObject = null;
            carriedInteractable = null;
            carriedObjectRenderer = null;
            originalMaterial = null;
            isCarrying = false;
            canPlace = false;
            isObjectPlaced = false;
            
            Debug.Log($"🔄 All states reset - isCarrying: {isCarrying}");
        }

        /// <summary>
        /// 오브젝트가 배치를 위해 클릭되었을 때 호출됨
        /// </summary>
        public void OnObjectClickedForPlacement(GameObject targetObject)
        {
            Debug.Log($"🖱️ UI clicked for object: {targetObject.name}");
            Debug.Log($"Current state - carrying: {isCarrying}, edit mode: {isEditModeActive}");
            
            // 이미 운반 중인 경우
            if (isCarrying)
            {
                if (carriedObject != targetObject)
                {
                    Debug.Log("🔄 Switching to different object");
                    CompleteCancelCarrying();
                    isEditModeActive = true;
                    StartCarrying(targetObject);
                }
                else
                {
                    Debug.Log("🔄 Same object clicked - cancelling");
                    CompleteCancelCarrying();
                    isEditModeActive = false;
                }
            }
            // 운반 중이 아닌 경우
            else if (targetObject != null)
            {
                Debug.Log("🟢 Starting new carry");
                isEditModeActive = true;
                StartCarrying(targetObject);
            }
        }

        public void StartCarrying(GameObject obj)
        {
            if (obj == null) return;
    
            Debug.Log($"🚀 Starting to carry: {obj.name}");
    
            carriedObject = obj;
            carriedInteractable = obj.GetComponent<InteractableObject>();
            carriedObjectRenderer = obj.GetComponent<Renderer>();
    
            // 원래 설정 저장
            originalPosition = obj.transform.position;
            originalRotation = obj.transform.rotation;
            lastValidPosition = originalPosition; // 초기 유효 위치 설정
            isPositionBlocked = false; // 블록 상태 초기화
    
            // 위치 안정화 변수 초기화
            targetObjectPosition = originalPosition;
            stablePosition = originalPosition;
            lastMousePosition = mouse != null ? mouse.position.ReadValue() : Vector2.zero;
            lastPositionUpdateTime = Time.time;
            isPositionStable = true;
    
            if (carriedObjectRenderer != null)
            {
                originalMaterial = carriedObjectRenderer.sharedMaterial;
            }
    
            // Rigidbody 설정 저장 및 변경
            Rigidbody rb = carriedObject.GetComponent<Rigidbody>();
            if (rb != null)
            {
                originalKinematic = rb.isKinematic;
                originalUseGravity = rb.useGravity;
                rb.isKinematic = true;
                rb.useGravity = false;
                // 속도 초기화로 떨림 방지
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
    
            // Collider 설정 저장 및 변경
            Collider col = carriedObject.GetComponent<Collider>();
            if (col != null)
            {
                originalIsTrigger = col.isTrigger;
                // 운반 중에는 트리거로 설정하지 않음 (충돌 검사를 위해)
                // col.isTrigger = true;
            }
    
            isCarrying = true;
            canPlace = true; // 항상 설치 가능
            isObjectPlaced = false;

            // UI 업데이트
            if (objectToUIItem.TryGetValue(obj, out var uiItem))
            {
                uiItem.OnLinkedObjectGrabbed();
            }
    
            OnObjectCarryStarted?.Invoke(obj);
            Debug.Log($"✅ Carrying started - isCarrying: {isCarrying}, editMode: {isEditModeActive}");
        }

        private void PlaceObject()
        {
            if (carriedObject == null) return;
            
            Debug.Log($"📍 Placing object: {carriedObject.name} at {carriedObject.transform.position}");
            
            // 원래 머티리얼로 복원
            if (carriedObjectRenderer != null && originalMaterial != null)
            {
                carriedObjectRenderer.material = originalMaterial;
            }
            
            // 물리 복원
            Rigidbody rb = carriedObject.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = originalKinematic;
                rb.useGravity = originalUseGravity;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            
            // 충돌체 복원
            Collider col = carriedObject.GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = originalIsTrigger;
            }

            // UI 업데이트
            if (objectToUIItem.TryGetValue(carriedObject, out var uiItem))
            {
                uiItem.OnLinkedObjectReleased();
            }
            
            OnObjectPlaced?.Invoke(carriedObject);
            
            // Carrying 상태 해제
            carriedObject = null;
            carriedInteractable = null;
            carriedObjectRenderer = null;
            originalMaterial = null;
            isCarrying = false;
            canPlace = false;
            isObjectPlaced = true;
            
            Debug.Log("✅ Object placed successfully!");
        }
        
        private void CancelCarrying()
        {
            if (carriedObject == null) return;
            
            Debug.Log($"Cancelling carry for: {carriedObject.name}");
            
            // 원래 위치로 복원
            carriedObject.transform.position = originalPosition;
            carriedObject.transform.rotation = originalRotation;
            
            // 원래 머티리얼로 복원
            if (carriedObjectRenderer != null && originalMaterial != null)
            {
                carriedObjectRenderer.material = originalMaterial;
            }
            
            // 물리 복원
            Rigidbody rb = carriedObject.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = originalKinematic;
                rb.useGravity = originalUseGravity;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            
            // 충돌체 복원
            Collider col = carriedObject.GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = originalIsTrigger;
            }

            // UI 업데이트
            if (objectToUIItem.TryGetValue(carriedObject, out var uiItem))
            {
                uiItem.OnLinkedObjectReleased();
            }
            
            OnObjectCarryCancelled?.Invoke(carriedObject);
            
            // Carrying 상태 해제
            ResetCarryingState();
        }
        
        private void ResetCarryingState()
        {
            carriedObject = null;
            carriedInteractable = null;
            carriedObjectRenderer = null;
            originalMaterial = null;
            isCarrying = false;
            canPlace = false;
            isObjectPlaced = false;
        }

        /// <summary>
        /// 오브젝트 선택
        /// </summary>
        public void SelectObject(GameObject targetObject, ObjectItemController correspondingUIItem = null)
        {
            // 이전 선택 해제
            if (currentSelectedObject != null)
            {
                DeselectObject();
            }

            // 새로운 오브젝트 선택
            currentSelectedObject = targetObject;
            currentSelectedUIItem = correspondingUIItem ?? objectToUIItem.GetValueOrDefault(targetObject);

            // UI 아이템 하이라이트
            if (currentSelectedUIItem != null)
            {
                currentSelectedUIItem.SetSelected(true);
            }

            // 이벤트 발생
            OnObjectSelected?.Invoke(targetObject);
            scaleValue = targetObject.transform.localScale.x;

            Debug.Log($"[ObjectListManager] Selected object: {targetObject.name}");
        }

        public void RegisterPendingThumbnail(GameObject target, Texture2D texture)
        {
            if (objectToUIItem.ContainsKey(target))
            {
                objectToUIItem[target].SetThumbnail(texture);
                Debug.Log($"[ObjectListManager] ✅ 즉시 썸네일 적용됨: {target.name}");
            }
            else
            {
                pendingThumbnails[target] = texture;
                Debug.Log($"[ObjectListManager] ⏳ 썸네일 대기 등록됨: {target.name}");
            }
        }
        
        /// <summary>
        /// 오브젝트 선택 해제
        /// </summary>
        public void DeselectObject()
        {
            if (currentSelectedObject == null)
                return;

            GameObject previousObject = currentSelectedObject;

            // UI 아이템 하이라이트 해제
            if (currentSelectedUIItem != null)
            {
                currentSelectedUIItem.SetSelected(false);
            }

            // 선택 상태 초기화
            currentSelectedObject = null;
            currentSelectedUIItem = null;

            // 이벤트 발생
            OnObjectDeselected?.Invoke(previousObject);

            Debug.Log($"[ObjectListManager] Deselected object: {previousObject.name}");
        }

        /// <summary>
        /// 지정된 위치가 다른 오브젝트들과 겹치지 않는지 확인 (벽 제외)
        /// </summary>
        private bool IsPositionClearOfOtherObjects(Vector3 position)
        {
            if (carriedObject == null) return true;
    
            // 플레이어와 너무 가까운지 먼저 확인
            if (playerTransform != null)
            {
                float playerDistance = Vector3.Distance(position, playerTransform.position);
                if (playerDistance < minDistanceFromPlayer * 0.5f) // 더 관대하게
                {
                    Debug.Log($"❌ 플레이어와 너무 가까움: {playerDistance:F2}");
                    return false;
                }
            }
    
            // 오브젝트 크기 확인
            float checkRadius = positionCheckRadius;
            Collider carriedCollider = carriedObject.GetComponent<Collider>();
            if (carriedCollider != null)
            {
                Bounds bounds = carriedCollider.bounds;
                checkRadius = Mathf.Max(bounds.size.x, bounds.size.z) * 0.4f; // 더 작은 반경
            }
    
            // 다른 InteractableObject만 검사 (벽과 바닥 제외)
            LayerMask interactableObjectMask = LayerMask.GetMask("InteractableObject", "Furniture");
            Collider[] overlapping = Physics.OverlapSphere(position, checkRadius, interactableObjectMask);
    
            foreach (Collider col in overlapping)
            {
                // 자기 자신은 제외
                if (col.gameObject == carriedObject) continue;
        
                // InteractableObject인 경우만 거리 검사
                InteractableObject otherInteractable = col.GetComponent<InteractableObject>();
                if (otherInteractable != null)
                {
                    float distance = Vector3.Distance(position, col.transform.position);
                    if (distance < minDistanceFromOtherObjects)
                    {
                        Debug.Log($"❌ 다른 오브젝트와 겹침: {col.gameObject.name}, 거리: {distance:F2}");
                        return false;
                    }
                }
            }
    
            return true;
        }

        // 배치 관련 공용 메서드들
        public bool IsCarrying()
        {
            return isCarrying;
        }
    }
}