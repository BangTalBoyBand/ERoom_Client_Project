using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections;
using Calcatz.VNDetectiveGUI;

namespace RoomCreateScripts
{
    public class ObjectItemController : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [Header("UI Components")] [SerializeField]
        private Text itemNameText;

        [SerializeField] private TextMeshProUGUI itemNameTextTMP;
        [SerializeField] private Button itemButton;
        [SerializeField] private Button toggleButton;
        [SerializeField] private Button deleteButton;
        [SerializeField] private Button focusButton;

        [Header("Visual Feedback")] [SerializeField]
        private Image statusIndicator;

        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image thumbnailImage;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color grabbedColor = Color.yellow;
        [SerializeField] private Color inactiveColor = Color.gray;
        [SerializeField] private Color selectedColor = Color.cyan;
        [SerializeField] private Color hoveredColor = Color.yellow;

        public GameObject linkedObject { get; private set; }
        private InteractableObject interactableComponent;
        private ObjectListManager listManager;

        private bool isObjectActive = true;
        private bool isObjectGrabbed = false;
        private bool isSelected = false;
        private bool isHovered = false;

        public System.Action<GameObject> OnObjectItemClicked;

        public void Initialize(string displayName, GameObject targetObject, ObjectListManager manager)
        {
            this.linkedObject = targetObject;
            listManager = manager;

            UpdateDisplayText(linkedObject, displayName);

            if (itemButton != null)
                itemButton.onClick.AddListener(OnItemClicked);
            if (toggleButton != null)
                toggleButton.onClick.AddListener(ToggleLinkedObjectVisibility);
            if (deleteButton != null)
                deleteButton.onClick.AddListener(DeleteLinkedObject);
            if (focusButton != null)
                focusButton.onClick.AddListener(FocusOnLinkedObject);

            UpdateStatusIndicator();
            UpdateVisualState();
            UpdateToggleButtonText();
        }

        public void LinkToObject(GameObject obj)
        {
            linkedObject = obj;
        }

        public void SetThumbnail(Texture2D texture)
        {
            if (texture == null)
            {
                Debug.LogError("[SetThumbnail] ❌ texture is null");
                return;
            }

            if (thumbnailImage == null)
            {
                Debug.LogError("[SetThumbnail] ❌ thumbnailImage is null on " + gameObject.name);
                return;
            }

            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f)
            );
            thumbnailImage.sprite = sprite;

            // 강제 리프레시
            thumbnailImage.enabled = false;
            thumbnailImage.enabled = true;

            Debug.Log($"[SetThumbnail] ✅ Sprite 적용됨: {gameObject.name}");
        }

        private void UpdateDisplayText(GameObject obj, string customName = null)
        {
            string displayName = !string.IsNullOrEmpty(customName)
                ? customName
                : (interactableComponent != null ? interactableComponent.objectName : GetCleanObjectName(obj.name));

            if (itemNameText != null)
                itemNameText.text = displayName;
            if (itemNameTextTMP != null)
                itemNameTextTMP.text = displayName;
        }

        private string GetCleanObjectName(string objectName)
        {
            string cleanName = objectName.Replace("(Clone)", "").Replace("_", " ").Trim();
            return cleanName.Length > 0 ? char.ToUpper(cleanName[0]) + cleanName[1..] : cleanName;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            OnItemClicked();
        }

        private void OnItemClicked()
        {
            if (linkedObject != null)
            {
                SetSelected(!isSelected);
                OnObjectItemClicked?.Invoke(linkedObject);
                listManager?.OnUIItemClicked(this);
                FocusOnLinkedObject();
            }
        }

        public void SetSelected(bool selected)
        {
            isSelected = selected;
            UpdateVisualState();
        }

        public void ForceDeselect()
        {
            SetSelected(false);
        }

        public bool IsSelected() => isSelected;

        public void OnPointerEnter(PointerEventData eventData)
        {
            isHovered = true;
            UpdateVisualState();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            isHovered = false;
            UpdateVisualState();
        }

        private void UpdateVisualState()
        {
            var test = 0;
            
            if (backgroundImage == null) return;

            Color targetColor = normalColor;
            if (!isObjectActive)
                targetColor = inactiveColor;
            else if (isSelected)
                targetColor = selectedColor;
            else if (isObjectGrabbed)
                targetColor = grabbedColor;
            else if (isHovered)
                targetColor = hoveredColor;

            backgroundImage.color = targetColor;
        }

        private void FocusOnLinkedObject()
        {
            if (linkedObject == null || interactableComponent == null) return;

            // interactableComponent.OnUIFocusRequested();

            var cam = Camera.main;
            if (cam == null) return;

            StartCoroutine(SmoothCameraFocus(cam, linkedObject.transform.position));
        }

        private IEnumerator SmoothCameraFocus(Camera camera, Vector3 targetPosition)
        {
            Vector3 startPosition = camera.transform.position;
            Vector3 direction = (targetPosition - startPosition).normalized;
            Vector3 focusPosition = targetPosition - direction * 5f;

            float duration = 1.5f, elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                camera.transform.position = Vector3.Lerp(startPosition, focusPosition, t);
                camera.transform.LookAt(targetPosition);
                yield return null;
            }
        }

        public void ToggleLinkedObjectVisibility()
        {
            if (linkedObject == null) return;

            isObjectActive = !isObjectActive;
            linkedObject.SetActive(isObjectActive);
            UpdateStatusIndicator();
            UpdateVisualState();
            UpdateToggleButtonText();
        }

        private void UpdateToggleButtonText()
        {
            if (toggleButton == null) return;

            string text = isObjectActive ? "Hide" : "Show";
            var tmp = toggleButton.GetComponentInChildren<TextMeshProUGUI>();
            if (tmp != null) tmp.text = text;

            var legacyText = toggleButton.GetComponentInChildren<Text>();
            if (legacyText != null) legacyText.text = text;
        }

        public void DeleteLinkedObject()
        {
            if (linkedObject != null)
            {
                AutoScriptSpawner spawner = FindObjectOfType<AutoScriptSpawner>();
                spawner?.DestroySpawnedObject(linkedObject);

                interactableComponent?.SetLinkedItemController(null);
                linkedObject = null;
                interactableComponent = null;

                Destroy(gameObject);
            }
        }

        public void OnLinkedObjectInteracted()
        {
            StartCoroutine(FlashStatusIndicator());
        }

        private IEnumerator FlashStatusIndicator()
        {
            if (statusIndicator == null) yield break;

            Color original = statusIndicator.color;
            for (int i = 0; i < 3; i++)
            {
                statusIndicator.color = Color.white;
                yield return new WaitForSeconds(0.1f);
                statusIndicator.color = original;
                yield return new WaitForSeconds(0.1f);
            }
        }

        public void OnLinkedObjectGrabbed()
        {
            isObjectGrabbed = true;
            UpdateStatusIndicator();
            UpdateVisualState();
        }

        public void OnLinkedObjectReleased()
        {
            isObjectGrabbed = false;
            UpdateStatusIndicator();
            UpdateVisualState();
        }

        public void OnLinkedObjectDestroyed()
        {
            linkedObject = null;
            interactableComponent = null;
            Destroy(gameObject);
        }

        private void UpdateStatusIndicator()
        {
            if (statusIndicator == null) return;

            if (!isObjectActive)
                statusIndicator.color = inactiveColor;
            else if (isObjectGrabbed)
                statusIndicator.color = grabbedColor;
            else
                statusIndicator.color = normalColor;
        }

        private void OnDestroy()
        {
            itemButton?.onClick.RemoveListener(OnItemClicked);
            toggleButton?.onClick.RemoveListener(ToggleLinkedObjectVisibility);
            deleteButton?.onClick.RemoveListener(DeleteLinkedObject);
            focusButton?.onClick.RemoveListener(FocusOnLinkedObject);
        }

        public void ShowObjectInfo()
        {
        }

        public GameObject GetLinkedObject() => linkedObject;
    }
}
