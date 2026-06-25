using System;
using System.Collections.Generic;
using UnityEngine;

namespace KuroAka
{
    public sealed class StageStateManager : MonoBehaviour
    {
        [SerializeField] private StageRankGameplayBinder m_rankGameplayBinder;
        [SerializeField] private bool m_autoStartOnStart = true;
        [SerializeField] private bool m_clearWhenAllMonstersDefeated = true;
        [SerializeField] private bool m_clearEmptyStageOnStart;
        [SerializeField] private bool m_failOnPlayerDeath = true;

        private readonly HashSet<StageMonsterTracker> m_countedMonsters = new();
        private readonly HashSet<StageMonsterTracker> m_activeMonsters = new();
        private readonly HashSet<StageMonsterTracker> m_defeatedMonsters = new();

        private PlayerController m_playerController;
        private GameObject m_cachedPlayerRoot;
        private bool m_hasFinalizedStage;
        private bool m_hasScannedInitialTrackers;
        private bool m_isPlayerDead;

        public event Action<StageState, StageState> OnStageStateChanged;
        public event Action<int, int, int> OnMonsterCountChanged;
        public event Action OnStageCleared;
        public event Action OnStageFailed;
        public event Action OnPlayerDied;

        public StageState CurrentState { get; private set; }
        public int InitialMonsterCount { get; private set; }
        public int RemainingMonsterCount { get; private set; }
        public int DefeatedMonsterCount { get; private set; }
        public bool IsInProgress => CurrentState == StageState.InProgress;
        public bool IsCleared => CurrentState == StageState.Cleared;
        public bool IsFailed => CurrentState == StageState.Failed;
        public bool IsPlayerDead => m_isPlayerDead;
        public bool IsAllMonstersDefeated => InitialMonsterCount > 0 && RemainingMonsterCount <= 0;

        private void Awake()
        {
            CurrentState = StageState.Ready;
            ResolveRankGameplayBinder();

            if (!StageStateService.Bind(this))
            {
                enabled = false;
            }
        }

        private void OnEnable()
        {
            Damageable.OnDamageApplied += HandleDamageApplied;
        }

        private void Start()
        {
            RegisterActiveTrackersOnce();

            if (m_autoStartOnStart)
            {
                StartStage();
            }
        }

        private void OnDisable()
        {
            Damageable.OnDamageApplied -= HandleDamageApplied;
        }

        private void OnDestroy()
        {
            StageStateService.Unbind(this);
        }

        public void StartStage()
        {
            if (CurrentState != StageState.Ready)
            {
                return;
            }

            RegisterActiveTrackersOnce();
            SetStageState(StageState.InProgress);
            App.GameStateManager?.TrySetState(GameState.Gameplay, this);

            if (InitialMonsterCount == 0)
            {
                if (m_clearEmptyStageOnStart)
                {
                    CompleteStage();
                }

                return;
            }

            TryCompleteIfAllMonstersDefeated();
        }

        public bool RegisterMonster(StageMonsterTracker tracker)
        {
            if (tracker == null || !tracker.CountsForStageClear || m_hasFinalizedStage)
            {
                return false;
            }

            if (CurrentState == StageState.Cleared || CurrentState == StageState.Failed)
            {
                return false;
            }

            m_activeMonsters.Add(tracker);

            if (m_countedMonsters.Contains(tracker))
            {
                return true;
            }

            m_defeatedMonsters.Remove(tracker);
            m_countedMonsters.Add(tracker);
            InitialMonsterCount++;
            RemainingMonsterCount++;
            NotifyMonsterCountChanged();
            return true;
        }

        public void UnregisterMonster(StageMonsterTracker tracker)
        {
            if (tracker == null)
            {
                return;
            }

            m_activeMonsters.Remove(tracker);
        }

        private void RegisterActiveTrackersOnce()
        {
            if (m_hasScannedInitialTrackers)
            {
                return;
            }

            StageMonsterTracker[] trackers = FindObjectsByType<StageMonsterTracker>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);

            for (int i = 0; i < trackers.Length; i++)
            {
                RegisterMonster(trackers[i]);
            }

            m_hasScannedInitialTrackers = true;
        }

        private void HandleDamageApplied(Damageable.DamageAppliedInfo info)
        {
            if (!info.Killed || m_hasFinalizedStage)
            {
                return;
            }

            if (TryHandlePlayerDeath(info))
            {
                return;
            }

            TryHandleMonsterDefeated(info);
        }

        private bool TryHandlePlayerDeath(Damageable.DamageAppliedInfo info)
        {
            if (!m_failOnPlayerDeath || m_isPlayerDead)
            {
                return false;
            }

            GameObject playerRoot = ResolvePlayerRoot();
            if (!IsSameRoot(info.Target, playerRoot))
            {
                return false;
            }

            m_isPlayerDead = true;
            OnPlayerDied?.Invoke();

            if (m_playerController != null)
            {
                m_playerController.OnDead();
            }

            FailStage();
            return true;
        }

        private void TryHandleMonsterDefeated(Damageable.DamageAppliedInfo info)
        {
            if (info.Target == null)
            {
                return;
            }

            StageMonsterTracker tracker = info.Target.GetComponentInParent<StageMonsterTracker>();
            if (tracker != null)
            {
                MarkMonsterDefeated(tracker);
            }

            TryCompleteOnBossDefeated(info.Target);
        }

        public void NotifyBossDefeated(GameObject defeatedTarget)
        {
            if (m_hasFinalizedStage || defeatedTarget == null)
            {
                return;
            }

            BossOrchestrator bossOrchestrator = defeatedTarget.GetComponentInParent<BossOrchestrator>();
            if (bossOrchestrator == null)
            {
                return;
            }

            StageMonsterTracker tracker = defeatedTarget.GetComponentInParent<StageMonsterTracker>();
            if (tracker != null)
            {
                MarkMonsterDefeated(tracker);
            }

            CompleteStage();
        }

        private void TryCompleteOnBossDefeated(GameObject defeatedTarget)
        {
            if (m_hasFinalizedStage || defeatedTarget == null)
            {
                return;
            }

            if (defeatedTarget.GetComponentInParent<BossOrchestrator>() == null)
            {
                return;
            }

            CompleteStage();
        }

        private void MarkMonsterDefeated(StageMonsterTracker tracker)
        {
            if (tracker == null || !m_countedMonsters.Contains(tracker))
            {
                return;
            }

            if (!m_defeatedMonsters.Add(tracker))
            {
                return;
            }

            m_countedMonsters.Remove(tracker);
            m_activeMonsters.Remove(tracker);
            RemainingMonsterCount = Mathf.Max(0, RemainingMonsterCount - 1);
            DefeatedMonsterCount++;
            NotifyMonsterCountChanged();
            TryCompleteIfAllMonstersDefeated();
        }

        private void TryCompleteIfAllMonstersDefeated()
        {
            if (!m_clearWhenAllMonstersDefeated || m_hasFinalizedStage)
            {
                return;
            }

            if (InitialMonsterCount <= 0 || RemainingMonsterCount > 0)
            {
                return;
            }

            CompleteStage();
        }

        public void CompleteStage()
        {
            if (m_hasFinalizedStage)
            {
                return;
            }

            m_hasFinalizedStage = true;
            SetStageState(StageState.Cleared);
            OnStageCleared?.Invoke();

            if (!EnsureRankGameplayBinder())
            {
                return;
            }

            if (TryAdvanceToNextScene())
            {
                return;
            }

            m_rankGameplayBinder.CompleteStage();
        }

        public void FailStage()
        {
            if (m_hasFinalizedStage)
            {
                return;
            }

            m_hasFinalizedStage = true;
            SetStageState(StageState.Failed);
            OnStageFailed?.Invoke();

            if (!EnsureRankGameplayBinder())
            {
                return;
            }

            m_rankGameplayBinder.FailStage();
        }

        private bool EnsureRankGameplayBinder()
        {
            ResolveRankGameplayBinder();

            if (m_rankGameplayBinder != null)
            {
                return true;
            }

            KuLogger.LogError("StageStateManager: StageRankGameplayBinder is missing.");
            return false;
        }

        private void ResolveRankGameplayBinder()
        {
            if (m_rankGameplayBinder != null)
            {
                return;
            }

            m_rankGameplayBinder = FindFirstObjectByType<StageRankGameplayBinder>(FindObjectsInactive.Include);
        }

        private GameObject ResolvePlayerRoot()
        {
            if (m_cachedPlayerRoot != null)
            {
                return m_cachedPlayerRoot;
            }

            m_playerController = PlayerController.Instance;
            if (m_playerController == null)
            {
                m_playerController = FindFirstObjectByType<PlayerController>();
            }

            if (m_playerController == null)
            {
                return null;
            }

            m_cachedPlayerRoot = m_playerController.transform.root.gameObject;
            return m_cachedPlayerRoot;
        }

        private void SetStageState(StageState newState)
        {
            if (CurrentState == newState)
            {
                return;
            }

            StageState previousState = CurrentState;
            CurrentState = newState;
            OnStageStateChanged?.Invoke(previousState, newState);
        }

        private void NotifyMonsterCountChanged()
        {
            OnMonsterCountChanged?.Invoke(InitialMonsterCount, RemainingMonsterCount, DefeatedMonsterCount);
        }

        private bool IsSameRoot(GameObject target, GameObject root)
        {
            if (target == null || root == null)
            {
                return false;
            }

            return target.transform.root.gameObject == root;
        }

        private bool TryAdvanceToNextScene()
        {
            StageFlowService stageFlowService = App.StageFlowService;
            if (stageFlowService == null || !stageFlowService.HasNextSceneForActiveScene())
            {
                return false;
            }

            if (!stageFlowService.CanLoadNextSceneForActiveScene())
            {
                return false;
            }

            m_rankGameplayBinder.CompleteSceneProgress();
            return stageFlowService.TryLoadNextScene();
        }
    }
}
