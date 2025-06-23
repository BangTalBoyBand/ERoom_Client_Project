using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;

namespace RoomCreateScripts
{
    public class SelectionManager : MonoBehaviour
    {
        [Header("Selection Settings")]
        [SerializeField] private Color selectedColor = Color.cyan;
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color highlightColor = Color.yellow;
        [SerializeField] private Material highlightMaterial;
        
        [Header("Outline Settings")]
        [SerializeField] private bool useOutlineComponent = true;
        [SerializeField] private bool createOutlineIfMissing = true;
        
        [Header("Debug")]
        [SerializeField] private bool enableDebugLogs = true;

        // 싱글톤 패턴
        public static SelectionManager Instance { get; private set; }

        // 현재 선택된 오브젝트
        private GameObject currentSelectedObject;
        
        // 선택 가능한 오브젝트들 등록
        private HashSet<GameObject> selectableObjects = new HashSet<GameObject>();
        
        // 원본 머티리얼 저장 (하이라이트 해제용)
        private Dictionary<GameObject, Material[]> originalMaterials = new Dictionary<GameObject, Material[]>();
        
        // 이벤트
        public System.Action<GameObject> OnObjectSelected;
        public System.Action<GameObject> OnObjectDeselected;
        public System.Action<GameObject> OnObjectHighlighted;
        public System.Action<GameObject> OnObjectUnhighlighted;

        private void Awake()
        {
            // 싱글톤 설정
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        #region Object Registration

        /// <summary>
        /// 선택 가능한 오브젝트 등록
        /// </summary>
        public void RegisterSelectableObject(GameObject obj)
        {
            if (obj != null && !selectableObjects.Contains(obj))
            {
                selectableObjects.Add(obj);
                
                // 원본 머티리얼 저장
                StoreOriginalMaterials(obj);
                
                DebugLog($"Registered selectable object: {obj.name}");
            }
        }

        /// <summary>
        /// 선택 가능한 오브젝트 등록 해제
        /// </summary>
        public void UnregisterSelectableObject(GameObject obj)
        {
            if (obj != null && selectableObjects.Contains(obj))
            {
                selectableObjects.Remove(obj);
                
                // 현재 선택된 오브젝트라면 선택 해제
                if (currentSelectedObject == obj)
                {
                    DeselectObject();
                }
                
                // 원본 머티리얼 정보 제거
                if (originalMaterials.ContainsKey(obj))
                {
                    originalMaterials.Remove(obj);
                }
                
                DebugLog($"Unregistered selectable object: {obj.name}");
            }
        }

        /// <summary>
        /// 오브젝트의 원본 머티리얼 저장
        /// </summary>
        private void StoreOriginalMaterials(GameObject obj)
        {
            if (obj == null || originalMaterials.ContainsKey(obj)) return;

            var renderers = obj.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                var materials = new List<Material>();
                foreach (var renderer in renderers)
                {
                    materials.AddRange(renderer.materials);
                }
                originalMaterials[obj] = materials.ToArray();
            }
        }

        #endregion

        #region Selection Management

        /// <summary>
        /// 오브젝트 선택 (모든 선택 요청의 진입점)
        /// </summary>
        public bool SelectObject(GameObject targetObject, object requester = null)
        {
            if (targetObject == null)
            {
                DebugLog("Cannot select null object");
                return false;
            }

            if (!selectableObjects.Contains(targetObject))
            {
                DebugLog($"Object {targetObject.name} is not registered as selectable");
                return false;
            }

            // 이미 선택된 오브젝트라면 무시
            if (currentSelectedObject == targetObject)
            {
                DebugLog($"Object {targetObject.name} is already selected");
                return true;
            }

            // 이전 선택 해제
            if (currentSelectedObject != null)
            {
                DeselectObject();
            }

            // 새로운 오브젝트 선택
            currentSelectedObject = targetObject;
            ApplySelectionVisuals(targetObject, true);

            // 이벤트 발생
            OnObjectSelected?.Invoke(targetObject);

            DebugLog($"Selected object: {targetObject.name} (requester: {requester?.GetType().Name})");
            return true;
        }

        /// <summary>
        /// 오브젝트 선택 해제
        /// </summary>
        public void DeselectObject()
        {
            if (currentSelectedObject == null)
                return;

            GameObject previousObject = currentSelectedObject;
            
            // 선택 비주얼 제거
            ApplySelectionVisuals(currentSelectedObject, false);
            
            // 선택 상태 초기화
            currentSelectedObject = null;

            // 이벤트 발생
            OnObjectDeselected?.Invoke(previousObject);

            DebugLog($"Deselected object: {previousObject.name}");
        }

        /// <summary>
        /// 현재 선택된 오브젝트 반환
        /// </summary>
        public GameObject GetSelectedObject()
        {
            return currentSelectedObject;
        }

        /// <summary>
        /// 오브젝트가 선택되었는지 확인
        /// </summary>
        public bool IsObjectSelected(GameObject obj)
        {
            return currentSelectedObject == obj;
        }

        #endregion

        #region Highlight Management

        /// <summary>
        /// 오브젝트 하이라이트 (선택과 별개)
        /// </summary>
        public void HighlightObject(GameObject targetObject, bool highlight)
        {
            if (targetObject == null)
                return;

            // 선택된 오브젝트는 하이라이트 처리하지 않음 (선택 비주얼이 우선)
            if (IsObjectSelected(targetObject))
                return;

            // InteractableObject가 있다면 해당 컴포넌트 사용
            var interactable = targetObject.GetComponent<InteractableObject>();
            if (interactable != null)
            {
                if (highlight)
                    interactable.Highlight();
                else
                    interactable.RemoveHighlight();
            }
            else
            {
                // 기본 하이라이트 처리
                ApplyHighlightVisuals(targetObject, highlight);
            }

            // 이벤트 발생
            if (highlight)
                OnObjectHighlighted?.Invoke(targetObject);
            else
                OnObjectUnhighlighted?.Invoke(targetObject);
        }

        #endregion

        #region Visual Effects

        /// <summary>
        /// 선택 비주얼 적용
        /// </summary>
        private void ApplySelectionVisuals(GameObject targetObject, bool selected)
        {
            if (targetObject == null) return;

            DebugLog($"Applying selection visuals to {targetObject.name}: {selected}");

            // 1. Outline 컴포넌트 우선 사용
            if (TryApplyOutline(targetObject, selected, selectedColor))
            {
                DebugLog($"Applied outline selection to {targetObject.name}");
                return;
            }

            // 2. InteractableObject 컴포넌트 확인
            var interactable = targetObject.GetComponent<InteractableObject>();
            if (interactable != null)
            {
                if (selected)
                    interactable.Highlight();
                else
                    interactable.RemoveHighlight();
                DebugLog($"Applied InteractableObject selection to {targetObject.name}");
                return;
            }

            // 3. 기본 머티리얼 색상 변경
            ApplyMaterialSelection(targetObject, selected);
            DebugLog($"Applied material selection to {targetObject.name}");
        }

        /// <summary>
        /// 하이라이트 비주얼 적용
        /// </summary>
        private void ApplyHighlightVisuals(GameObject targetObject, bool highlight)
        {
            if (targetObject == null) return;

            // Outline 시도
            if (TryApplyOutline(targetObject, highlight, highlightColor))
                return;

            // 기본 머티리얼 처리
            ApplyMaterialHighlight(targetObject, highlight);
        }

        /// <summary>
        /// Outline 컴포넌트 적용 시도
        /// </summary>
        private bool TryApplyOutline(GameObject targetObject, bool enable, Color color)
        {
            if (!useOutlineComponent) return false;

            var outline = targetObject.GetComponent<Outline>();
            
            // Outline 컴포넌트가 없고 생성 옵션이 켜져있다면 생성
            if (outline == null && createOutlineIfMissing && enable)
            {
                outline = targetObject.AddComponent<Outline>();
                if (outline != null)
                {
                    outline.effectColor = color;
                    outline.effectDistance = new Vector2(5f, 5f); // OutlineWidth 대신 effectDistance 사용
                    DebugLog($"Created Outline component for {targetObject.name}");
                }
            }

            if (outline != null)
            {
                outline.enabled = enable;
                if (enable)
                {
                    outline.effectColor = color;
                }
                return true;
            }

            return false;
        }

        /// <summary>
        /// 머티리얼 선택 효과 적용
        /// </summary>
        private void ApplyMaterialSelection(GameObject targetObject, bool selected)
        {
            var renderers = targetObject.GetComponentsInChildren<Renderer>();
            foreach (var renderer in renderers)
            {
                if (renderer.materials != null && renderer.materials.Length > 0)
                {
                    if (selected)
                    {
                        // 선택 색상 적용
                        var materials = renderer.materials;
                        for (int i = 0; i < materials.Length; i++)
                        {
                            if (materials[i] != null)
                                materials[i].color = selectedColor;
                        }
                    }
                    else
                    {
                        // 원본 머티리얼 복원
                        RestoreOriginalMaterials(targetObject);
                    }
                }
            }
        }

        /// <summary>
        /// 머티리얼 하이라이트 효과 적용
        /// </summary>
        private void ApplyMaterialHighlight(GameObject targetObject, bool highlight)
        {
            var renderers = targetObject.GetComponentsInChildren<Renderer>();
            foreach (var renderer in renderers)
            {
                if (renderer.materials != null && renderer.materials.Length > 0)
                {
                    if (highlight && highlightMaterial != null)
                    {
                        // 하이라이트 머티리얼 적용
                        var materials = new Material[renderer.materials.Length];
                        for (int i = 0; i < materials.Length; i++)
                        {
                            materials[i] = highlightMaterial;
                        }
                        renderer.materials = materials;
                    }
                    else if (highlight)
                    {
                        // 하이라이트 색상 적용
                        var materials = renderer.materials;
                        for (int i = 0; i < materials.Length; i++)
                        {
                            if (materials[i] != null)
                                materials[i].color = highlightColor;
                        }
                    }
                    else
                    {
                        // 원본 머티리얼 복원
                        RestoreOriginalMaterials(targetObject);
                    }
                }
            }
        }

        /// <summary>
        /// 원본 머티리얼 복원
        /// </summary>
        private void RestoreOriginalMaterials(GameObject targetObject)
        {
            if (!originalMaterials.ContainsKey(targetObject)) return;

            var renderers = targetObject.GetComponentsInChildren<Renderer>();
            var storedMaterials = originalMaterials[targetObject];
            
            int materialIndex = 0;
            foreach (var renderer in renderers)
            {
                var materials = new Material[renderer.materials.Length];
                for (int i = 0; i < materials.Length && materialIndex < storedMaterials.Length; i++)
                {
                    materials[i] = storedMaterials[materialIndex++];
                }
                renderer.materials = materials;
            }
        }

        #endregion

        #region Utility

        /// <summary>
        /// 디버그 로그
        /// </summary>
        private void DebugLog(string message)
        {
            if (enableDebugLogs)
            {
                Debug.Log($"[SelectionManager] {message}");
            }
        }

        /// <summary>
        /// 등록된 모든 선택 가능한 오브젝트 반환
        /// </summary>
        public List<GameObject> GetSelectableObjects()
        {
            return new List<GameObject>(selectableObjects);
        }

        /// <summary>
        /// 강제로 모든 오브젝트의 비주얼 상태 새로고침
        /// </summary>
        [ContextMenu("Refresh All Visuals")]
        public void RefreshAllVisuals()
        {
            foreach (var obj in selectableObjects)
            {
                if (obj != null)
                {
                    StoreOriginalMaterials(obj);
                    
                    if (IsObjectSelected(obj))
                    {
                        ApplySelectionVisuals(obj, true);
                    }
                }
            }
            DebugLog("Refreshed all object visuals");
        }

        #endregion
    }
}