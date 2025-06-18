using UnityEngine;
using UnityEngine.InputSystem;

namespace RoomCreateScripts
{
    public class InteractableObject : MonoBehaviour
    {
        [Header("Object Info")] public string objectName = "";
        public string description = "";

        [Header("Visual Feedback")] public Material highlightMaterial;
        public Material originalMaterial;

        private Renderer objectRenderer;
        private bool isHighlighted = false;
        private bool isMouseOver = false;
        private Camera mainCamera;

        // New Input System
        private Mouse mouse;
        private PlayerInput playerInput;

        // ObjectItemController와의 연결 (UI에서 이 오브젝트를 제어하는 컨트롤러)
        private ObjectItemController linkedItemController;
        
        // ObjectListManager 참조 (배치 기능)
        private ObjectListManager listManager;

        private void Start()
        {
            objectRenderer = GetComponent<Renderer>();
            if (objectRenderer != null)
            {
                originalMaterial = objectRenderer.material;
            }

            // 메인 카메라 찾기
            mainCamera = Camera.main;
            if (mainCamera == null)
            {
                mainCamera = FindObjectOfType<Camera>();
            }

            // New Input System 초기화
            mouse = Mouse.current;
            playerInput = FindObjectOfType<PlayerInput>();

            // ObjectListManager 찾기
            listManager = FindObjectOfType<ObjectListManager>();

            // 오브젝트 이름이 비어있으면 부모 GameObject 이름 사용
            if (string.IsNullOrEmpty(objectName))
            {
                // 부모가 있으면 부모 이름 사용, 없으면 자신의 이름 사용
                objectName = transform.parent != null ? transform.parent.name : gameObject.name;
            }

            // 기본 하이라이트 머티리얼 생성 (HDRP용)
            if (highlightMaterial == null)
            {
                highlightMaterial = new Material(Shader.Find("HDRP/Lit"));
                highlightMaterial.SetColor("_BaseColor", Color.yellow);
                highlightMaterial.SetFloat("_Metallic", 0f);
                highlightMaterial.SetFloat("_Smoothness", 0.5f);
                // Emission 추가로 더 눈에 띄게
                highlightMaterial.EnableKeyword("_EMISSION");
                highlightMaterial.SetColor("_EmissionColor", Color.yellow * 0.3f);
            }
        }

        private void Update()
        {
            if (mainCamera == null || mouse == null) return;

            // 마우스 위치 가져오기 (New Input System)
            Vector2 mousePosition = mouse.position.ReadValue();
            Ray ray = mainCamera.ScreenPointToRay(mousePosition);
            RaycastHit hit;

            bool hitThisObject = false;
            
            if (Physics.Raycast(ray, out hit))
            {
                // 이 오브젝트가 맞았는지 확인 (자신 또는 부모/자식 포함)
                if (hit.collider.gameObject == gameObject || 
                    hit.collider.transform.IsChildOf(transform) || 
                    transform.IsChildOf(hit.collider.transform))
                {
                    hitThisObject = true;
                    
                    // 마우스가 처음 들어왔을 때
                    if (!isMouseOver)
                    {
                        isMouseOver = true;
                        OnMouseEnterCustom();
                    }
                    
                    // 마우스 클릭 감지 (New Input System)
                    if (mouse.leftButton.wasPressedThisFrame)
                    {
                        OnMouseDownCustom();
                    }
                }
            }
            
            // 마우스가 벗어났을 때
            if (!hitThisObject && isMouseOver)
            {
                isMouseOver = false;
                OnMouseExitCustom();
            }
        }

        // Input System 액션을 통한 클릭 처리 (선택사항)
        public void OnClick(InputAction.CallbackContext context)
        {
            if (context.performed && isMouseOver)
            {
                OnMouseDownCustom();
            }
        }

        // 커스텀 마우스 이벤트들
        private void OnMouseDownCustom()
        {
            Debug.Log($"Mouse clicked on: {objectName}");
            
            // ObjectListManager를 통해 배치 시작
            if (listManager != null && !listManager.IsCarrying())
            {
                listManager.OnObjectClickedForPlacement(gameObject);
            }
            
            OnInteracted();
        }

        private void OnMouseEnterCustom()
        {
            Debug.Log($"Mouse entered: {objectName}");
            Highlight();
        }

        private void OnMouseExitCustom()
        {
            Debug.Log($"Mouse exited: {objectName}");
            RemoveHighlight();
        }

        // 기존 OnMouse 이벤트들은 백업으로 유지
        private void OnMouseDown()
        {
            Debug.Log($"OnMouseDown: {objectName}");
            
            // ObjectListManager를 통해 배치 시작
            if (listManager != null && !listManager.IsCarrying())
            {
                listManager.OnObjectClickedForPlacement(gameObject);
            }
            
            OnInteracted();
        }

        private void OnMouseEnter()
        {
            Debug.Log($"OnMouseEnter: {objectName}");
            if (!isMouseOver)
            {
                Highlight();
            }
        }

        private void OnMouseExit()
        {
            Debug.Log($"OnMouseExit: {objectName}");
            if (!isMouseOver)
            {
                RemoveHighlight();
            }
        }

        // UI의 ObjectItemController와 연결 설정
        public void SetLinkedItemController(ObjectItemController controller)
        {
            linkedItemController = controller;
            Debug.Log($"InteractableObject {objectName} linked to ObjectItemController");
        }

        public ObjectItemController GetLinkedItemController()
        {
            return linkedItemController;
        }

        // 하이라이트 효과
        public void Highlight()
        {
            if (objectRenderer != null && highlightMaterial != null && !isHighlighted)
            {
                // 현재 머티리얼을 다시 저장 (다른 스크립트에서 변경했을 수 있음)
                if (!isHighlighted)
                {
                    originalMaterial = objectRenderer.sharedMaterial;
                }
                
                objectRenderer.material = highlightMaterial;
                isHighlighted = true;
                Debug.Log($"Highlighted: {objectName}");
            }
        }

        public void RemoveHighlight()
        {
            if (objectRenderer != null && originalMaterial != null && isHighlighted)
            {
                objectRenderer.material = originalMaterial;
                isHighlighted = false;
                Debug.Log($"Removed highlight: {objectName}");
            }
        }

        // 오브젝트가 일반적으로 상호작용될 때 호출
        public void OnInteracted()
        {
            Debug.Log($"Interacted with: {objectName}");

            // ObjectItemController에 상호작용 알림
            if (linkedItemController != null)
            {
                linkedItemController.OnLinkedObjectInteracted();
            }
        }

        // 오브젝트가 플레이어에게 잡혔을 때 호출
        public void OnGrabbed()
        {
            Debug.Log($"Grabbed: {objectName}");
            Highlight();

            // ObjectItemController에 알림
            if (linkedItemController != null)
            {
                linkedItemController.OnLinkedObjectGrabbed();
            }
        }

        // 오브젝트가 플레이어에게서 놓였을 때 호출
        public void OnReleased()
        {
            Debug.Log($"Released: {objectName}");
            RemoveHighlight();

            // ObjectItemController에 알림
            if (linkedItemController != null)
            {
                linkedItemController.OnLinkedObjectReleased();
            }
        }

        // UI에서 호출되는 메서드들
        public void OnUIFocusRequested()
        {
            Debug.Log($"UI requested focus on: {objectName}");
            // 잠시 하이라이트 효과로 위치 표시
            StartCoroutine(TemporaryHighlight());
        }

        public void OnUIToggleVisibility()
        {
            bool newState = !gameObject.activeInHierarchy;
            gameObject.SetActive(newState);
            Debug.Log($"UI toggled visibility of {objectName}: {newState}");
        }

        // 임시 하이라이트 효과 (UI에서 포커스할 때)
        private System.Collections.IEnumerator TemporaryHighlight()
        {
            Highlight();
            yield return new WaitForSeconds(2f);
            RemoveHighlight();
        }

        // 오브젝트가 삭제될 때 ObjectItemController에 알림
        private void OnDestroy()
        {
            if (linkedItemController != null)
            {
                linkedItemController.OnLinkedObjectDestroyed();
            }
        }

        // 오브젝트 정보를 UI에 제공하는 메서드
        public string GetObjectInfo()
        {
            return $"Name: {objectName}\nDescription: {description}\nPosition: {transform.position}";
        }
    }
}