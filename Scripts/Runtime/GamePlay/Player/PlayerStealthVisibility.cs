using System;
using UnityEngine;

namespace KuroAka
{
    public class PlayerStealthVisibility : MonoBehaviour
    {
        private bool m_isStealthed;

        public event Action<bool> OnStealthChanged;
        public bool IsStealthed => m_isStealthed;

        public void SetStealthed(bool isStealthed)
        {
            if (m_isStealthed == isStealthed)
            {
                return;
            }

            m_isStealthed = isStealthed;
            OnStealthChanged?.Invoke(m_isStealthed);
        }
    }
}
