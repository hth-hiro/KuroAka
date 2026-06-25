using UnityEngine;

namespace KuroAka
{
    public class StageRankGameplayBinder : MonoBehaviour
    {
        [SerializeField] private RankSystem m_rankSystem;
        [SerializeField] private StageFailPopupUI m_stageFailPopupUi;
        [SerializeField] private GameObject m_playerRoot;
        [SerializeField] private bool m_startTrackingOnStart = true;
        [SerializeField] private bool m_setResultGameState = true;
        [SerializeField] private float m_comboTimeoutSeconds = 3f;

        private readonly RankRecordSaveService m_rankSaveService = new RankRecordSaveService();

        private GameObject m_cachedPlayerRoot;
        private FPSPlayerMovement m_cachedPlayerMovement;
        private UltimateGaugeController m_cachedUltimateGaugeController;
        private bool m_hasFinalizedStage;
        private int m_currentCombo;
        private float m_lastKillTime = float.NegativeInfinity;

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
            ResolvePlayerMovement();
            ResolveUltimateGaugeController();
            StartRankTracking();
            ResetComboTracking();
            m_hasFinalizedStage = false;
            App.GameStateManager?.SetInputLock(false);

            if (m_stageFailPopupUi != null)
            {
                m_stageFailPopupUi.Hide();
            }
        }

        public void CompleteStage()
        {
            FinalizeSuccessStage();
        }

        public void CompleteSceneProgress()
        {
            if (m_hasFinalizedStage)
            {
                return;
            }

            m_rankSystem.EndStage();
            App.StageFlowService?.UpdateAccumulatedRecord(m_rankSystem.CurrentRecord);

            if (m_stageFailPopupUi != null)
            {
                m_stageFailPopupUi.Hide();
            }

            m_hasFinalizedStage = true;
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

            ResetComboTracking();
            m_rankSystem.EndStage();
            App.StageFlowService?.UpdateAccumulatedRecord(m_rankSystem.CurrentRecord);
            RankResult result = m_rankSystem.CreateResult();
            App.SaveDataManager?.ApplyRewards(result.Rewards);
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
            App.StageFlowService?.ClearCurrentFlow();
            m_hasFinalizedStage = true;
        }

        private void FinalizeFailedStage()
        {
            if (m_hasFinalizedStage)
            {
                return;
            }

            ResetComboTracking();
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

            HandleKillRanking();
        }

        private void HandleKillRanking()
        {
            UpdateComboTracking();

            FPSPlayerMovement playerMovement = ResolvePlayerMovement();
            if (playerMovement != null && !playerMovement.IsGrounded)
            {
                RegisterAerialKill();
            }

            UltimateGaugeController ultimateGaugeController = ResolveUltimateGaugeController();
            if (ultimateGaugeController != null && ultimateGaugeController.IsUltimateActive)
            {
                RegisterSkillKill();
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

        private FPSPlayerMovement ResolvePlayerMovement()
        {
            if (m_cachedPlayerMovement != null)
            {
                return m_cachedPlayerMovement;
            }

            GameObject playerRoot = ResolvePlayerRoot();
            if (playerRoot == null)
            {
                return null;
            }

            m_cachedPlayerMovement = playerRoot.GetComponentInChildren<FPSPlayerMovement>();
            return m_cachedPlayerMovement;
        }

        private UltimateGaugeController ResolveUltimateGaugeController()
        {
            if (m_cachedUltimateGaugeController != null)
            {
                return m_cachedUltimateGaugeController;
            }

            GameObject playerRoot = ResolvePlayerRoot();
            if (playerRoot == null)
            {
                return null;
            }

            m_cachedUltimateGaugeController = playerRoot.GetComponentInChildren<UltimateGaugeController>();
            return m_cachedUltimateGaugeController;
        }

        private bool IsSameRoot(GameObject target, GameObject root)
        {
            if (target == null || root == null)
            {
                return false;
            }

            return target.transform.root.gameObject == root;
        }

        private void StartRankTracking()
        {
            m_rankSystem.ResetRecord();
            RankRecord accumulatedRecord = App.StageFlowService != null ? App.StageFlowService.GetAccumulatedRecord() : null;
            m_rankSystem.StartStage(accumulatedRecord);
        }

        private void ResetComboTracking()
        {
            m_currentCombo = 0;
            m_lastKillTime = float.NegativeInfinity;
        }

        private void UpdateComboTracking()
        {
            float now = Time.time;
            float comboTimeoutSeconds = Mathf.Max(0.01f, m_comboTimeoutSeconds);
            if (m_currentCombo > 0 && now - m_lastKillTime <= comboTimeoutSeconds)
            {
                m_currentCombo++;
            }
            else
            {
                m_currentCombo = 1;
            }

            m_lastKillTime = now;
            ReportCombo(m_currentCombo);
        }

        private string GetStageId()
        {
            StageFlowService stageFlowService = App.StageFlowService;
            if (stageFlowService != null && stageFlowService.TryGetActiveStageId(out string stageId))
            {
                return stageId;
            }

            return string.Empty;
        }
    }
}
