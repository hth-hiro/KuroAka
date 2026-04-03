using UnityEngine;
using UnityEngine.InputSystem;

namespace KuroAka
{
    public class ObservableTest : MonoBehaviour
    {
        public Observable<int> Hp = new Observable<int>(10);

        private void Update()
        {
            if (Keyboard.current.digit1Key.wasPressedThisFrame)
            {
                Hp.Value += 1;
            }

            if (Keyboard.current.digit2Key.wasPressedThisFrame)
            {
                Hp.Value -= 1;
            }
        }
    }
}
