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
            float scale = m_mouseSensitivity * Time.deltaTime;
            float yaw = lookDelta.x * scale;
            m_xRotation -= lookDelta.y * scale;

            m_xRotation = Mathf.Clamp(m_xRotation, -m_clampAngle, m_clampAngle);
            transform.localRotation = Quaternion.Euler(m_xRotation, 0.0f, 0.0f);

            m_playerBody.Rotate(Vector3.up * yaw);
        }
    }
}