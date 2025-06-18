using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    public Transform playerBody;
    public Transform cameraTransform;
    public float mouseSensitivity = 2f;
    private float xRotation = 0f;
    public float moveSpeed = 5f;
    public float rotationSpeed = 100f;
    
    [Header("Object Interaction")]
    public float interactionRange = 10f; // 오브젝트 상호작용 거리
    public LayerMask interactableLayerMask = -1; // 상호작용 가능한 레이어
    public float holdDistance = 2f; // 오브젝트를 들고 있을 때의 거리
    public float holdHeight = 0f; // 오브젝트를 들고 있을 때의 높이 오프셋

    private Vector2 mouseDelta;
    private bool isMouseFree = false; // 마우스가 자유로운 상태인지 (Left Alt 누르고 있을 때)
    private GameObject heldObject; // 현재 들고 있는 오브젝트
    private Rigidbody heldObjectRigidbody; // 들고 있는 오브젝트의 Rigidbody
    private Vector3 originalHeldObjectPosition; // 들고 있는 오브젝트의 원래 위치
    private bool wasKinematic; // 원래 kinematic 상태 저장

    void Start()
    {
        // playerBody가 할당되지 않았으면 자기 자신의 transform 사용
        if (playerBody == null)
        {
            playerBody = this.transform;
            Debug.Log("PlayerBody set to self: " + playerBody.name);
        }

        // 시작 시 플레이어의 자식으로 설정된 카메라 자동 찾기
        if (cameraTransform == null)
        {
            Camera childCamera = GetComponentInChildren<Camera>();
            if (childCamera != null)
            {
                cameraTransform = childCamera.transform;
                Debug.Log("Camera found as child of player: " + cameraTransform.name);
            }
            else
            {
                Debug.LogWarning("No camera found as child of player!");
            }
        }

        // 초기 상태는 FPS 모드 (마우스 고정)
        SetFPSMode();
    }

    void Update()
    {
        // 디버그 콘솔이 열려 있으면 입력 무시
        var debugConsole = FindAnyObjectByType<DebugConsole>();
        if (debugConsole != null && debugConsole.enabled && debugConsole.GetType().GetProperty("IsConsoleOpen") != null)
        {
            var isOpen = (bool)debugConsole.GetType().GetProperty("IsConsoleOpen").GetValue(debugConsole);
            if (isOpen) return;
        }

        // Left Alt 키 상태 확인
        bool leftAltPressed = Keyboard.current.leftAltKey.isPressed;
        
        // Left Alt 키 상태가 변경되었을 때 마우스 상태 업데이트
        if (leftAltPressed != isMouseFree)
        {
            isMouseFree = leftAltPressed;
            UpdateMouseState();
        }

        // 마우스가 자유로운 상태에서 오브젝트 상호작용 처리
        if (isMouseFree)
        {
            HandleObjectInteraction();
        }

        // 플레이어 이동 및 카메라 회전 처리
        HandleMovementAndCamera();
        
        // 들고 있는 오브젝트 위치 업데이트
        if (heldObject != null)
        {
            UpdateHeldObjectPosition();
        }
    }

    private void UpdateMouseState()
    {
        if (isMouseFree)
        {
            // Left Alt 눌림: 마우스 자유
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            // Debug.Log("Mouse freed (Left Alt pressed)");
        }
        else
        {
            // Left Alt 해제: 마우스 고정
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            // Debug.Log("Mouse locked (Left Alt released)");
        }
    }

    private void SetFPSMode()
    {
        // FPS 모드: 마우스 고정
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        isMouseFree = false;
    }

    private void HandleObjectInteraction()
    {
        // 좌클릭: 오브젝트 잡기
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (heldObject == null) // 아무것도 들고 있지 않을 때만
            {
                TryGrabObject();
            }
        }

        // 우클릭: 오브젝트 놓기
        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            if (heldObject != null) // 무언가 들고 있을 때만
            {
                ReleaseObject();
            }
        }
    }

    private void TryGrabObject()
    {
        // 카메라에서 마우스 위치로 레이캐스트
        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, interactionRange, interactableLayerMask))
        {
            GameObject hitObject = hit.collider.gameObject;
            
            // 상호작용 가능한 오브젝트인지 확인 (태그나 컴포넌트로 필터링 가능)
            if (CanInteractWith(hitObject))
            {
                GrabObject(hitObject);
            }
        }
    }

    private bool CanInteractWith(GameObject obj)
    {
        // 상호작용 가능한 오브젝트 조건 설정
        // 예: 특정 태그가 있거나, 특정 컴포넌트가 있는 경우
        return obj.CompareTag("Interactable") || obj.GetComponent<Rigidbody>() != null;
    }

    private void GrabObject(GameObject obj)
    {
        heldObject = obj;
        heldObjectRigidbody = obj.GetComponent<Rigidbody>();
        
        if (heldObjectRigidbody != null)
        {
            // 원래 상태 저장
            wasKinematic = heldObjectRigidbody.isKinematic;
            originalHeldObjectPosition = obj.transform.position;
            
            // Rigidbody를 kinematic으로 설정하여 물리 영향 제거
            heldObjectRigidbody.isKinematic = true;
        }
        
        Debug.Log($"Grabbed object: {obj.name}");
    }

    private void ReleaseObject()
    {
        if (heldObject != null && heldObjectRigidbody != null)
        {
            // 원래 kinematic 상태로 복원
            heldObjectRigidbody.isKinematic = wasKinematic;
            
            // 약간의 속도를 주어 자연스럽게 떨어뜨리기
            if (!wasKinematic)
            {
                heldObjectRigidbody.linearVelocity = Vector3.zero;
                heldObjectRigidbody.angularVelocity = Vector3.zero;
            }
        }
        
        Debug.Log($"Released object: {heldObject.name}");
        heldObject = null;
        heldObjectRigidbody = null;
    }

    private void UpdateHeldObjectPosition()
    {
        if (heldObject != null && cameraTransform != null)
        {
            // 플레이어 앞 위치 계산
            Vector3 holdPosition = cameraTransform.position + cameraTransform.forward * holdDistance;
            holdPosition.y += holdHeight; // 높이 오프셋 추가
            
            // 오브젝트를 부드럽게 이동
            heldObject.transform.position = Vector3.Lerp(heldObject.transform.position, holdPosition, Time.deltaTime * 10f);
            
            // 오브젝트가 카메라를 바라보도록 회전 (선택사항)
            // heldObject.transform.LookAt(cameraTransform);
        }
    }

    private void HandleMovementAndCamera()
    {
        // Left Alt가 눌려있을 때(마우스 자유 상태)는 이동 금지
        if (isMouseFree)
        {
            return; // 이동과 카메라 회전 모두 중단
        }

        // 마우스 입력 처리 (카메라 회전)
        mouseDelta = Mouse.current.delta.ReadValue();
        float mouseX = mouseDelta.x * mouseSensitivity * Time.deltaTime * 10f;
        float mouseY = mouseDelta.y * mouseSensitivity * Time.deltaTime * 10f;

        float horizontal = 0f;
        float vertical = 0f;

        // WASD 키 입력 처리 (이동)
        if (Keyboard.current.aKey.isPressed) horizontal -= 1f;
        if (Keyboard.current.dKey.isPressed) horizontal += 1f;
        if (Keyboard.current.wKey.isPressed) vertical += 1f;
        if (Keyboard.current.sKey.isPressed) vertical -= 1f;

        // 이동 방향 계산 및 이동
        Vector3 moveDir = (transform.forward * vertical + transform.right * horizontal).normalized;
        if (moveDir.magnitude > 0.1f)
        {
            transform.Translate(moveDir * moveSpeed * Time.deltaTime, Space.World);
        }

        // 카메라 상하 회전 (X축)
        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);
        if (cameraTransform != null)
        {
            cameraTransform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
        }
        
        // 플레이어 좌우(Y축) 회전
        if (playerBody != null)
        {
            playerBody.Rotate(Vector3.up * mouseX);
        }
    }

    // 외부에서 모드를 강제로 설정할 수 있는 메서드들
    public void ForceFPSMode()
    {
        SetFPSMode();
    }

    public bool IsMouseFree()
    {
        return isMouseFree;
    }

    public GameObject GetHeldObject()
    {
        return heldObject;
    }

    // 강제로 오브젝트 놓기 (외부에서 호출 가능)
    public void ForceReleaseObject()
    {
        if (heldObject != null)
        {
            ReleaseObject();
        }
    }
}