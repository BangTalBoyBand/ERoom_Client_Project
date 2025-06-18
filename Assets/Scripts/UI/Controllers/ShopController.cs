using UnityEngine;
using UnityEngine.UIElements;
using System;
using System.Collections.Generic;
using System.Linq;

namespace UI.Controllers
{
    /// <summary>
    /// 상점 UI를 제어하는 컨트롤러 (결제창 연동)
    /// </summary>
    public class ShopController : MonoBehaviour
    {
        // UI 요소
        private VisualElement root;
        private VisualElement shopScreen;
        private VisualElement shopGrid;
        private Label creditBalanceLabel;
        private VisualElement purchaseModal;

        // 상점 아이템 데이터
        private List<ShopItem> shopItems;
        private ShopItem selectedItem;

        // 이벤트
        public event Action<string> OnItemPurchased;
        public event Action<int> OnCreditsChanged;

        /// <summary>
        /// 상점 아이템 데이터 클래스
        /// </summary>
        [Serializable]
        public class ShopItem
        {
            public string itemId;
            public string itemName;
            public string description;
            public int creditAmount;
            public float realMoneyPrice;
            public string priceDisplay;
            public Texture2D icon;
            public bool isPopular;
            public bool isBestValue;
            public int bonusPercent;
        }

        /// <summary>
        /// 컨트롤러 초기화
        /// </summary>
        public void Initialize(VisualElement rootElement)
        {
            root = rootElement;

            FindUIElements();
            SetupShopItems();
            CreateShopUI();

            Debug.Log("[ShopController] 초기화 완료");
        }

        /// <summary>
        /// UI 요소 찾기
        /// </summary>
        private void FindUIElements()
        {
            shopScreen = root.Q<VisualElement>("shop-screen");
            if (shopScreen == null)
            {
                Debug.LogError("[ShopController] shop-screen을 찾을 수 없습니다!");
                return;
            }

            shopGrid = shopScreen.Q<VisualElement>("shop-grid");
            creditBalanceLabel = shopScreen.Q<Label>("credit-balance");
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
                    itemId = "credit_100",
                    itemName = "100 크레딧",
                    description = "기본 크레딧 패키지",
                    creditAmount = 100,
                    realMoneyPrice = 0.99f,
                    priceDisplay = "₩1,100",
                    isPopular = false,
                    isBestValue = false,
                    bonusPercent = 0
                },
                new ShopItem
                {
                    itemId = "credit_500",
                    itemName = "500 크레딧",
                    description = "스탠다드 크레딧 패키지",
                    creditAmount = 500,
                    realMoneyPrice = 4.99f,
                    priceDisplay = "₩5,500",
                    isPopular = true,
                    isBestValue = false,
                    bonusPercent = 10
                },
                new ShopItem
                {
                    itemId = "credit_1000",
                    itemName = "1,000 크레딧",
                    description = "프리미엄 크레딧 패키지",
                    creditAmount = 1000,
                    realMoneyPrice = 9.99f,
                    priceDisplay = "₩11,000",
                    isPopular = false,
                    isBestValue = false,
                    bonusPercent = 20
                },
                new ShopItem
                {
                    itemId = "credit_2500",
                    itemName = "2,500 크레딧",
                    description = "메가 크레딧 패키지",
                    creditAmount = 2500,
                    realMoneyPrice = 19.99f,
                    priceDisplay = "₩22,000",
                    isPopular = false,
                    isBestValue = true,
                    bonusPercent = 50
                },
                new ShopItem
                {
                    itemId = "credit_5000",
                    itemName = "5,000 크레딧",
                    description = "울트라 크레딧 패키지",
                    creditAmount = 5000,
                    realMoneyPrice = 39.99f,
                    priceDisplay = "₩44,000",
                    isPopular = false,
                    isBestValue = false,
                    bonusPercent = 100
                },
                new ShopItem
                {
                    itemId = "starter_pack",
                    itemName = "스타터 팩",
                    description = "신규 유저 특별 혜택!\n300 크레딧 + 보너스 아이템",
                    creditAmount = 300,
                    realMoneyPrice = 2.99f,
                    priceDisplay = "₩3,300",
                    isPopular = true,
                    isBestValue = false,
                    bonusPercent = 0
                }
            };
        }

        /// <summary>
        /// 상점 UI 생성
        /// </summary>
        private void CreateShopUI()
        {
            if (shopGrid == null) return;

            shopGrid.Clear();

            // 크레딧 설명 섹션
            CreateCreditInfoSection();

            // 상점 아이템 카드 생성
            for (int i = 0; i < shopItems.Count; i++)
            {
                CreateShopItemCard(shopItems[i], i);
            }
        }

        /// <summary>
        /// 크레딧 정보 섹션 생성
        /// </summary>
        private void CreateCreditInfoSection()
        {
            var infoSection = new VisualElement();
            infoSection.AddToClassList("credit-info-section");

            var infoTitle = new Label("💎 크레딧이란?");
            infoTitle.AddToClassList("info-title");
            infoSection.Add(infoTitle);

            var infoText = new Label(
                "크레딧은 게임 내에서 특별한 아이템을 구매하거나 " +
                "프리미엄 기능을 이용할 때 사용되는 게임 재화입니다.\n\n" +
                "• 특별한 방 테마 잠금 해제\n" +
                "• 캐릭터 커스터마이징 아이템\n" +
                "• 게임 부스터 및 힌트 구매"
            );
            infoText.AddToClassList("info-text");
            infoSection.Add(infoText);

            shopGrid.Add(infoSection);
        }

        /// <summary>
        /// 상점 아이템 카드 생성 (최종 수정본)
        /// </summary>
        private void CreateShopItemCard(ShopItem item, int index)
        {
            var card = new VisualElement();
            card.AddToClassList("shop-item-card");

            // 인기/베스트 뱃지
            if (item.isPopular)
            {
                var badge = new Label("인기");
                badge.AddToClassList("badge-popular");
                card.Add(badge);
            }
            else if (item.isBestValue)
            {
                var badge = new Label("BEST");
                badge.AddToClassList("badge-best");
                card.Add(badge);
            }

            // 아이콘
            var iconContainer = new VisualElement();
            iconContainer.AddToClassList("item-icon");
            iconContainer.style.unityBackgroundImageTintColor = GetItemColor(item.creditAmount);
            card.Add(iconContainer);
            var iconLabel = new Label("💎");
            iconLabel.AddToClassList("icon-emoji");
            iconContainer.Add(iconLabel);

            // 아이템 이름
            var nameLabel = new Label(item.itemName);
            nameLabel.AddToClassList("item-name");
            card.Add(nameLabel);

            // 보너스 표시
            if (item.bonusPercent > 0)
            {
                var bonusLabel = new Label($"+{item.bonusPercent}% 보너스!");
                bonusLabel.AddToClassList("bonus-label");
                card.Add(bonusLabel);
            }

            // 설명
            var descLabel = new Label(item.description);
            descLabel.AddToClassList("item-description");
            card.Add(descLabel);

            // 하단 요소를 맨 아래로 밀어내기 위한 스페이서 (카드 간 높이 정렬을 위해 필수)
            var spacer = new VisualElement();
            spacer.style.flexGrow = 1;
            card.Add(spacer);

            // 가격과 구매 버튼을 담을 컨테이너
            var priceBuyContainer = new VisualElement();
            priceBuyContainer.AddToClassList("price-buy-container");
            card.Add(priceBuyContainer);

            // 가격
            var priceLabel = new Label(item.priceDisplay);
            priceLabel.AddToClassList("item-price");
            priceBuyContainer.Add(priceLabel);

            // 구매 버튼
            var buyButton = new Button(() => OnBuyButtonClicked(item));
            buyButton.text = "구매하기";
            buyButton.AddToClassList("buy-button");
            priceBuyContainer.Add(buyButton);

            // 호버 효과
            card.RegisterCallback<MouseEnterEvent>(evt =>
            {
                card.AddToClassList("hovered");
                card.style.scale = new Scale(new Vector3(1.05f, 1.05f, 1f));
            });
            card.RegisterCallback<MouseLeaveEvent>(evt =>
            {
                card.RemoveFromClassList("hovered");
                card.style.scale = new Scale(Vector3.one);
            });

            shopGrid.Add(card);

            // 진입 애니메이션
            PlayCardEnterAnimation(card, index * 0.1f);
        }

        /// <summary>
        /// 크레딧 양에 따른 색상
        /// </summary>
        private Color GetItemColor(int creditAmount)
        {
            if (creditAmount >= 5000) return new Color(1f, 0.843f, 0f); // Gold
            if (creditAmount >= 2500) return new Color(0.678f, 0.847f, 0.902f); // Light Blue
            if (creditAmount >= 1000) return new Color(0.502f, 0f, 0.502f); // Purple
            if (creditAmount >= 500) return new Color(0f, 0.502f, 0f); // Green
            return new Color(0.5f, 0.5f, 0.5f); // Gray
        }

        /// <summary>
        /// 구매 버튼 클릭 처리
        /// </summary>
        private void OnBuyButtonClicked(ShopItem item)
        {
            Debug.Log($"[ShopController] 구매 시도: {item.itemName}");

            selectedItem = item;

            // 바로 결제창 열기 (모달 없이)
            // OpenPaymentWindow(item);

            // 또는 확인 모달 표시 (기존 방식)
            ShowPurchaseModal(item);
        }

        /// <summary>
        /// 구매 모달 표시
        /// </summary>
        private void ShowPurchaseModal(ShopItem item)
        {
            if (purchaseModal == null)
            {
                CreatePurchaseModal();
            }

            // 모달 내용 업데이트
            var modalTitle = purchaseModal.Q<Label>("modal-title");
            if (modalTitle != null)
            {
                modalTitle.text = "구매 확인";
            }

            var modalContent = purchaseModal.Q<Label>("modal-content");
            if (modalContent != null)
            {
                modalContent.text = $"{item.itemName}을(를) {item.priceDisplay}에 구매하시겠습니까?\n" +
                                    $"구매 시 {item.creditAmount} 크레딧을 받게 됩니다.";
            }

            // 모달 표시
            purchaseModal.style.display = DisplayStyle.Flex;
            purchaseModal.style.opacity = 0;

            purchaseModal.schedule.Execute(() => { purchaseModal.style.opacity = 1; }).StartingIn(10);
        }

        /// <summary>
        /// 구매 모달 생성
        /// </summary>
        private void CreatePurchaseModal()
        {
            purchaseModal = new VisualElement();
            purchaseModal.name = "purchase-modal";
            purchaseModal.AddToClassList("modal-overlay");

            var modalContent = new VisualElement();
            modalContent.AddToClassList("modal-content");

            // 제목
            var title = new Label("구매 확인");
            title.name = "modal-title";
            title.AddToClassList("modal-title");
            modalContent.Add(title);

            // 내용
            var content = new Label();
            content.name = "modal-content";
            content.AddToClassList("modal-text");
            modalContent.Add(content);

            // 버튼 컨테이너
            var buttonContainer = new VisualElement();
            buttonContainer.AddToClassList("modal-buttons");

            // 확인 버튼
            var confirmButton = new Button(OnPurchaseConfirmed);
            confirmButton.text = "구매";
            confirmButton.AddToClassList("confirm-button");
            buttonContainer.Add(confirmButton);

            // 취소 버튼
            var cancelButton = new Button(OnPurchaseCancelled);
            cancelButton.text = "취소";
            cancelButton.AddToClassList("cancel-button");
            buttonContainer.Add(cancelButton);

            modalContent.Add(buttonContainer);
            purchaseModal.Add(modalContent);

            // 오버레이 클릭 시 닫기
            purchaseModal.RegisterCallback<ClickEvent>(evt =>
            {
                if (evt.target == purchaseModal)
                {
                    OnPurchaseCancelled();
                }
            });

            shopScreen.Add(purchaseModal);
        }

        /// <summary>
        /// 구매 확인
        /// </summary>
        private void OnPurchaseConfirmed()
        {
            if (selectedItem == null) return;

            Debug.Log($"[ShopController] 결제창 열림 - 상품: {selectedItem.itemName}, 가격: {selectedItem.priceDisplay}");

            // 결제창 열기 (실제 결제 사이트로 연결)
            OpenPaymentWindow(selectedItem);

            // 모달 닫기
            HidePurchaseModal();
        }

        /// <summary>
        /// 결제창 열기
        /// </summary>
        private void OpenPaymentWindow(ShopItem item)
        {
            // 실제 결제 사이트 URL 생성
            string paymentUrl = GeneratePaymentUrl(item);

            Debug.Log($"[ShopController] 결제창 열림");
            Debug.Log($"[ShopController] 상품 ID: {item.itemId}");
            Debug.Log($"[ShopController] 상품명: {item.itemName}");
            Debug.Log($"[ShopController] 크레딧: {item.creditAmount}");
            Debug.Log($"[ShopController] 가격: {item.priceDisplay}");
            Debug.Log($"[ShopController] 결제 URL: {paymentUrl}");

            // 실제로는 Application.OpenURL(paymentUrl)을 사용하여 브라우저 열기
            // Application.OpenURL(paymentUrl);

            // 결제 대기 상태 표시 (선택사항)
            ShowPaymentPendingMessage();
        }

        /// <summary>
        /// 결제 URL 생성
        /// </summary>
        private string GeneratePaymentUrl(ShopItem item)
        {
            // 실제 결제 사이트 URL에 파라미터 추가
            string baseUrl = "https://your-payment-site.com/purchase";
            string userId = "user123"; // 실제 유저 ID
            string productId = item.itemId;
            string amount = item.realMoneyPrice.ToString("F2");

            return $"{baseUrl}?user={userId}&product={productId}&amount={amount}";
        }

        /// <summary>
        /// 결제 대기 메시지 표시
        /// </summary>
        private void ShowPaymentPendingMessage()
        {
            Debug.Log("[ShopController] 결제 진행 중... 브라우저에서 결제를 완료해주세요.");

            // TODO: UI에 결제 대기 메시지 표시
            // 예: "결제창이 열렸습니다. 결제 완료 후 게임으로 돌아와주세요."
        }

        /// <summary>
        /// 구매 취소
        /// </summary>
        private void OnPurchaseCancelled()
        {
            Debug.Log("[ShopController] 구매 취소");
            HidePurchaseModal();
        }

        /// <summary>
        /// 구매 모달 숨기기
        /// </summary>
        private void HidePurchaseModal()
        {
            if (purchaseModal == null) return;

            purchaseModal.style.opacity = 0;

            purchaseModal.schedule.Execute(() => { purchaseModal.style.display = DisplayStyle.None; }).StartingIn(300);
        }

        /// <summary>
        /// 결제 완료 처리 (외부에서 호출)
        /// </summary>
        public void OnPaymentCompleted(string itemId, bool success)
        {
            if (success)
            {
                Debug.Log($"[ShopController] 결제 성공: {itemId}");

                // 구매한 아이템 찾기
                var purchasedItem = shopItems.FirstOrDefault(item => item.itemId == itemId);
                if (purchasedItem != null)
                {
                    // 크레딧 추가
                    UpdateCreditBalance(purchasedItem.creditAmount);

                    // 이벤트 발생
                    OnItemPurchased?.Invoke(itemId);
                    OnCreditsChanged?.Invoke(purchasedItem.creditAmount);

                    // 성공 애니메이션
                    PlayPurchaseSuccessAnimation();
                }
            }
            else
            {
                Debug.Log($"[ShopController] 결제 실패 또는 취소: {itemId}");
            }
        }

        /// <summary>
        /// 크레딧 잔액 업데이트
        /// </summary>
        private void UpdateCreditBalance(int addedCredits)
        {
            // TODO: 실제 크레딧 잔액 가져오기
            int currentCredits = 1250; // 예시
            int newCredits = currentCredits + addedCredits;

            if (creditBalanceLabel != null)
            {
                creditBalanceLabel.text = $"💎 {newCredits}";

                // 증가 애니메이션
                creditBalanceLabel.AddToClassList("credit-increased");
                creditBalanceLabel.schedule.Execute(() =>
                {
                    creditBalanceLabel.RemoveFromClassList("credit-increased");
                }).StartingIn(1000);
            }
        }

        /// <summary>
        /// 카드 진입 애니메이션
        /// </summary>
        private void PlayCardEnterAnimation(VisualElement card, float delay)
        {
            card.style.opacity = 0;
            card.style.translate = new Translate(0, 20, 0);

            card.schedule.Execute(() =>
            {
                card.style.opacity = 1;
                card.style.translate = new Translate(0, 0, 0);
            }).StartingIn((long)(delay * 1000));
        }

        /// <summary>
        /// 구매 성공 애니메이션
        /// </summary>
        private void PlayPurchaseSuccessAnimation()
        {
            // 화면에 파티클 효과
            for (int i = 0; i < 10; i++)
            {
                var particle = new Label("💎");
                particle.AddToClassList("purchase-particle");
                particle.style.position = Position.Absolute;
                particle.style.left = UnityEngine.Random.Range(20, 80);
                particle.style.top = 50;

                shopScreen.Add(particle);

                // 애니메이션
                float randomX = UnityEngine.Random.Range(-100, 100);
                float randomDelay = UnityEngine.Random.Range(0, 0.5f);

                particle.schedule.Execute(() =>
                {
                    particle.style.top = 100;
                    particle.style.left = particle.style.left.value.value + randomX;
                    particle.style.opacity = 0;
                }).StartingIn((long)(randomDelay * 1000));

                particle.schedule.Execute(() => { shopScreen.Remove(particle); }).StartingIn(2000);
            }
        }

        /// <summary>
        /// 상점 아이템 새로고침
        /// </summary>
        public void RefreshItems()
        {
            Debug.Log("[ShopController] 상점 아이템 새로고침");
            CreateShopUI();
        }
    }
}