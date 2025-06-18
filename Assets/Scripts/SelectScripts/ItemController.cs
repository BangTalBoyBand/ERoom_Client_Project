using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Calcatz.VNDetectiveGUI
{
    public class ItemController : MonoBehaviour
    {
        [SerializeField] private Alert confirmAlert;
        
        [SerializeField] private Button item1Button;
        [SerializeField] private Button item2Button;

        [SerializeField] private PageItemContainer item1Container;
        [SerializeField] private PageItemContainer item2Container;

        private void Awake()
        {
            item1Button.onClick.AddListener(() => {
                Debug.Log("Item 1 Clicked");
                HandleItemClick(item1Container, item2Container, "roomCreateScene");
            });

            item2Button.onClick.AddListener(() => {
                Debug.Log("Item 2 Clicked");
                HandleItemClick(item2Container, item1Container, "roomListScene");
            });
        }

        private void HandleItemClick(PageItemContainer selected, PageItemContainer other, string sceneName)
        {
            selected.Highlight();
            other.UnHighlight();
            confirmAlert.Show(() => {
                SceneManager.LoadScene(sceneName);
            });
        }
    }
}
