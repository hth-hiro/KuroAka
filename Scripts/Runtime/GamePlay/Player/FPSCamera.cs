using UnityEditor.Graphs;
using UnityEngine;

namespace KuroAka
{
    public class FPSCamera : MonoBehaviour
    {
        [SerializeField] private float m_mouseSensitivity = 100.0f;
        [SerializeField] private float m_clampAngle = 85.0f;

        private PlayerInputReader m_playerInputReader;
        private Transform m_playerBody;
        private float m_xRotation = 0.0f;

        private void Awake()
        {
            m_playerInputReader = GetComponentInParent<PlayerInputReader>();
            m_playerBody = transform.parent;
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void Update()
        {
            Vector2 lookDelta = m_playerInputReader.ReadLookDelta();

            float finalSensitivity = m_mouseSensitivity;

            // SettingsManager가 존재하고, 데이터가 있을때만 덮어쓰기
            if (SettingsManager.Instance != null && SettingsManager.Instance.Play != null)
            {
                finalSensitivity = SettingsManager.Instance.Play.MouseSensitivity;
            }

            float scale = finalSensitivity * Time.deltaTime;
            float yaw = lookDelta.x * scale;
            m_xRotation -= lookDelta.y * scale;

            m_xRotation = Mathf.Clamp(m_xRotation, -m_clampAngle, m_clampAngle);
            transform.localRotation = Quaternion.Euler(m_xRotation, 0.0f, 0.0f);

            m_playerBody.Rotate(Vector3.up * yaw);
        }
    }
}