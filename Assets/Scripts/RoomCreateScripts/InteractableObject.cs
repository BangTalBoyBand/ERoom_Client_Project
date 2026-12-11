using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

namespace RoomCreateScripts
{
    public class InteractableObject : MonoBehaviour
    {
        [Header("Object Info")] public string objectName = "";
        public string description = "";

        [Header("Visual Feedback")]
        public Material outlineShaderMaterial;      // White bright outline shader
        public Material selectedMaterial;           // Cyan (selection color)
        public Material overlapMaterial;            // Red (overlap)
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
        private Keyboard keyboard;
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
            keyboard = Keyboard.current;
            playerInput = FindObjectOfType<PlayerInput>();
            listManager = FindObjectOfType<ObjectListManager>();

            if (string.IsNullOrEmpty(objectName))
                objectName = transform.parent != null ? transform.parent.name : gameObject.name;
        }

        private void Update()
        {
            if (mainCamera == null || mouse == null) return;

            // Cancel edit / selection on E or Q press
            if (keyboard != null && (keyboard.eKey.wasPressedThisFrame || keyboard.qKey.wasPressedThisFrame))
            {
                CancelSelection();
            }

            // Prevent movement through walls when grabbed
            if (isGrabbed && isCollidingWall)
            {
                transform.position = lastSafePosition;
            }

            // Mouse hover and click detection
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
                    if (!isSelected && !isOverlapping)
                        Highlight();
                }
                else if (!hitThis && isMouseOver)
                {
                    isMouseOver = false;
                    if (isHighlighted && !isSelected && !isOverlapping)
                        RemoveHighlight();
                }

                if (hitThis && mouse.leftButton.wasPressedThisFrame)
                {
                    OnMouseDownCustom();
                }
            }
        }

        private void CancelSelection()
        {
            isSelected = false;
            isGrabbed = false;
            isHighlighted = false;
            isOverlapping = false;
            objectRenderer.material = originalMaterial;
            // Notify controller about release
            linkedItemController?.OnLinkedObjectReleased();
        }

        private void OnMouseDownCustom()
        {
            // Toggle selection
            isSelected = !isSelected;
            objectRenderer.material = isSelected ? selectedMaterial : originalMaterial;

            // Begin placement when not already carrying
            if (!isSelected && listManager != null && !listManager.IsCarrying())
            {
                listManager.OnObjectClickedForPlacement(gameObject);
                isGrabbed = true;
                lastSafePosition = transform.position;
            }

            OnInteracted();
        }

        public void Highlight()
        {
            if (!isOverlapping && !isSelected && outlineShaderMaterial != null)
            {
                objectRenderer.material = outlineShaderMaterial;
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

        // Optional Input System click
        public void OnClick(InputAction.CallbackContext ctx)
        {
            if (ctx.performed && isMouseOver)
                OnMouseDownCustom();
        }

        // UI linkage
        public void SetLinkedItemController(ObjectItemController controller)
        {
            linkedItemController = controller;
            Debug.Log($"InteractableObject {objectName} linked to controller");
        }

        public ObjectItemController GetLinkedItemController() => linkedItemController;

        public void OnGrabbed()
        {
            isGrabbed = true;
            Highlight();
            linkedItemController?.OnLinkedObjectGrabbed();
        }

        public void OnReleased()
        {
            isGrabbed = false;
            objectRenderer.material = isSelected ? selectedMaterial : originalMaterial;
            linkedItemController?.OnLinkedObjectReleased();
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
