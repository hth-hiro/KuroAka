using System;
using TMPro;
using UnityEngine;

namespace KuroAka
{
    public class ConfirmPopup : MonoBehaviour
    {
        [SerializeField] private GameObject m_root;
        [SerializeField] private TextMeshProUGUI m_messageText;
        [SerializeField] private TextMeshProUGUI m_confirmButtonText;
        [SerializeField] private TextMeshProUGUI m_cancelButtonText;
        [SerializeField] private string m_defaultConfirmLabel = "확인";
        [SerializeField] private string m_defaultCancelLabel = "취소";

        private Action m_onConfirm;
        private Action m_onCancel;

        private void Awake()
        {
            if (m_confirmButtonText != null && string.IsNullOrWhiteSpace(m_defaultConfirmLabel))
            {
                m_defaultConfirmLabel = m_confirmButtonText.text;
            }

            if (m_cancelButtonText != null && string.IsNullOrWhiteSpace(m_defaultCancelLabel))
            {
                m_defaultCancelLabel = m_cancelButtonText.text;
            }
        }

        public void Show(string message, Action onConfirm)
        {
            Show(message, onConfirm, null, null, null);
        }

        public void Show(string message, Action onConfirm, Action onCancel, string confirmLabel, string cancelLabel)
        {
            if (m_root != null)
            {
                m_root.SetActive(true);
            }
            else
            {
                gameObject.SetActive(true);
            }

            if (m_messageText != null)
            {
                m_messageText.text = message ?? string.Empty;
            }

            if (m_confirmButtonText != null)
            {
                m_confirmButtonText.text = string.IsNullOrWhiteSpace(confirmLabel) ? m_defaultConfirmLabel : confirmLabel;
            }

            if (m_cancelButtonText != null)
            {
                m_cancelButtonText.text = string.IsNullOrWhiteSpace(cancelLabel) ? m_defaultCancelLabel : cancelLabel;
            }

            m_onConfirm = onConfirm;
            m_onCancel = onCancel;
        }

        public void Hide()
        {
            if (m_root != null)
            {
                m_root.SetActive(false);
            }
            else
            {
                gameObject.SetActive(false);
            }

            if (m_confirmButtonText != null)
            {
                m_confirmButtonText.text = m_defaultConfirmLabel;
            }

            if (m_cancelButtonText != null)
            {
                m_cancelButtonText.text = m_defaultCancelLabel;
            }

            m_onConfirm = null;
            m_onCancel = null;
        }

        public void OnClickConfirm()
        {
            Action onConfirm = m_onConfirm;
            Hide();
            onConfirm?.Invoke();
        }

        public void OnClickCancel()
        {
            Action onCancel = m_onCancel;
            Hide();
            onCancel?.Invoke();
        }

        public bool IsOpen()
        {
            if (m_root != null)
            {
                return m_root.activeSelf;
            }

            return gameObject.activeSelf;
        }
    }
}
