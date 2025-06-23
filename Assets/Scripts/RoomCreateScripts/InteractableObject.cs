using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

namespace RoomCreateScripts
{
    public class InteractableObject : MonoBehaviour
    {
        [Header("Object Info")] public string objectName = "";
        public string description = "";

        [Header("Visual Feedback")] public Material highlightMaterial;
        public Material selectedMaterial;
        public Material overlapMaterial;
        private Material originalMaterial;

        private Renderer objectRenderer;
        private bool isHighlighted = false;
        private bool isMouseOver = false;
        private bool isSelected = false;
        private bool isOverlapping = false;
        private bool isGrabbed = false;
        private bool isCollidingWall = false;

        private Camera mainCamera;
        private Mouse mouse;
        private PlayerInput playerInput;
        private ObjectItemController linkedItemController;
        private ObjectListManager listManager;

        private Vector3 lastSafePosition;

        private void Start()
        {
            objectRenderer = GetComponent<Renderer>();
            if (objectRenderer != null)
                originalMaterial = objectRenderer.material;

            mainCamera = Camera.main ?? FindObjectOfType<Camera>();
            mouse = Mouse.current;
            playerInput = FindObjectOfType<PlayerInput>();
            listManager = FindObjectOfType<ObjectListManager>();

            if (string.IsNullOrEmpty(objectName))
                objectName = transform.parent != null ? transform.parent.name : gameObject.name;

            CreateDefaultMaterials();
        }

        private void CreateDefaultMaterials()
        {
            if (highlightMaterial == null) highlightMaterial = CreateMaterial(Color.yellow);
            if (selectedMaterial == null) selectedMaterial = CreateMaterial(Color.blue);
            if (overlapMaterial == null) overlapMaterial = CreateMaterial(Color.red);
        }

        private Material CreateMaterial(Color col)
        {
            var mat = new Material(Shader.Find("HDRP/Lit"));
            mat.SetColor("_BaseColor", col);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.5f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", col * 0.3f);
            return mat;
        }

        private void Update()
        {
            if (mainCamera == null || mouse == null) return;

            if (isGrabbed && isCollidingWall)
                transform.position = lastSafePosition;

            Vector2 mp = mouse.position.ReadValue();
            Ray ray = mainCamera.ScreenPointToRay(mp);
            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                bool hitThis = hit.collider.gameObject == gameObject ||
                               hit.collider.transform.IsChildOf(transform) ||
                               transform.IsChildOf(hit.collider.transform);

                if (hitThis && !isMouseOver)
                {
                    isMouseOver = true;
                    OnMouseEnterCustom();
                }
                else if (!hitThis && isMouseOver)
                {
                    isMouseOver = false;
                    OnMouseExitCustom();
                }

                if (hitThis && mouse.leftButton.wasPressedThisFrame)
                    OnMouseDownCustom();
            }
        }

        private void OnMouseDownCustom()
        {
            isSelected = !isSelected;
            objectRenderer.material = isSelected ? selectedMaterial : originalMaterial;

            if (listManager != null && !listManager.IsCarrying())
            {
                listManager.OnObjectClickedForPlacement(gameObject);
                isGrabbed = true;
                lastSafePosition = transform.position;
            }
            OnInteracted();
        }

        private void OnMouseEnterCustom()
        {
            if (!isSelected && !isOverlapping)
            {
                Highlight();
            }
        }

        private void OnMouseExitCustom()
        {
            if (isHighlighted && !isSelected && !isOverlapping)
            {
                RemoveHighlight();
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision.gameObject.CompareTag("Wall") || collision.gameObject.CompareTag("Floor"))
                isCollidingWall = true;

            if (collision.gameObject.CompareTag("Interactable"))
            {
                isOverlapping = true;
                objectRenderer.material = overlapMaterial;
            }
        }

        private void OnCollisionExit(Collision collision)
        {
            if (collision.gameObject.CompareTag("Wall") || collision.gameObject.CompareTag("Floor"))
                isCollidingWall = false;

            if (collision.gameObject.CompareTag("Interactable"))
            {
                isOverlapping = false;
                objectRenderer.material = isSelected ? selectedMaterial : originalMaterial;
            }
        }

        // 백업 Unity 이벤트
        private void OnMouseDown() => Debug.Log($"OnMouseDown: {objectName}");
        private void OnMouseEnter() => Debug.Log($"OnMouseEnter: {objectName}");
        private void OnMouseExit() => Debug.Log($"OnMouseExit: {objectName}");

        // Input System 클릭
        public void OnClick(InputAction.CallbackContext ctx)
        {
            if (ctx.performed && isMouseOver) OnMouseDownCustom();
        }

        // UI 연결
        public void SetLinkedItemController(ObjectItemController controller)
        {
            linkedItemController = controller;
            Debug.Log($"InteractableObject {objectName} linked to controller");
        }
        public ObjectItemController GetLinkedItemController() => linkedItemController;

        public void OnGrabbed()
        {
            Debug.Log($"Grabbed: {objectName}");
            isGrabbed = true;
            Highlight();
            linkedItemController?.OnLinkedObjectGrabbed();
        }

        public void OnReleased()
        {
            Debug.Log($"Released: {objectName}");
            isGrabbed = false;
            objectRenderer.material = isSelected ? selectedMaterial : originalMaterial;
            linkedItemController?.OnLinkedObjectReleased();
        }

        public void Highlight()
        {
            if (!isOverlapping && !isSelected)
            {
                objectRenderer.material = highlightMaterial;
                isHighlighted = true;
            }
        }

        public void RemoveHighlight()
        {
            if (isHighlighted)
            {
                objectRenderer.material = originalMaterial;
                isHighlighted = false;
            }
        }

        // UI 요청
        public void OnUIFocusRequested()
        {
            Debug.Log($"UI requested focus on: {objectName}");
            StartCoroutine(TemporaryHighlight());
        }

        public void OnUIToggleVisibility()
        {
            bool state = !gameObject.activeSelf;
            gameObject.SetActive(state);
            Debug.Log($"Toggled visibility: {objectName} => {state}");
        }

        private IEnumerator TemporaryHighlight()
        {
            Highlight();
            yield return new WaitForSeconds(2f);
            RemoveHighlight();
        }

        public void OnInteracted()
        {
            Debug.Log($"Interacted with: {objectName}");
            linkedItemController?.OnLinkedObjectInteracted();
        }

        private void OnDestroy()
        {
            linkedItemController?.OnLinkedObjectDestroyed();
        }

        public string GetObjectInfo()
        {
            return $"Name: {objectName}\nDescription: {description}\nPosition: {transform.position}";
        }
    }
}
