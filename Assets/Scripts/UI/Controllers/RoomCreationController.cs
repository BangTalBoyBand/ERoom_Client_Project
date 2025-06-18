using System;
using System.Collections.Generic;
using System.Linq;
using UI.Data;
using UnityEngine;
using UnityEngine.UIElements;
using Random = UnityEngine.Random;

namespace UI.Controllers
{
    /// <summary>
    /// 방 생성 UI를 제어하는 컨트롤러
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

        // 이벤트
        public event Action<RoomData> OnRoomCreated;
        public event Action OnCreationCancelled;

        /// <summary>
        /// 컨트롤러 초기화
        /// </summary>
        public void Initialize(VisualElement rootElement, RoomDatabase database)
        {
            root = rootElement;
            roomDatabase = database;

            FindUIElements();
            SetupEventHandlers();
            LoadThemes();

            Debug.Log("[RoomCreationController] 초기화 완료");
        }

        /// <summary>
        /// UI 요소 찾기
        /// </summary>
        private void FindUIElements()
        {
            creationScreen = root.Q<VisualElement>("room-creation-screen");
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
            // 설명 필드 멀티라인 설정
            if (descriptionField != null)
            {
                descriptionField.multiline = true;

                // --- 💡 이 라인을 삭제하거나 주석 처리하세요 ---
                // descriptionField.style.height = 100; 
            }

            // 난이도 라디오 버튼 설정
            if (difficultyGroup != null)
            {
                difficultyGroup.choices = new List<string> { "쉬움", "보통", "어려움" };
                difficultyGroup.value = 1; // 보통
            }
        }

        /// <summary>
        /// 이벤트 핸들러 설정
        /// </summary>
        private void SetupEventHandlers()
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

        /// <summary>
        /// 폼 검증 등록
        /// </summary>
        private void RegisterFormValidation()
        {
            // 제목 필드 검증
            if (titleField != null)
            {
                titleField.RegisterValueChangedCallback(evt =>
                {
                    ValidateForm();

                    // 제목 길이 제한
                    if (evt.newValue.Length > 50)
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
                    if (evt.newValue.Length > 500)
                    {
                        descriptionField.value = evt.previousValue;
                        ShowValidationError("설명은 500자 이내로 입력해주세요.");
                    }
                });
            }
        }

        /// <summary>
        /// 테마 목록 로드
        /// </summary>
        private void LoadThemes()
        {
            if (roomDatabase == null || themeDropdown == null) return;

            var themes = roomDatabase.GetAllThemes();
            availableThemes = themes.Select(t => t.themeName).ToList();

            themeDropdown.choices = availableThemes;
            if (availableThemes.Count > 0)
            {
                themeDropdown.value = availableThemes[0];
            }
        }

        /// <summary>
        /// 미리보기 업데이트
        /// </summary>
        private void UpdatePreview()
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

        /// <summary>
        /// 폼 검증
        /// </summary>
        private bool ValidateForm()
        {
            // 제목 필수
            bool isValid = !string.IsNullOrWhiteSpace(titleField?.value);

            // 설명 필수
            if (descriptionField == null || string.IsNullOrWhiteSpace(descriptionField.value))
            {
                isValid = false;
            }

            // 테마 선택 필수
            if (themeDropdown == null || string.IsNullOrEmpty(themeDropdown.value))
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

        /// <summary>
        /// 검증 에러 표시
        /// </summary>
        private void ShowValidationError(string message)
        {
            Debug.LogWarning($"[RoomCreationController] 검증 오류: {message}");
            // TODO: UI에 에러 메시지 표시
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

            // 방 데이터 생성
            var newRoom = new RoomData
            {
                roomId = Guid.NewGuid().ToString(),
                roomTitle = titleField.value,
                roomDescription = descriptionField.value,
                themeName = themeDropdown.value,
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

        /// <summary>
        /// 취소 버튼 클릭
        /// </summary>
        private void OnCancelButtonClicked()
        {
            Debug.Log("[RoomCreationController] 방 생성 취소");

            // 확인 다이얼로그 (선택사항)
            if (HasUnsavedChanges())
            {
                // TODO: 확인 다이얼로그 표시
                Debug.Log("[RoomCreationController] 저장하지 않은 변경사항이 있습니다.");
            }

            OnCreationCancelled?.Invoke();
        }

        /// <summary>
        /// 썸네일 선택 버튼 클릭
        /// </summary>
        private void OnThumbnailButtonClicked()
        {
            Debug.Log("[RoomCreationController] 썸네일 선택");
            // TODO: 파일 선택 다이얼로그 또는 미리 정의된 썸네일 선택

            // 임시로 랜덤 색상 텍스처 생성
            selectedThumbnail = CreateRandomColorTexture();
            UpdatePreview();
        }

        /// <summary>
        /// 선택된 난이도 가져오기
        /// </summary>
        private Difficulty GetSelectedDifficulty()
        {
            if (difficultyGroup == null) return Difficulty.Medium;

            switch (difficultyGroup.value)
            {
                case 0: return Difficulty.Easy;
                case 1: return Difficulty.Medium;
                case 2: return Difficulty.Hard;
                default: return Difficulty.Medium;
            }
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
            if (titleField != null) titleField.value = "";
            if (descriptionField != null) descriptionField.value = "";
            if (difficultyGroup != null) difficultyGroup.value = 1;

            selectedThumbnail = null;
            UpdatePreview();
            ValidateForm();

            Debug.Log("[RoomCreationController] 폼 초기화 완료");
        }

        /// <summary>
        /// 성공 애니메이션
        /// </summary>
        private void PlaySuccessAnimation()
        {
            if (creationScreen == null) return;

            // 화면 전체 플래시 효과
            var flash = new VisualElement();
            flash.style.position = Position.Absolute;
            flash.style.left = 0;
            flash.style.top = 0;
            flash.style.right = 0;
            flash.style.bottom = 0;
            flash.style.backgroundColor = new Color(0, 1, 0, 0.3f);
            flash.style.opacity = 0;

            creationScreen.Add(flash);

            // 페이드 인/아웃
            flash.schedule.Execute(() => flash.style.opacity = 1).StartingIn(0);
            flash.schedule.Execute(() => flash.style.opacity = 0).StartingIn(200);
            flash.schedule.Execute(() => creationScreen.Remove(flash)).StartingIn(600);
        }

        /// <summary>
        /// 임시 랜덤 색상 텍스처 생성
        /// </summary>
        private Texture2D CreateRandomColorTexture()
        {
            var texture = new Texture2D(256, 256);
            var color = Random.ColorHSV();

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
    }
}