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

        private bool m_isLookLocked;



        public bool IsLookLocked => m_isLookLocked;



        private void Awake()

        {

            m_playerInputReader = GetComponentInParent<PlayerInputReader>();

            m_playerBody = transform.parent;

        }



        private void Update()

        {

            if (m_isLookLocked)

            {

                return;

            }



            Vector2 lookDelta = m_playerInputReader.ReadLookDelta();



            float finalSensitivity = m_mouseSensitivity;



            // If SettingsManager has runtime values, override local sensitivity.

            if (App.SettingsManager != null && App.SettingsManager.Play != null)

            {

                finalSensitivity = App.SettingsManager.Play.MouseSensitivity;

            }



            float scale = finalSensitivity * 0.01f;

            float yaw = lookDelta.x * scale;

            m_xRotation -= lookDelta.y * scale;



            m_xRotation = Mathf.Clamp(m_xRotation, -m_clampAngle, m_clampAngle);

            transform.localRotation = Quaternion.Euler(m_xRotation, 0.0f, 0.0f);



            m_playerBody.Rotate(Vector3.up * yaw);

        }



        public float GetPitchDegrees()

        {

            return m_xRotation;

        }



        public void SetLookLocked(bool isLocked)

        {

            m_isLookLocked = isLocked;

        }



        public void ApplyPitchDegrees(float pitchDegrees)

        {

            m_xRotation = Mathf.Clamp(pitchDegrees, -m_clampAngle, m_clampAngle);

            transform.localRotation = Quaternion.Euler(m_xRotation, 0.0f, 0.0f);

        }

    }

}


