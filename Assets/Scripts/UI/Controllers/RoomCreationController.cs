using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RoomCreateScripts;
using UI.Data;
using UI.Utils;
using UnityEngine;
using UnityEngine.UIElements;
using Position = UnityEngine.UIElements.Position;
using RoomData = UI.Data.RoomData;
using SimpleFileBrowser;
using UnityEngine.SceneManagement;

namespace UI.Controllers
{
    /// <summary>
    /// 방 생성 UI를 제어하는 컨트롤러 (프리팹 저장 위치 수정, 안정성 개선)
    /// </summary>
    public class RoomCreationController : MonoBehaviour
    {
        // UI 요소
        private VisualElement _root;
        private VisualElement _creationScreen;

        private VisualElement _keywordListContainer;

        // 입력 필드
        private TextField _titleField;
        private TextField _descriptionField;
        private TextField _keywordInputField;
        private DropdownField _themeDropdown;
        private RadioButtonGroup _difficultyGroup;

        // 버튼
        private Button _createButton;
        private Button _cancelButton;
        private Button _thumbnailButton;
        private Button _keywordSubmitButton;

        // 미리보기
        private VisualElement _previewCard;
        private Label _previewTitle;
        private Label _previewDescription;
        private VisualElement _previewThumbnail;

        // 데이터
        private RoomDatabase _roomDatabase;
        private Texture2D _selectedThumbnail;
        private List<string> _availableThemes;

        private List<string> _keywordsList = new List<string>();

        // 프리팹 저장 경로
        private const string PrefabFolderPath = "Assets/Scripts/UI/Controllers/Prefabs";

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
                _root = rootElement;
                _roomDatabase = database;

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
                if (!Directory.Exists(PrefabFolderPath))
                {
                    Directory.CreateDirectory(PrefabFolderPath);
                    UnityEditor.AssetDatabase.Refresh();
                    Debug.Log($"[RoomCreationController] 프리팹 폴더 생성: {PrefabFolderPath}");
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
            _creationScreen = _root?.Q<VisualElement>("room-creation-screen");
            if (_creationScreen == null)
            {
                Debug.LogError("[RoomCreationController] room-creation-screen을 찾을 수 없습니다!");
                return;
            }

            // 입력 필드
            _titleField = _creationScreen.Q<TextField>("room-title-input");
            _descriptionField = _creationScreen.Q<TextField>("room-description-input");
            _themeDropdown = _creationScreen.Q<DropdownField>("theme-dropdown");
            _difficultyGroup = _creationScreen.Q<RadioButtonGroup>("difficulty-radio");
            _keywordInputField = _creationScreen.Q<TextField>("keyword-input");

            // 버튼
            _createButton = _creationScreen.Q<Button>("create-button");
            _cancelButton = _creationScreen.Q<Button>("cancel-button");
            _thumbnailButton = _creationScreen.Q<Button>("thumbnail-button");
            _keywordSubmitButton = _creationScreen.Q<Button>("keyword-submit");

            // 미리보기
            _previewCard = _creationScreen.Q<VisualElement>("preview-card");
            _previewTitle = _creationScreen.Q<Label>("preview-title");
            _previewDescription = _creationScreen.Q<Label>("preview-description");
            _previewThumbnail = _creationScreen.Q<VisualElement>("preview-thumbnail");
            _keywordListContainer = _creationScreen.Q<VisualElement>("keyword-list");
            Debug.Log(_keywordListContainer == null ? "컨테이너 없음" : "컨테이너 찾음");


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
                if (_descriptionField != null)
                {
                    _descriptionField.multiline = true;
                }

                // 난이도 라디오 버튼 설정 (라벨 색상 개선)
                if (_difficultyGroup != null)
                {
                    _difficultyGroup.choices = new List<string> { "쉬움", "보통", "어려움" };
                    _difficultyGroup.value = 1; // 보통

                    // 라벨 색상 개선
                    var radioButtons = _difficultyGroup.Query<RadioButton>().ToList();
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
                if (_titleField != null)
                    _titleField.RegisterValueChangedCallback(evt => UpdatePreview());

                if (_descriptionField != null)
                    _descriptionField.RegisterValueChangedCallback(evt => UpdatePreview());

                // 버튼 클릭
                if (_createButton != null)
                {
                    _createButton.clicked += OnCreateButtonClicked;
                    _createButton.SetEnabled(false); // 초기에는 비활성화
                }

                if (_cancelButton != null)
                    _cancelButton.clicked += OnCancelButtonClicked;

                if (_thumbnailButton != null)
                    _thumbnailButton.clicked += OnThumbnailButtonClicked;

                if (_keywordSubmitButton != null)
                    _keywordSubmitButton.clicked += OnKeywordSubmitClicked;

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
                if (_titleField != null)
                {
                    _titleField.RegisterValueChangedCallback(evt =>
                    {
                        ValidateForm();

                        // 제목 길이 제한
                        if (evt.newValue?.Length > 50)
                        {
                            _titleField.value = evt.previousValue;
                            ShowValidationError("제목은 50자 이내로 입력해주세요.");
                        }
                    });
                }

                // 설명 필드 검증
                if (_descriptionField != null)
                {
                    _descriptionField.RegisterValueChangedCallback(evt =>
                    {
                        ValidateForm();

                        // 설명 길이 제한
                        if (evt.newValue?.Length > 500)
                        {
                            _descriptionField.value = evt.previousValue;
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
            if (_roomDatabase == null || _themeDropdown == null) return;

            try
            {
                var themes = _roomDatabase.GetAllThemes() ?? new List<ThemeData>();
                _availableThemes = themes.Select(t => t.themeName ?? "Unknown").ToList();

                _themeDropdown.choices = _availableThemes;
                if (_availableThemes.Count > 0)
                {
                    _themeDropdown.value = _availableThemes[0];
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
                if (_previewTitle != null && _titleField != null)
                {
                    _previewTitle.text = string.IsNullOrEmpty(_titleField.value) ? "방 제목" : _titleField.value;
                }

                if (_previewDescription != null && _descriptionField != null)
                {
                    var description = string.IsNullOrEmpty(_descriptionField.value)
                        ? "방 설명이 여기에 표시됩니다."
                        : _descriptionField.value;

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

                    _previewDescription.text = description;
                }

                if (_previewThumbnail != null && _selectedThumbnail != null)
                {
                    _previewThumbnail.style.backgroundImage = new StyleBackground(_selectedThumbnail);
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
                bool isValid = !string.IsNullOrWhiteSpace(_titleField?.value);

                // 설명 필수
                if (string.IsNullOrWhiteSpace(_descriptionField?.value))
                {
                    isValid = false;
                }

                // 테마 선택 필수
                if (string.IsNullOrEmpty(_themeDropdown?.value))
                {
                    isValid = false;
                }

                // 생성 버튼 활성화/비활성화
                if (_createButton != null)
                {
                    _createButton.SetEnabled(isValid);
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
            if (_creationScreen == null) yield break;

            VisualElement errorContainer = null;

            try
            {
                errorContainer = _creationScreen.Q<VisualElement>("error-container");
                if (errorContainer == null)
                {
                    // 에러 컨테이너 생성
                    errorContainer = CreateErrorContainer(message);
                    _creationScreen.Add(errorContainer);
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

            if (_creationScreen != null && errorContainer != null)
            {
                _creationScreen.Remove(errorContainer);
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
        public async void OnCreateButtonClicked()
        {
            if (!ValidateForm())
            {
                ShowValidationError("모든 필수 항목을 입력해주세요.");
                return;
            }
            
            // 생성 버튼을 즉시 비활성화하여 중복 클릭 방지
            _createButton.SetEnabled(false);
    
            Debug.Log("키워드 리스트: " + string.Join(", ", _keywordsList));

            try
            {
                // 방 데이터 생성
                var newRoom = new RoomData
                {
                    roomId = Guid.NewGuid().ToString(),
                    roomTitle = _titleField.value?.Trim() ?? "제목 없음",
                    roomDescription = _descriptionField.value?.Trim() ?? "설명 없음",
                    themeName = _themeDropdown.value ?? "기본",
                    difficulty = GetSelectedDifficulty(),
                    keywords = new List<string>(_keywordsList),
                    thumbnail = _selectedThumbnail,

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

                // 3. (선택적이지만 권장) Firebase에 메타데이터 저장을 먼저 완료하고 기다림
                var firestoreRoom = Manager.FirebaseDataService.Instance.MapToFirestoreRoomData(newRoom);
                bool isSaveSuccess = await Manager.FirebaseDataService.Instance.SaveRoom(firestoreRoom);

                if (!isSaveSuccess)
                {
                    ShowValidationError("방 정보 저장에 실패했습니다.");
                    _createButton.SetEnabled(true); // 실패 시 버튼 다시 활성화
                    return;
                }
        
                Debug.Log($"[RoomCreationController] 방 메타데이터 저장 완료: {newRoom.roomTitle}");

                // 3. RoomParamManager에 데이터 설정
                RoomParamManager.Instance.SetRoomData(newRoom);
        
                // 4. RoomParamManager에 프로세스 시작 "신호"만 보냄 (파라미터는 onFailure 콜백 뿐)
                RoomParamManager.Instance.StartRoomCreationProcess(
                    onFailure: (errorMessage) => {
                        Debug.LogError($"방 생성 프로세스 실패: {errorMessage}");
                        SceneManager.LoadScene("MainScene");
                    }
                );

                PlaySuccessAnimation();
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCreationController] 방 생성 오류: {e.Message}");
                ShowValidationError("방 생성 중 오류가 발생했습니다.");
                _createButton.SetEnabled(true); // 오류 발생 시 버튼 다시 활성화
            }
        }
        
        private IEnumerator SaveRoomAndLoadScene(Manager.RoomData firestoreRoom)
        {
            var saveTask = Manager.FirebaseDataService.Instance.SaveRoom(firestoreRoom);
            while (!saveTask.IsCompleted)
                yield return null;

            if (saveTask.Result)
            {
                SceneManager.LoadScene("RoomCreateScene");
            }
            else
            {
                ShowValidationError("방 저장에 실패했습니다.");
            }
        }

        /// <summary>
        /// 키워드 제출 버튼 클릭
        /// </summary>
        private void OnKeywordSubmitClicked()
        {
            if (_keywordInputField == null) return;
            string keyword = _keywordInputField.value?.Trim();
            if (!string.IsNullOrEmpty(keyword) && !_keywordsList.Contains(keyword))
            {
                _keywordsList.Add(keyword);
                _keywordInputField.value = "";
                UpdateKeywordListUI();
            }
        }

        // 키워드 리스트 UI 갱신 함수
        private void UpdateKeywordListUI()
        {
            if (_keywordListContainer == null) return;
            _keywordListContainer.Clear();
            foreach (var keyword in _keywordsList)
            {
                var label = new Label(keyword);
                label.AddToClassList("keyword-item");
                label.style.color = Color.white;
                _keywordListContainer.Add(label);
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
            var modalContainer = _root?.Q<VisualElement>("modal-container");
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

        /// <summary>
        /// 썸네일 선택 버튼 클릭 (프리팹 저장 위치 수정)
        /// </summary>
        private void OnThumbnailButtonClicked()
        {
            try
            {
                // 파일 다이얼로그 띄우기 (이미지 파일만)
                FileBrowser.SetFilters(true, new FileBrowser.Filter("Images", ".jpg", ".png", ".jpeg"));
                FileBrowser.SetDefaultFilter(".png");
                FileBrowser.ShowLoadDialog(
                    (paths) =>
                    {
                        if (paths.Length > 0)
                        {
                            StartCoroutine(LoadThumbnailFromPath(paths[0]));
                        }
                    },
                    () => { /* 취소 시 */ },
                    FileBrowser.PickMode.Files,
                    false,
                    null,
                    "썸네일 선택",
                    "이미지 선택"
                );
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCreationController] 썸네일 선택 오류: {e.Message}");
            }
        }
        
        private IEnumerator LoadThumbnailFromPath(string path)
        {
            if (string.IsNullOrEmpty(path))
                yield break;

            // 파일을 읽어서 Texture2D로 변환
            byte[] imageData = File.ReadAllBytes(path);
            Texture2D tex = new Texture2D(2, 2);
            if (tex.LoadImage(imageData))
            {
                _selectedThumbnail = tex;
                UpdatePreview();
            }
            else
            {
                ShowValidationError("이미지 파일을 불러올 수 없습니다.");
            }
            yield return null;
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
        /// 선택된 난이도 가져오기
        /// </summary>
        private Difficulty GetSelectedDifficulty()
        {
            if (_difficultyGroup == null) return Difficulty.normal;

            return _difficultyGroup.value switch
            {
                0 => Difficulty.easy,
                1 => Difficulty.normal,
                2 => Difficulty.hard,
                _ => Difficulty.normal
            };
        }

        private void SaveThumbnailAsPrefab()
        {
#if UNITY_EDITOR
            try
            {
                if (_selectedThumbnail != null)
                {
                    string fileName = $"Thumbnail_{System.DateTime.Now:yyyyMMdd_HHmmss}.asset";
                    string fullPath = Path.Combine(PrefabFolderPath, fileName);

                    UnityEditor.AssetDatabase.CreateAsset(_selectedThumbnail, fullPath);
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
            yield return StartCoroutine(UIAnimationHelper.ScaleAnimation(_thumbnailButton, Vector3.one,
                new Vector3(1.1f, 1.1f, 1f), 0.1f));
            yield return StartCoroutine(UIAnimationHelper.ScaleAnimation(_thumbnailButton, new Vector3(1.1f, 1.1f, 1f),
                Vector3.one, 0.1f));
        }

        /// <summary>
        /// 저장하지 않은 변경사항 확인
        /// </summary>
        private bool HasUnsavedChanges()
        {
            return !string.IsNullOrWhiteSpace(_titleField?.value) ||
                   !string.IsNullOrWhiteSpace(_descriptionField?.value) ||
                   _selectedThumbnail != null;
        }

        /// <summary>
        /// 폼 초기화
        /// </summary>
        public void ResetForm()
        {
            try
            {
                if (_titleField != null) _titleField.value = "";
                if (_descriptionField != null) _descriptionField.value = "";
                if (_difficultyGroup != null) _difficultyGroup.value = 1;

                _selectedThumbnail = null;
                UpdatePreview();
                ValidateForm();

                Debug.Log("[RoomCreationController] 폼 초기화 완료");
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCreationController] 폼 초기화 오류: {e.Message}");
            }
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
        /// 성공 애니메이션
        /// </summary>
        private void PlaySuccessAnimation()
        {
            if (_creationScreen == null) return;

            StartCoroutine(SuccessAnimationCoroutine());
        }

        private IEnumerator SuccessAnimationCoroutine()
        {
            VisualElement flash = null;

            try
            {
                // 화면 전체 플래시 효과
                flash = CreateFlashEffect();
                _creationScreen.Add(flash);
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

            if (_creationScreen != null && flash != null)
            {
                _creationScreen.Remove(flash);
            }

            // 성공 메시지 표시
            yield return StartCoroutine(ShowSuccessMessage());
        }

        /// <summary>
        /// 성공 메시지 표시
        /// </summary>
        private IEnumerator ShowSuccessMessage()
        {
            if (_creationScreen == null) yield break;

            VisualElement successContainer = null;
            Label successLabel = null;

            try
            {
                successContainer = CreateSuccessContainer();
                _creationScreen.Add(successContainer);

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

            if (_creationScreen != null && successContainer != null)
            {
                _creationScreen.Remove(successContainer);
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
                if (_titleField != null)
                    PlayerPrefs.SetString("RoomCreation_Title", _titleField.value ?? "");
                if (_descriptionField != null)
                    PlayerPrefs.SetString("RoomCreation_Description", _descriptionField.value ?? "");
                if (_themeDropdown != null)
                    PlayerPrefs.SetString("RoomCreation_Theme", _themeDropdown.value ?? "");
                if (_difficultyGroup != null)
                    PlayerPrefs.SetInt("RoomCreation_Difficulty", _difficultyGroup.value);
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
                if (PlayerPrefs.HasKey("RoomCreation_Title") && _titleField != null)
                    _titleField.value = PlayerPrefs.GetString("RoomCreation_Title");
                if (PlayerPrefs.HasKey("RoomCreation_Description") && _descriptionField != null)
                    _descriptionField.value = PlayerPrefs.GetString("RoomCreation_Description");
                if (PlayerPrefs.HasKey("RoomCreation_Theme") && _themeDropdown != null)
                    _themeDropdown.value = PlayerPrefs.GetString("RoomCreation_Theme");
                if (PlayerPrefs.HasKey("RoomCreation_Difficulty") && _difficultyGroup != null)
                    _difficultyGroup.value = PlayerPrefs.GetInt("RoomCreation_Difficulty");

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
                _selectedThumbnail = null;
                _availableThemes?.Clear();
            }
            catch (Exception e)
            {
                Debug.LogError($"[RoomCreationController] 정리 오류: {e.Message}");
            }
        }
    }
}