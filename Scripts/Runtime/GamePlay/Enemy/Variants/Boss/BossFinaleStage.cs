using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

namespace KuroAka
{
    public sealed class BossFinaleStage : MonoBehaviour
    {
        [SerializeField] private Transform m_playerAnchor;
        [SerializeField] private Transform m_cameraAnchor;
        [SerializeField] private Transform[] m_cloneSpawnPoints;
        [Tooltip("비우면 StageLightRoot 위치·회전 사용")]
        [SerializeField] private Transform m_bossRevealAnchor;
        [Tooltip("분신 페이즈 동안 보스를 숨길 위치 (비우면 렌더만 끔)")]
        [SerializeField] private Transform m_bossHiddenAnchor;
        [SerializeField] private GameObject m_stageLightRoot;
        [SerializeField] private float m_navMeshSampleDistance = 2f;
        [SerializeField] private UnityEvent m_onLightingEnabled;
        [SerializeField] private UnityEvent m_onLightingDisabled;

        private bool m_isActive;
        private bool m_isLightingEnabled;

        public bool IsActive => m_isActive;

        public bool HasCloneSpawnPoints =>
            m_cloneSpawnPoints != null && m_cloneSpawnPoints.Length > 0;

        public void EnterStage(PlayerController player)
        {
            if (player == null)
            {
                KuLogger.LogWarning("[BossFinaleStage] EnterStage failed: player is null.");
                return;
            }

            if (m_playerAnchor == null)
            {
                KuLogger.LogWarning("[BossFinaleStage] EnterStage failed: player anchor is not assigned.");
                return;
            }

            Quaternion bodyRotation = Quaternion.Euler(0f, m_playerAnchor.eulerAngles.y, 0f);
            float cameraPitch = ResolveCameraPitchDegrees(bodyRotation);
            player.EnterBossFinaleConstraint(m_playerAnchor.position, bodyRotation, cameraPitch);
            DisableLighting();
            m_isActive = true;
        }

        public void EnableLighting()
        {
            if (m_stageLightRoot != null)
            {
                m_stageLightRoot.SetActive(true);
            }

            m_onLightingEnabled?.Invoke();
            m_isLightingEnabled = true;

            PlayerController player = PlayerController.Instance;
            if (player != null)
            {
                player.ReleaseBossFinaleConstraint();
            }
        }

        public void ExitStage()
        {
            DisableLighting();

            PlayerController player = PlayerController.Instance;
            if (player != null)
            {
                player.ReleaseBossFinaleConstraint();
            }

            m_isActive = false;
        }

        public bool TryGetCloneSpawnPoint(int spawnIndex, out Vector3 spawnPosition)
        {
            spawnPosition = Vector3.zero;
            if (!HasCloneSpawnPoints)
            {
                return false;
            }

            int index = spawnIndex % m_cloneSpawnPoints.Length;
            Transform point = m_cloneSpawnPoints[index];
            if (point == null)
            {
                return false;
            }

            if (NavMesh.SamplePosition(
                    point.position,
                    out NavMeshHit hit,
                    Mathf.Max(0.1f, m_navMeshSampleDistance),
                    NavMesh.AllAreas))
            {
                spawnPosition = hit.position;
                return true;
            }

            spawnPosition = point.position;
            return true;
        }

        public bool TryGetBossRevealPose(out Vector3 position, out Quaternion rotation)
        {
            position = Vector3.zero;
            rotation = Quaternion.identity;

            Transform anchor = m_bossRevealAnchor;
            if (anchor == null && m_stageLightRoot != null)
            {
                anchor = m_stageLightRoot.transform;
            }

            if (anchor == null)
            {
                return false;
            }

            position = anchor.position;
            rotation = Quaternion.Euler(0f, anchor.eulerAngles.y, 0f);
            return true;
        }

        public bool TryGetBossHiddenPosition(out Vector3 position)
        {
            position = Vector3.zero;
            if (m_bossHiddenAnchor == null)
            {
                return false;
            }

            position = m_bossHiddenAnchor.position;
            return true;
        }

        private float ResolveCameraPitchDegrees(Quaternion bodyRotation)
        {
            Vector3 lookForward = m_cameraAnchor != null ? m_cameraAnchor.forward : m_playerAnchor.forward;
            if (lookForward.sqrMagnitude <= 0.0001f)
            {
                return 0f;
            }

            lookForward.Normalize();
            Vector3 localForward = Quaternion.Inverse(bodyRotation) * lookForward;
            float horizontal = new Vector2(localForward.x, localForward.z).magnitude;
            if (horizontal <= 0.0001f)
            {
                return 0f;
            }

            return -Mathf.Atan2(localForward.y, horizontal) * Mathf.Rad2Deg;
        }

        private void DisableLighting()
        {
            if (m_stageLightRoot != null)
            {
                m_stageLightRoot.SetActive(false);
            }

            if (m_isLightingEnabled)
            {
                m_onLightingDisabled?.Invoke();
            }

            m_isLightingEnabled = false;
        }
    }
}

