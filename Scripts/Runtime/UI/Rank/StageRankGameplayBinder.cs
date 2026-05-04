using UnityEngine;
using UnityEngine.SceneManagement;

namespace KuroAka
{
    public class StageRankGameplayBinder : MonoBehaviour
    {
        [SerializeField] private RankSystem m_rankSystem;
        [SerializeField] private StageFailPopupUI m_stageFailPopupUi;
        [SerializeField] private GameObject m_playerRoot;
        [SerializeField] private bool m_startTrackingOnStart = true;
        [SerializeField] private bool m_setResultGameState = true;

        private readonly RankRecordSaveService m_rankSaveService = new RankRecordSaveService();

        private GameObject m_cachedPlayerRoot;
        private bool m_hasFinalizedStage;

        private void Awake()
        {
            if (m_rankSystem == null)
            {
                m_rankSystem = GetComponent<RankSystem>();
            }
        }

        private void OnEnable()
        {
            Damageable.OnDamageApplied += HandleDamageApplied;
        }

        private void Start()
        {
            if (m_startTrackingOnStart)
            {
                StartTracking();
            }
        }

        private void OnDisable()
        {
            Damageable.OnDamageApplied -= HandleDamageApplied;
        }

        public void StartTracking()
        {
            ResolvePlayerRoot();
            m_rankSystem.StartStage();
            m_hasFinalizedStage = false;

            if (m_stageFailPopupUi != null)
            {
                m_stageFailPopupUi.Hide();
            }
        }

        public void CompleteStage()
        {
            FinalizeSuccessStage();
        }

        public void FailStage()
        {
            FinalizeFailedStage();
        }

        public void RegisterSkillKill()
        {
            m_rankSystem.AddSkillKill();
        }

        public void RegisterAerialKill()
        {
            m_rankSystem.AddAerialKill();
        }

        public void ReportCombo(int currentCombo)
        {
            m_rankSystem.UpdateCombo(currentCombo);
        }

        private void FinalizeSuccessStage()
        {
            if (m_hasFinalizedStage)
            {
                return;
            }

            m_rankSystem.EndStage();
            RankResult result = m_rankSystem.CreateResult();
            m_rankSaveService.SaveStageResult(GetStageId(), result);

            if (m_setResultGameState)
            {
                if (App.GameStateManager != null && App.GameStateManager.CurrentState == GameState.Gameplay)
                {
                    App.GameStateManager.TrySetState(GameState.Clear, this);
                }

                App.GameStateManager?.TrySetState(GameState.Result, this);
            }

            if (m_stageFailPopupUi != null)
            {
                m_stageFailPopupUi.Hide();
            }

            m_rankSystem.ShowResult(result);
            m_hasFinalizedStage = true;
        }

        private void FinalizeFailedStage()
        {
            if (m_hasFinalizedStage)
            {
                return;
            }

            m_rankSystem.EndStage();

            if (m_setResultGameState)
            {
                if (App.GameStateManager != null && App.GameStateManager.CurrentState == GameState.Gameplay)
                {
                    App.GameStateManager.TrySetState(GameState.Fail, this);
                }

                App.GameStateManager?.TrySetState(GameState.Result, this);
            }

            m_rankSystem.HideResult();
            ShowFailPopup();
            m_hasFinalizedStage = true;
        }
      
        private void ShowFailPopup()
        {
            if (m_stageFailPopupUi != null)
            {
                m_stageFailPopupUi.Show();
                return;
            }

            KuLogger.LogWarning("StageRankGameplayBinder: StageFailPopupUI is not assigned.");
        }

        private void HandleDamageApplied(Damageable.DamageAppliedInfo info)
        {
            GameObject playerRoot = ResolvePlayerRoot();
            if (playerRoot == null)
            {
                return;
            }

            if (IsSameRoot(info.Target, playerRoot))
            {
                m_rankSystem.AddHit();

                if (info.Killed)
                {
                    m_rankSystem.AddDeath();
                }

                return;
            }

            if (!info.Killed || !IsSameRoot(info.Attacker, playerRoot))
            {
                return;
            }

            if (info.IsHeadshot)
            {
                m_rankSystem.AddHeadshot();
            }
        }

        private GameObject ResolvePlayerRoot()
        {
            if (m_playerRoot != null)
            {
                m_cachedPlayerRoot = m_playerRoot.transform.root.gameObject;
                return m_cachedPlayerRoot;
            }

            if (m_cachedPlayerRoot != null)
            {
                return m_cachedPlayerRoot;
            }

            PlayerController playerController = PlayerController.Instance;
            if (playerController == null)
            {
                playerController = Object.FindFirstObjectByType<PlayerController>();
            }

            if (playerController == null)
            {
                return null;
            }

            m_cachedPlayerRoot = playerController.transform.root.gameObject;
            return m_cachedPlayerRoot;
        }

        private string GetStageId()
        {
            return SceneManager.GetActiveScene().name;
        }

        private bool IsSameRoot(GameObject target, GameObject root)
        {
            if (target == null || root == null)
            {
                return false;
            }

            return target.transform.root.gameObject == root;
        }
    }
}