//This is intended to show an illustration of how Alert UI behaves

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Calcatz.VNDetectiveGUI {
    public class Alert : FadingMenuBase
    {
        public Button yesButton;
        public Button noButton;

        [Header("Events")]
        public UnityEvent onClickYes;
        public UnityEvent onClickNo;

        private System.Action yesAction;

        private void Awake()
        {
            InitializeGraphicAlphas(GetComponentsInChildren<Graphic>().ToList());

            yesButton.onClick.AddListener(() =>
            {
                onClickYes.Invoke();
                yesAction?.Invoke();
                Hide();
            });

            noButton.onClick.AddListener(() =>
            {
                onClickNo.Invoke();
                Hide();
            });
        }

        public void Show(System.Action onYes)
        {
            yesAction = onYes;
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            yesAction = null;
            gameObject.SetActive(false);
        }
    }
}