using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace Calcatz.VNDetectiveGUI {
    public class Gallery : PageMenuBase {

        [Header("Controls")]
        [SerializeField] private Key leftKey = Key.LeftArrow;
        [SerializeField] private Key rightKey = Key.RightArrow;
        [SerializeField] private Key upKey = Key.UpArrow;
        [SerializeField] private Key downKey = Key.DownArrow;

        protected override void Awake() {
            base.Awake();
        }

        protected override void Update() {
            base.Update();
            if (Keyboard.current[leftKey].wasPressedThisFrame) {
                PrevItem(1);
            }
            if (Keyboard.current[rightKey].wasPressedThisFrame) {
                NextItem(1);
            }
            if (Keyboard.current[upKey].wasPressedThisFrame) {
                PrevItem(3);
            }
            if (Keyboard.current[downKey].wasPressedThisFrame) {
                NextItem(3);
            }
        }

    }
}
