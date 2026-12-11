using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Firebase;
using Firebase.Auth;
using Firebase.Extensions;
using UnityEngine.Networking;

namespace UI.Controllers
{
    /// <summary>
    /// 상점 UI를 제어하는 컨트롤러 (크레딧 전체 표시)
    /// </summary>
    public class ShopController : MonoBehaviour
    {
        // UI 요소
        private VisualElement root;
        private VisualElement shopScreen;
        private ScrollView shopScroll;
        private VisualElement shopGrid;
        private Label creditBalance;
        private VisualElement purchaseModal;

        // 데이터
        private List<ShopItem> shopItems;
        private int playerCredits = 1250;
        private int creditAmountToSend;

        // 이벤트
        public event Action<string> OnItemPurchased;

        /// <summary>
        /// 상점 아이템 데이터 클래스
        /// </summary>
        [Serializable]
        public class ShopItem
        {
            public string itemId;
            public string itemName;
            public string description;
            public int price;
            public string iconText; // 아이콘 텍스트 (이모지 대신)
            public bool isBestSeller;
            public bool isPopular;
            public int bonusPercent;
        }

        /// <summary>
        /// 컨트롤러 초기화
        /// </summary>
        public void Initialize(VisualElement rootElement)
        {
            try
            {
                root = rootElement;

                FindUIElements();
                SetupShopItems();
                UpdateUI();

                Debug.Log("[ShopController] 초기화 완료");
            }
            catch (Exception e)
            {
                Debug.LogError($"[ShopController] 초기화 오류: {e.Message}");
            }
        }

        /// <summary>
        /// UI 요소 찾기
        /// </summary>
        private void FindUIElements()
        {
            shopScreen = root?.Q<VisualElement>("shop-screen");
            if (shopScreen == null)
            {
                Debug.LogError("[ShopController] shop-screen을 찾을 수 없습니다!");
                return;
            }

            shopScroll = shopScreen.Q<ScrollView>("shop-scroll");
            shopGrid = shopScreen.Q<VisualElement>("shop-grid");
            creditBalance = shopScreen.Q<Label>("credit-balance");
            purchaseModal = shopScreen.Q<VisualElement>("purchase-modal");

            // 초기 상태 설정
            if (purchaseModal != null)
            {
                purchaseModal.style.display = DisplayStyle.None;
            }
        }

        /// <summary>
        /// 상점 아이템 설정
        /// </summary>
        private void SetupShopItems()
        {
            shopItems = new List<ShopItem>
            {
                new ShopItem
                {
                    itemId = "credits_small",
                    itemName = "소량 크레딧",
                    description = "1,000 크레딧을 획득합니다.",
                    price = 100,
                    iconText = "C",
                    isBestSeller = false,
                    isPopular = true,
                    bonusPercent = 0
                },
                new ShopItem
                {
                    itemId = "credits_medium",
                    itemName = "중간 크레딧",
                    description = "5,000 크레딧을 획득합니다.",
                    price = 450,
                    iconText = "C+",
                    isBestSeller = true,
                    isPopular = false,
                    bonusPercent = 10
                },
                new ShopItem
                {
                    itemId = "credits_large",
                    itemName = "대량 크레딧",
                    description = "12,000 크레딧을 획득합니다.",
                    price = 1000,
                    iconText = "C++",
                    isBestSeller = false,
                    isPopular = false,
                    bonusPercent = 20
                },
                new ShopItem
                {
                    itemId = "hint_pack",
                    itemName = "힌트 팩",
                    description = "어려운 퍼즐을 위한 힌트 5개",
                    price = 200,
                    iconText = "H",
                    isBestSeller = false,
                    isPopular = true,
                    bonusPercent = 0
                },
                new ShopItem
                {
                    itemId = "premium_theme",
                    itemName = "프리미엄 테마",
                    description = "특별한 테마 잠금 해제",
                    price = 800,
                    iconText = "T",
                    isBestSeller = false,
                    isPopular = false,
                    bonusPercent = 0
                },
                new ShopItem
                {
                    itemId = "skip_ticket",
                    itemName = "스킵 티켓",
                    description = "어려운 퍼즐을 건너뛸 수 있습니다",
                    price = 150,
                    iconText = "S",
                    isBestSeller = false,
                    isPopular = false,
                    bonusPercent = 0
                }
            };
        }

        /// <summary>
        /// UI 업데이트
        /// </summary>
        private void UpdateUI()
        {
            UpdateCreditDisplay();
            CreateShopItems();
        }

        /// <summary>
        /// 크레딧 표시 업데이트 - 전체 숫자 표시
        /// </summary>
        private void UpdateCreditDisplay()
        {
            if (creditBalance != null)
            {
                creditBalance.text = $"보유 크레딧: {FormatNumber(playerCredits)}";
            }
        }

        /// <summary>
        /// 상점 아이템 생성
        /// </summary>
        private void CreateShopItems()
        {
            if (shopGrid == null) return;

            try
            {
                shopGrid.Clear();

                // 정보 섹션 추가
                CreateInfoSection();

                // 각 아이템 카드 생성
                foreach (var item in shopItems)
                {
                    CreateShopItemCard(item);
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[ShopController] 상점 아이템 생성 오류: {e.Message}");
            }
        }

        private void CreateInfoSection()
        {
            var infoSection = new VisualElement();
            infoSection.AddToClassList("credit-info-section");

            var infoTitle = new Label("크레딧으로 할 수 있는 일");
            infoTitle.AddToClassList("info-title");
            infoSection.Add(infoTitle);

            var infoText = new Label("크레딧을 사용하여 힌트를 구매하고, 특별한 테마를 잠금 해제하며, 다양한 도구를 획득할 수 있습니다.");
            infoText.AddToClassList("info-text");
            infoSection.Add(infoText);

            shopGrid.Add(infoSection);
        }

        private void CreateShopItemCard(ShopItem item)
        {
            var card = new VisualElement();
            card.AddToClassList("shop-item-card");

            // 배지 추가
            if (item.isBestSeller)
            {
                var badge = new Label("BEST");
                badge.AddToClassList("badge-best");
                card.Add(badge);
            }
            else if (item.isPopular)
            {
                var badge = new Label("인기");
                badge.AddToClassList("badge-popular");
                card.Add(badge);
            }

            // 아이콘
            var iconContainer = new VisualElement();
            iconContainer.AddToClassList("item-icon");

            var iconText = new Label(item.iconText);
            iconText.AddToClassList("icon-text");
            iconContainer.Add(iconText);
            card.Add(iconContainer);

            // 아이템 이름
            var nameLabel = new Label(item.itemName);
            nameLabel.AddToClassList("item-name");
            card.Add(nameLabel);

            // 보너스 라벨 (있는 경우)
            if (item.bonusPercent > 0)
            {
                var bonusLabel = new Label($"+{item.bonusPercent}% 보너스");
                bonusLabel.AddToClassList("bonus-label");
                card.Add(bonusLabel);
            }

            // 설명
            var descLabel = new Label(item.description);
            descLabel.AddToClassList("item-description");
            card.Add(descLabel);

            // 가격 및 구매 버튼 컨테이너
            var priceBuyContainer = new VisualElement();
            priceBuyContainer.AddToClassList("price-buy-container");

            // 가격 - 전체 숫자 표시
            var priceLabel = new Label($"{FormatNumber(item.price)} C");
            priceLabel.AddToClassList("item-price");
            priceBuyContainer.Add(priceLabel);

            // 구매 버튼
            var buyButton = new Button(() => OnBuyButtonClicked(item));
            buyButton.text = "구매";
            buyButton.AddToClassList("buy-button");

            // 크레딧 부족 시 비활성화
            if (playerCredits < item.price)
            {
                buyButton.SetEnabled(false);
                buyButton.style.opacity = 0.5f;
            }

            priceBuyContainer.Add(buyButton);
            card.Add(priceBuyContainer);

            shopGrid.Add(card);
        }

        /// <summary>
        /// 구매 버튼 클릭
        /// </summary>
        private void OnBuyButtonClicked(ShopItem item)
        {
            try
            {
                if (playerCredits >= item.price)
                {
                    StartCoroutine(ShowPurchaseConfirmation(item));
                }
                else
                {
                    ShowInsufficientCreditsMessage();
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[ShopController] 구매 버튼 클릭 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 구매 확인 다이얼로그
        /// </summary>
        private IEnumerator ShowPurchaseConfirmation(ShopItem item)
        {
            if (purchaseModal == null) yield break;

            VisualElement modal = null;
            bool hasError = false;

            try
            {
                purchaseModal.Clear();
                purchaseModal.style.display = DisplayStyle.Flex;

                modal = CreatePurchaseModal(item);
                purchaseModal.Add(modal);

                // 페이드인 애니메이션 준비 (간단한 방식)
                purchaseModal.style.opacity = 0;
            }
            catch (Exception e)
            {
                Debug.LogError($"[ShopController] 구매 확인 다이얼로그 오류: {e.Message}");
                hasError = true;
            }

            // try-catch 블록 밖에서 yield return 수행
            if (!hasError)
            {
                yield return null;
                purchaseModal.style.opacity = 1;
            }
        }

        private VisualElement CreatePurchaseModal(ShopItem item)
        {
            var modal = new VisualElement();
            modal.AddToClassList("modal-content");

            var title = new Label("구매 확인");
            title.AddToClassList("modal-title");
            modal.Add(title);

            // 메시지에서도 전체 숫자 표시
            var message = new Label($"{item.itemName}을(를) {FormatNumber(item.price)} 크레딧에 구매하시겠습니까?");
            message.AddToClassList("modal-text");
            modal.Add(message);

            var buttonContainer = new VisualElement();
            buttonContainer.AddToClassList("modal-buttons");

            var confirmButton = new Button(() => ConfirmPurchase(item));
            confirmButton.text = "구매";
            confirmButton.AddToClassList("confirm-button");
            buttonContainer.Add(confirmButton);

            var cancelButton = new Button(() => CancelPurchase());
            cancelButton.text = "취소";
            cancelButton.AddToClassList("cancel-button");
            buttonContainer.Add(cancelButton);

            modal.Add(buttonContainer);
            return modal;
        }

        /// <summary>
        /// 구매 확정
        /// </summary>
        private void ConfirmPurchase(ShopItem item)
        {
            SearchToken(item.price);
        }

        /// <summary>
        /// 구매 취소
        /// </summary>
        private void CancelPurchase()
        {
            if (purchaseModal != null)
            {
                purchaseModal.style.display = DisplayStyle.None;
            }
        }

        /// <summary>
        /// 크레딧 부족 메시지
        /// </summary>
        private void ShowInsufficientCreditsMessage()
        {
            Debug.Log("[ShopController] 크레딧이 부족합니다!");
            // 간단한 메시지 표시 (실제 구현에서는 모달이나 토스트 메시지 사용)
        }

        /// <summary>
        /// 구매 애니메이션
        /// </summary>
        private void PlayPurchaseAnimation()
        {
            // 간단한 구매 성공 애니메이션
            StartCoroutine(PurchaseAnimationCoroutine());
        }

        private IEnumerator PurchaseAnimationCoroutine()
        {
            Color originalColor = Color.white;

            try
            {
                // 크레딧 표시에 간단한 효과 적용
                if (creditBalance != null)
                {
                    var style = creditBalance.style;
                    if (style.color.value != null)
                    {
                        originalColor = style.color.value;
                    }

                    creditBalance.style.color = Color.green;
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[ShopController] 구매 애니메이션 색상 변경 오류: {e.Message}");
            }

            // try-catch 블록 밖에서 yield return 수행
            yield return new WaitForSeconds(0.5f);

            // 원래 색상으로 복원
            if (creditBalance != null)
            {
                creditBalance.style.color = originalColor;
            }
        }

        /// <summary>
        /// 숫자 포맷팅 - K, M 사용하지 않고 전체 표시
        /// </summary>
        private string FormatNumber(int number)
        {
            return number.ToString("#,##0");
        }

        /// <summary>
        /// 상점 아이템 새로고침
        /// </summary>
        public void RefreshItems()
        {
            try
            {
                UpdateUI();
            }
            catch (Exception e)
            {
                Debug.LogError($"[ShopController] 아이템 새로고침 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 크레딧 추가 (외부에서 호출)
        /// </summary>
        public void AddCredits(int amount)
        {
            try
            {
                playerCredits += amount;
                UpdateCreditDisplay();
                RefreshItems(); // 구매 가능 상태 업데이트
            }
            catch (Exception e)
            {
                Debug.LogError($"[ShopController] 크레딧 추가 오류: {e.Message}");
            }
        }

        /// <summary>
        /// 현재 크레딧 가져오기
        /// </summary>
        public int GetCredits()
        {
            return playerCredits;
        }

        /// <summary>
        /// 크레딧 설정
        /// </summary>
        public void SetCredits(int amount)
        {
            try
            {
                playerCredits = Mathf.Max(0, amount);
                UpdateCreditDisplay();
                RefreshItems();
            }
            catch (Exception e)
            {
                Debug.LogError($"[ShopController] 크레딧 설정 오류: {e.Message}");
            }
        }

        private void OnDestroy()
        {
            try
            {
                // 코루틴 정리
                StopAllCoroutines();

                // 리소스 정리
                shopItems?.Clear();
            }
            catch (Exception e)
            {
                Debug.LogError($"[ShopController] 정리 오류: {e.Message}");
            }
        }

        public void SearchToken(int creditAmount)
        {
            FirebaseUser user = FirebaseAuth.DefaultInstance.CurrentUser;
            if (user != null)
            {
                user.TokenAsync(false).ContinueWithOnMainThread(task =>
                {
                    if (task.IsCompletedSuccessfully)
                    {
                        StartCoroutine(SendRequestCoroutine(task.Result, creditAmount));
                    }
                    else
                    {
                        Debug.LogError("토큰 요청 실패: " + task.Exception);
                    }
                });
            }
            else
            {
                Debug.LogError("현재 로그인된 사용자가 없습니다.");
            }
        }
        private IEnumerator SendRequestCoroutine(string idToken, int creditAmount = 0) {
            // var request = new UnityWebRequest("https://localhost:7999/verify-token", "GET");
            var request = new UnityWebRequest("https://e-room-server.vercel.app/verify-token", "GET");
            // SSL 인증서 우회 (로컬테스트 용.)
            request.certificateHandler = new BypassCertificate();

            request.SetRequestHeader("Authorization", "Bearer " + idToken);
            // 응답 바디 읽기용 핸들러 추가
            request.downloadHandler = new DownloadHandlerBuffer();
            // request.SetRequestHeader("Content-Type", "application/json");
            
            yield return request.SendWebRequest(); 
            if (request.result == UnityWebRequest.Result.Success) {
                // 들어온 값 출력인데 들어오게 할 필요가 없을듯.
                Debug.Log("응답 성공!: " + request.downloadHandler.text);
                // json을 TokenResponse타입으로 바꾸는것. 
                var response = JsonUtility.FromJson<TokenResponse>(request.downloadHandler.text);
                Debug.Log("url 테스트: " + response.redirectUrl);
                // 크레딧샵 웹사이트 열기. redirectUrl이 서버에서 보낸 크레딧샵 url
                // if (response.success) {Application.OpenURL(response.redirectUrl);}
                
                if (response.success) {
                    // 크레딧 정보를 URL 파라미터로 추가
                    string finalUrl = response.redirectUrl;
                    if (creditAmount > 0) {
                        finalUrl += $"&credit={creditAmount}";
                    }
                    Debug.Log("url 테스트2: " + finalUrl);
                    Application.OpenURL(finalUrl);
                }

            } else {
                Debug.LogError("응답 실패: " + request.error);
            }
            request.Dispose();
        }

        // 결제 성공 콜백 함수
        private void OnPaymentSuccess(ShopItem item)
        {
            playerCredits -= item.price;
            UpdateCreditDisplay();
            OnItemPurchased?.Invoke(item.itemId);
            CancelPurchase();
            RefreshItems();
            PlayPurchaseAnimation();
        }
    }

    [Serializable]
    public class TokenResponse
    {
        public bool success;
        public string redirectUrl;
    }

    public class BypassCertificate : CertificateHandler
    {
        protected override bool ValidateCertificate(byte[] certificateData)
        {
            // 모든 인증서를 신뢰 (주의: 운영 환경에서는 사용 금지!)
            return true;
        }
    }
}