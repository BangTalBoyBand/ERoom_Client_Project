using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UI.Data;
using UI.Utils;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.Controllers
{
    /// <summary>
    /// 방 생성 UI를 제어하는 컨트롤러 (프리팹 저장 위치 수정, 안정성 개선)
    /// </summary>
    public class RoomCreationController : MonoBehaviour
    {
        // UI 요소
        private VisualElement root;
        private VisualElement creationScreen;

        // 입력 필드
        private TextField titleField;
        private TextField descriptionField;
        private DropdownField themeDropdown;
        private RadioButtonGroup difficultyGroup;

        // 버튼
        private Button createButton;
        private Button cancelButton;
        private Button thumbnailButton;

        // 미리보기
        private VisualElement previewCard;
        private Label previewTitle;
        private Label previewDescription;
        private VisualElement previewThumbnail;

        // 데이터
        private RoomDatabase roomDatabase;
        private Texture2D selectedThumbnail;
        private List<string> availableThemes;

        // 프리팹 저장 경로
        private const string PREFAB_FOLDER_PATH = "Assets/Scripts/UI/Controllers/Prefabs";

        // 이벤트
        public event Action<RoomData> OnRoomCreated;
        public event Action OnCreationCancelled;

        /// <summary>
        /// 컨트롤러 초기화
        /// </summary>
        public void Initialize(VisualElement rootElement, RoomDatabase database)
        {
            try
            {
                root = rootElement;
                roomDatabase = database;

                FindUIElements();
                SetupEventHandlers();
                LoadThemes();
                CreatePrefabFolderIfNeeded();

                Debug.Log("[RoomCreationController] 초기화 완료");
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCreationController] 초기화 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 프리팹 폴더 생성 (필요시)
        /// </summary>
        private void CreatePrefabFolderIfNeeded()
        {
#if UNITY_EDITOR
            try
            {
                if (!Directory.Exists(PREFAB_FOLDER_PATH))
                {
                    Directory.CreateDirectory(PREFAB_FOLDER_PATH);
                    UnityEditor.AssetDatabase.Refresh();
                    Debug.Log($"[RoomCreationController] 프리팹 폴더 생성: {PREFAB_FOLDER_PATH}");
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCreationController] 프리팹 폴더 생성 오류: {e.Message}");
            }
#endif
        }

        /// <summary>
        /// UI 요소 찾기
        /// </summary>
        private void FindUIElements()
        {
            creationScreen = root?.Q<VisualElement>("room-creation-screen");
            if (creationScreen == null)
            {
                Debug.LogError("[RoomCreationController] room-creation-screen을 찾을 수 없습니다!");
                return;
            }

            // 입력 필드
            titleField = creationScreen.Q<TextField>("room-title-input");
            descriptionField = creationScreen.Q<TextField>("room-description-input");
            themeDropdown = creationScreen.Q<DropdownField>("theme-dropdown");
            difficultyGroup = creationScreen.Q<RadioButtonGroup>("difficulty-radio");

            // 버튼
            createButton = creationScreen.Q<Button>("create-button");
            cancelButton = creationScreen.Q<Button>("cancel-button");
            thumbnailButton = creationScreen.Q<Button>("thumbnail-button");

            // 미리보기
            previewCard = creationScreen.Q<VisualElement>("preview-card");
            previewTitle = creationScreen.Q<Label>("preview-title");
            previewDescription = creationScreen.Q<Label>("preview-description");
            previewThumbnail = creationScreen.Q<VisualElement>("preview-thumbnail");

            // 기본값 설정
            SetupDefaults();
        }

        /// <summary>
        /// 기본값 설정
        /// </summary>
        private void SetupDefaults()
        {
            try
            {
                // 설명 필드 멀티라인 설정
                if (descriptionField != null)
                {
                    descriptionField.multiline = true;
                }

                // 난이도 라디오 버튼 설정 (라벨 색상 개선)
                if (difficultyGroup != null)
                {
                    difficultyGroup.choices = new List<string> { "쉬움", "보통", "어려움" };
                    difficultyGroup.value = 1; // 보통

                    // 라벨 색상 개선
                    var radioButtons = difficultyGroup.Query<RadioButton>().ToList();
                    foreach (var radioButton in radioButtons)
                    {
                        var label = radioButton.Q<Label>();
                        if (label != null)
                        {
                            label.style.color = new StyleColor(new Color(0.9f, 0.9f, 0.9f)); // 밝은 회색
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCreationController] 기본값 설정 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 이벤트 핸들러 설정
        /// </summary>
        private void SetupEventHandlers()
        {
            try
            {
                // 입력 필드 변경 시 미리보기 업데이트
                if (titleField != null)
                    titleField.RegisterValueChangedCallback(evt => UpdatePreview());

                if (descriptionField != null)
                    descriptionField.RegisterValueChangedCallback(evt => UpdatePreview());

                // 버튼 클릭
                if (createButton != null)
                {
                    createButton.clicked += OnCreateButtonClicked;
                    createButton.SetEnabled(false); // 초기에는 비활성화
                }

                if (cancelButton != null)
                    cancelButton.clicked += OnCancelButtonClicked;

                if (thumbnailButton != null)
                    thumbnailButton.clicked += OnThumbnailButtonClicked;

                // 폼 검증
                RegisterFormValidation();
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCreationController] 이벤트 핸들러 설정 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 폼 검증 등록
        /// </summary>
        private void RegisterFormValidation()
        {
            try
            {
                // 제목 필드 검증
                if (titleField != null)
                {
                    titleField.RegisterValueChangedCallback(evt =>
                    {
                        ValidateForm();

                        // 제목 길이 제한
                        if (evt.newValue?.Length > 50)
                        {
                            titleField.value = evt.previousValue;
                            ShowValidationError("제목은 50자 이내로 입력해주세요.");
                        }
                    });
                }

                // 설명 필드 검증
                if (descriptionField != null)
                {
                    descriptionField.RegisterValueChangedCallback(evt =>
                    {
                        ValidateForm();

                        // 설명 길이 제한
                        if (evt.newValue?.Length > 500)
                        {
                            descriptionField.value = evt.previousValue;
                            ShowValidationError("설명은 500자 이내로 입력해주세요.");
                        }
                    });
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCreationController] 폼 검증 등록 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 테마 목록 로드
        /// </summary>
        private void LoadThemes()
        {
            if (roomDatabase == null || themeDropdown == null) return;

            try
            {
                var themes = roomDatabase.GetAllThemes() ?? new List<ThemeData>();
                availableThemes = themes.Select(t => t.themeName ?? "Unknown").ToList();

                themeDropdown.choices = availableThemes;
                if (availableThemes.Count > 0)
                {
                    themeDropdown.value = availableThemes[0];
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCreationController] 테마 로드 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 미리보기 업데이트
        /// </summary>
        private void UpdatePreview()
        {
            try
            {
                if (previewTitle != null && titleField != null)
                {
                    previewTitle.text = string.IsNullOrEmpty(titleField.value) ? "방 제목" : titleField.value;
                }

                if (previewDescription != null && descriptionField != null)
                {
                    var description = string.IsNullOrEmpty(descriptionField.value)
                        ? "방 설명이 여기에 표시됩니다."
                        : descriptionField.value;

                    // 2줄 이상일 경우 말줄임표 처리
                    var lines = description.Split('\n');
                    if (lines.Length > 2)
                    {
                        description = string.Join("\n", lines.Take(2)) + "...";
                    }
                    else if (description.Length > 60)
                    {
                        description = description.Substring(0, 57) + "...";
                    }

                    previewDescription.text = description;
                }

                if (previewThumbnail != null && selectedThumbnail != null)
                {
                    previewThumbnail.style.backgroundImage = new StyleBackground(selectedThumbnail);
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCreationController] 미리보기 업데이트 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 폼 검증
        /// </summary>
        private bool ValidateForm()
        {
            try
            {
                // 제목 필수
                bool isValid = !string.IsNullOrWhiteSpace(titleField?.value);

                // 설명 필수
                if (string.IsNullOrWhiteSpace(descriptionField?.value))
                {
                    isValid = false;
                }

                // 테마 선택 필수
                if (string.IsNullOrEmpty(themeDropdown?.value))
                {
                    isValid = false;
                }

                // 생성 버튼 활성화/비활성화
                if (createButton != null)
                {
                    createButton.SetEnabled(isValid);
                }

                return isValid;
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCreationController] 폼 검증 오류: {e.Message}");
                return false;
            }
        }

        /// <summary>
        /// 검증 에러 표시
        /// </summary>
        private void ShowValidationError(string message)
        {
            Debug.LogWarning($"[RoomCreationController] 검증 오류: {message}");
            StartCoroutine(ShowErrorMessage(message));
        }

        /// <summary>
        /// 에러 메시지 표시 코루틴
        /// </summary>
        private IEnumerator ShowErrorMessage(string message)
        {
            if (creationScreen == null) yield break;

            VisualElement errorContainer = null;

            try
            {
                errorContainer = creationScreen.Q<VisualElement>("error-container");
                if (errorContainer == null)
                {
                    // 에러 컨테이너 생성
                    errorContainer = CreateErrorContainer(message);
                    creationScreen.Add(errorContainer);
                }
                else
                {
                    var errorLabel = errorContainer.Q<Label>();
                    if (errorLabel != null)
                    {
                        errorLabel.text = message;
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCreationController] 에러 메시지 표시 오류: {e.Message}");
                yield break;
            }

            // 페이드인 - try-catch 블록 밖에서 실행
            yield return StartCoroutine(UIAnimationHelper.FadeIn(errorContainer, 0f, 0.3f));

            // 3초 대기
            yield return new WaitForSeconds(3f);

            // 페이드아웃
            yield return StartCoroutine(UIAnimationHelper.FadeOut(errorContainer, 0f, 0.3f));

            if (creationScreen != null && errorContainer != null)
            {
                creationScreen.Remove(errorContainer);
            }
        }

        private VisualElement CreateErrorContainer(string message)
        {
            var errorContainer = new VisualElement();
            errorContainer.name = "error-container";
            errorContainer.style.position = Position.Absolute;
            errorContainer.style.top = 10;
            errorContainer.style.right = 10;
            errorContainer.style.backgroundColor = new Color(0.8f, 0.2f, 0.2f, 0.9f);
            errorContainer.style.borderTopLeftRadius = 5;
            errorContainer.style.borderTopRightRadius = 5;
            errorContainer.style.borderBottomLeftRadius = 5;
            errorContainer.style.borderBottomRightRadius = 5;
            errorContainer.style.paddingTop = 10;
            errorContainer.style.paddingBottom = 10;
            errorContainer.style.paddingLeft = 15;
            errorContainer.style.paddingRight = 15;

            var errorLabel = new Label(message);
            errorLabel.style.color = Color.white;
            errorLabel.style.fontSize = 14;
            errorContainer.Add(errorLabel);

            return errorContainer;
        }

        /// <summary>
        /// 생성 버튼 클릭
        /// </summary>
        private void OnCreateButtonClicked()
        {
            if (!ValidateForm())
            {
                ShowValidationError("모든 필수 항목을 입력해주세요.");
                return;
            }

            try
            {
                // 방 데이터 생성
                var newRoom = new RoomData
                {
                    roomId = Guid.NewGuid().ToString(),
                    roomTitle = titleField.value?.Trim() ?? "제목 없음",
                    roomDescription = descriptionField.value?.Trim() ?? "설명 없음",
                    themeName = themeDropdown.value ?? "기본",
                    difficulty = GetSelectedDifficulty(),
                    thumbnail = selectedThumbnail,

                    // 초기값
                    likeCount = 0,
                    playCount = 0,
                    commentCount = 0,
                    currentPlayers = 0,

                    // 메타 정보
                    creatorName = "Player", // TODO: 실제 플레이어 이름
                    createdDate = DateTime.Now,
                    lastUpdated = DateTime.Now
                };

                // 데이터베이스에 추가
                if (roomDatabase != null)
                {
                    roomDatabase.AddRoom(newRoom);
                }

                Debug.Log($"[RoomCreationController] 방 생성 완료: {newRoom.roomTitle}");

                // 이벤트 발생
                OnRoomCreated?.Invoke(newRoom);

                // 성공 애니메이션
                PlaySuccessAnimation();
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCreationController] 방 생성 오류: {e.Message}");
                ShowValidationError("방 생성 중 오류가 발생했습니다.");
            }
        }

        /// <summary>
        /// 취소 버튼 클릭
        /// </summary>
        private void OnCancelButtonClicked()
        {
            try
            {
                Debug.Log("[RoomCreationController] 방 생성 취소");

                // 확인 다이얼로그 (선택사항)
                if (HasUnsavedChanges())
                {
                    StartCoroutine(ShowCancelConfirmation());
                }
                else
                {
                    OnCreationCancelled?.Invoke();
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCreationController] 취소 처리 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 취소 확인 다이얼로그
        /// </summary>
        private IEnumerator ShowCancelConfirmation()
        {
            var modalContainer = root?.Q<VisualElement>("modal-container");
            if (modalContainer == null) yield break;

            VisualElement modal = null;

            try
            {
                modalContainer.Clear();
                modalContainer.style.display = DisplayStyle.Flex;

                modal = CreateCancelConfirmationModal(modalContainer);
                modalContainer.Add(modal);
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCreationController] 취소 확인 다이얼로그 오류: {e.Message}");
                yield break;
            }

            // try-catch 블록 밖에서 yield return 수행
            yield return StartCoroutine(UIAnimationHelper.FadeIn(modalContainer));
        }

        private VisualElement CreateCancelConfirmationModal(VisualElement modalContainer)
        {
            var modal = new VisualElement();
            modal.AddToClassList("modal-content");
            modal.style.width = 400;
            modal.style.paddingTop = 30;
            modal.style.paddingBottom = 30;
            modal.style.paddingLeft = 30;
            modal.style.paddingRight = 30;

            var message = new Label("저장하지 않은 변경사항이 있습니다.\n정말로 취소하시겠습니까?");
            message.AddToClassList("modal-text");
            modal.Add(message);

            var buttonContainer = new VisualElement();
            buttonContainer.style.flexDirection = FlexDirection.Row;
            buttonContainer.style.justifyContent = Justify.Center;
            buttonContainer.style.marginTop = 20;

            var confirmButton = new Button(() => { StartCoroutine(HideModalAndCancel(modalContainer)); });
            confirmButton.text = "취소";
            confirmButton.AddToClassList("btn-primary");
            confirmButton.style.marginRight = 10;
            buttonContainer.Add(confirmButton);

            var keepEditingButton = new Button(() => { StartCoroutine(HideModal(modalContainer)); });
            keepEditingButton.text = "계속 편집";
            keepEditingButton.AddToClassList("btn-secondary");
            buttonContainer.Add(keepEditingButton);

            modal.Add(buttonContainer);
            return modal;
        }

        private IEnumerator HideModalAndCancel(VisualElement modalContainer)
        {
            yield return StartCoroutine(UIAnimationHelper.FadeOut(modalContainer, 0f, 0.2f));
            modalContainer.style.display = DisplayStyle.None;
            OnCreationCancelled?.Invoke();
        }

        private IEnumerator HideModal(VisualElement modalContainer)
        {
            yield return StartCoroutine(UIAnimationHelper.FadeOut(modalContainer, 0f, 0.2f));
            modalContainer.style.display = DisplayStyle.None;
        }

        /// <summary>
        /// 썸네일 선택 버튼 클릭 (프리팹 저장 위치 수정)
        /// </summary>
        private void OnThumbnailButtonClicked()
        {
            try
            {
                Debug.Log("[RoomCreationController] 썸네일 선택");

                // 임시로 랜덤 색상 텍스처 생성
                selectedThumbnail = CreateRandomColorTexture();
                UpdatePreview();

                // 선택적으로 프리팹으로 저장 (에디터에서만)
                SaveThumbnailAsPrefab();

                // 썸네일 선택 애니메이션
                if (thumbnailButton != null)
                {
                    StartCoroutine(ThumbnailButtonAnimation());
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCreationController] 썸네일 선택 오류: {e.Message}");
            }
        }

        private void SaveThumbnailAsPrefab()
        {
#if UNITY_EDITOR
            try
            {
                if (selectedThumbnail != null)
                {
                    string fileName = $"Thumbnail_{System.DateTime.Now:yyyyMMdd_HHmmss}.asset";
                    string fullPath = Path.Combine(PREFAB_FOLDER_PATH, fileName);

                    UnityEditor.AssetDatabase.CreateAsset(selectedThumbnail, fullPath);
                    UnityEditor.AssetDatabase.SaveAssets();

                    Debug.Log($"[RoomCreationController] 썸네일 저장됨: {fullPath}");
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCreationController] 썸네일 프리팹 저장 오류: {e.Message}");
            }
#endif
        }

        private IEnumerator ThumbnailButtonAnimation()
        {
            yield return StartCoroutine(UIAnimationHelper.ScaleAnimation(thumbnailButton, Vector3.one,
                new Vector3(1.1f, 1.1f, 1f), 0.1f));
            yield return StartCoroutine(UIAnimationHelper.ScaleAnimation(thumbnailButton, new Vector3(1.1f, 1.1f, 1f),
                Vector3.one, 0.1f));
        }

        /// <summary>
        /// 선택된 난이도 가져오기
        /// </summary>
        private Difficulty GetSelectedDifficulty()
        {
            if (difficultyGroup == null) return Difficulty.Medium;

            return difficultyGroup.value switch
            {
                0 => Difficulty.Easy,
                1 => Difficulty.Medium,
                2 => Difficulty.Hard,
                _ => Difficulty.Medium
            };
        }

        /// <summary>
        /// 저장하지 않은 변경사항 확인
        /// </summary>
        private bool HasUnsavedChanges()
        {
            return !string.IsNullOrWhiteSpace(titleField?.value) ||
                   !string.IsNullOrWhiteSpace(descriptionField?.value) ||
                   selectedThumbnail != null;
        }

        /// <summary>
        /// 폼 초기화
        /// </summary>
        public void ResetForm()
        {
            try
            {
                if (titleField != null) titleField.value = "";
                if (descriptionField != null) descriptionField.value = "";
                if (difficultyGroup != null) difficultyGroup.value = 1;

                selectedThumbnail = null;
                UpdatePreview();
                ValidateForm();

                Debug.Log("[RoomCreationController] 폼 초기화 완료");
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCreationController] 폼 초기화 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 성공 애니메이션
        /// </summary>
        private void PlaySuccessAnimation()
        {
            if (creationScreen == null) return;

            StartCoroutine(SuccessAnimationCoroutine());
        }

        private IEnumerator SuccessAnimationCoroutine()
        {
            VisualElement flash = null;

            try
            {
                // 화면 전체 플래시 효과
                flash = CreateFlashEffect();
                creationScreen.Add(flash);
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCreationController] 성공 애니메이션 오류: {e.Message}");
                yield break;
            }

            // try-catch 블록 밖에서 yield return 수행
            // 페이드 인
            yield return StartCoroutine(UIAnimationHelper.FadeIn(flash, 0f, 0.2f));

            // 페이드 아웃
            yield return StartCoroutine(UIAnimationHelper.FadeOut(flash, 0f, 0.4f));

            if (creationScreen != null && flash != null)
            {
                creationScreen.Remove(flash);
            }

            // 성공 메시지 표시
            yield return StartCoroutine(ShowSuccessMessage());
        }

        private VisualElement CreateFlashEffect()
        {
            var flash = new VisualElement();
            flash.style.position = Position.Absolute;
            flash.style.left = 0;
            flash.style.top = 0;
            flash.style.right = 0;
            flash.style.bottom = 0;
            flash.style.backgroundColor = new Color(0, 1, 0, 0.3f);
            flash.style.opacity = 0;
            return flash;
        }

        /// <summary>
        /// 성공 메시지 표시
        /// </summary>
        private IEnumerator ShowSuccessMessage()
        {
            if (creationScreen == null) yield break;

            VisualElement successContainer = null;
            Label successLabel = null;

            try
            {
                successContainer = CreateSuccessContainer();
                creationScreen.Add(successContainer);

                // 애니메이션
                successLabel = successContainer.Q<Label>();
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCreationController] 성공 메시지 오류: {e.Message}");
                yield break;
            }

            // try-catch 블록 밖에서 yield return 수행
            if (successLabel != null)
            {
                yield return StartCoroutine(UIAnimationHelper.SlideInFromTop(successLabel, 0f, 50f));
            }

            yield return new WaitForSeconds(2f);

            yield return StartCoroutine(UIAnimationHelper.FadeOut(successContainer, 0f, 0.5f));

            if (creationScreen != null && successContainer != null)
            {
                creationScreen.Remove(successContainer);
            }
        }

        private VisualElement CreateSuccessContainer()
        {
            var successContainer = new VisualElement();
            successContainer.style.position = Position.Absolute;
            successContainer.style.left = 0;
            successContainer.style.top = 0;
            successContainer.style.right = 0;
            successContainer.style.bottom = 0;
            successContainer.style.alignItems = Align.Center;
            successContainer.style.justifyContent = Justify.Center;
            successContainer.style.backgroundColor = new Color(0, 0, 0, 0.8f);

            var successLabel = new Label("방이 성공적으로 생성되었습니다!");
            successLabel.style.fontSize = 24;
            successLabel.style.color = Color.white;
            successLabel.style.backgroundColor = new Color(0, 0.8f, 0, 0.9f);
            successLabel.style.borderTopLeftRadius = 10;
            successLabel.style.borderTopRightRadius = 10;
            successLabel.style.borderBottomLeftRadius = 10;
            successLabel.style.borderBottomRightRadius = 10;
            successLabel.style.paddingTop = 20;
            successLabel.style.paddingBottom = 20;
            successLabel.style.paddingLeft = 30;
            successLabel.style.paddingRight = 30;

            successContainer.Add(successLabel);
            return successContainer;
        }

        /// <summary>
        /// 임시 랜덤 색상 텍스처 생성
        /// </summary>
        private Texture2D CreateRandomColorTexture()
        {
            try
            {
                var texture = new Texture2D(256, 256);
                var color = UnityEngine.Random.ColorHSV();

                for (int x = 0; x < 256; x++)
                {
                    for (int y = 0; y < 256; y++)
                    {
                        texture.SetPixel(x, y, color);
                    }
                }

                texture.Apply();
                return texture;
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCreationController] 랜덤 텍스처 생성 오류: {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// 폼 자동 저장
        /// </summary>
        public void AutoSave()
        {
            try
            {
                if (titleField != null)
                    PlayerPrefs.SetString("RoomCreation_Title", titleField.value ?? "");
                if (descriptionField != null)
                    PlayerPrefs.SetString("RoomCreation_Description", descriptionField.value ?? "");
                if (themeDropdown != null)
                    PlayerPrefs.SetString("RoomCreation_Theme", themeDropdown.value ?? "");
                if (difficultyGroup != null)
                    PlayerPrefs.SetInt("RoomCreation_Difficulty", difficultyGroup.value);
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCreationController] 자동 저장 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 자동 저장된 내용 복원
        /// </summary>
        public void RestoreAutoSave()
        {
            try
            {
                if (PlayerPrefs.HasKey("RoomCreation_Title") && titleField != null)
                    titleField.value = PlayerPrefs.GetString("RoomCreation_Title");
                if (PlayerPrefs.HasKey("RoomCreation_Description") && descriptionField != null)
                    descriptionField.value = PlayerPrefs.GetString("RoomCreation_Description");
                if (PlayerPrefs.HasKey("RoomCreation_Theme") && themeDropdown != null)
                    themeDropdown.value = PlayerPrefs.GetString("RoomCreation_Theme");
                if (PlayerPrefs.HasKey("RoomCreation_Difficulty") && difficultyGroup != null)
                    difficultyGroup.value = PlayerPrefs.GetInt("RoomCreation_Difficulty");

                UpdatePreview();
                ValidateForm();
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCreationController] 자동 저장 복원 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 자동 저장 데이터 삭제
        /// </summary>
        public void ClearAutoSave()
        {
            try
            {
                PlayerPrefs.DeleteKey("RoomCreation_Title");
                PlayerPrefs.DeleteKey("RoomCreation_Description");
                PlayerPrefs.DeleteKey("RoomCreation_Theme");
                PlayerPrefs.DeleteKey("RoomCreation_Difficulty");
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCreationController] 자동 저장 삭제 오류: {e.Message}");
            }
        }

        private void OnDestroy()
        {
            try
            {
                // 코루틴 정리
                StopAllCoroutines();

                // 리소스 정리
                selectedThumbnail = null;
                availableThemes?.Clear();
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCreationController] 정리 오류: {e.Message}");
            }
        }
    }
}