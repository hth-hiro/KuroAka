using System;
using System.Collections;
using UnityEngine;

namespace KuroAka
{
    public class LobbyNPC : MonoBehaviour, LegacyLobbySceneController.IInteractable
    {
        [SerializeField] private GameObject m_interactionMenu; // 열어줄 UI 창
        [SerializeField] private Vector3 m_moveOffset = new Vector3(-2.0f, 0, 0); // 왼쪽으로 이동
        [SerializeField] private float m_duration = 0.5f;
        [SerializeField] private float m_fadeDuration = 0.2f;
        [SerializeField] private float m_delayTime = 0.3f;

        private Vector3 m_originPosition;
        private CanvasGroup m_interactionMenuCanvasGroup;
        private bool m_isMoving = false;

        public event Action<LobbyNPC> OnClosed;

        private void Awake()
        {
            m_originPosition = transform.position;

            if (m_interactionMenu != null)
            {
                m_interactionMenuCanvasGroup = m_interactionMenu.GetComponent<CanvasGroup>();

                if (m_interactionMenuCanvasGroup == null)
                {
                    m_interactionMenuCanvasGroup = m_interactionMenu.AddComponent<CanvasGroup>();
                }

                SetInteractionMenuAlpha(0f);
                m_interactionMenu.SetActive(false);
            }
        }

        public void OnInteract()
        {
            KuLogger.Log(string.Format(
                "LobbyNPC.OnInteract - Interaction 상태 전환 시도, CurrentState: {0}",
                App.GameStateManager.CurrentState));

            if (m_isMoving)
            {
                return;
            }

            bool didChangeState = App.GameStateManager.TrySetState(GameState.Interaction);
            KuLogger.Log(string.Format(
                "LobbyNPC.OnInteract - TrySetState(GameState.Interaction): {0}, CurrentState: {1}",
                didChangeState,
                App.GameStateManager.CurrentState));

            if (!didChangeState)
            {
                App.GameStateManager.SetInputLock(false);
                return;
            }

            App.GameStateManager.SetInputLock(true);
            StartCoroutine(MoveAndOpenRoutine());
        }

        public void RequestClose()
        {
            BeginReturn(GameState.Lobby, null, true);
        }

        public void RequestEnterStagePreview(Action onReturned)
        {
            BeginReturn(GameState.None, onReturned, false);
        }

        public void OnReInteract()
        {
            if (m_isMoving)
            {
                return;
            }

            if (m_interactionMenu != null && m_interactionMenu.activeSelf && IsAtInteractionPosition())
            {
                return;
            }

            StartCoroutine(ReInteractRoutine());
        }

        public void OnClickCloseButton()
        {
            RequestClose();
        }

        private void BeginReturn(GameState targetState, Action onReturned, bool notifyClosed)
        {
            if (m_isMoving)
            {
                return;
            }

            App.GameStateManager.SetInputLock(true);
            StartCoroutine(ReturnRoutine(targetState, onReturned, notifyClosed));
        }

        private IEnumerator MoveAndOpenRoutine()
        {
            m_isMoving = true;
            Vector3 targetPosition = m_originPosition + m_moveOffset;
            float elapsedTime = 0f;

            while (elapsedTime < m_duration)
            {
                elapsedTime += Time.deltaTime;
                float t = elapsedTime / m_duration;
                transform.position = Vector3.Lerp(m_originPosition, targetPosition, t);
                yield return null;
            }

            transform.position = targetPosition;

            if (m_interactionMenu != null)
            {
                m_interactionMenu.SetActive(true);
                yield return FadeInteractionMenuRoutine(0f, 1f);
            }

            m_isMoving = false;
            App.GameStateManager.SetInputLock(false);
        }

        private IEnumerator ReturnRoutine(GameState targetState, Action onReturned, bool notifyClosed)
        {
            m_isMoving = true;

            if (m_interactionMenu != null)
            {
                yield return FadeInteractionMenuRoutine(1f, 0f);
                m_interactionMenu.SetActive(false);
            }

            float elapsedTime = 0f;
            Vector3 currentPos = transform.position;

            while (elapsedTime < m_duration)
            {
                elapsedTime += Time.deltaTime;
                float t = elapsedTime / m_duration;
                transform.position = Vector3.Lerp(currentPos, m_originPosition, t);
                yield return null;
            }

            transform.position = m_originPosition;

            if (m_delayTime > 0f)
            {
                yield return new WaitForSeconds(m_delayTime);
            }

            m_isMoving = false;

            if (targetState != GameState.None)
            {
                App.GameStateManager.TrySetState(targetState);
            }

            if (notifyClosed)
            {
                OnClosed?.Invoke(this);
            }

            onReturned?.Invoke();
            App.GameStateManager.SetInputLock(false);
        }

        private IEnumerator ReInteractRoutine()
        {
            m_isMoving = true;
            App.GameStateManager.SetInputLock(true);

            Vector3 targetPosition = m_originPosition + m_moveOffset;
            Vector3 currentPos = transform.position;
            float elapsedTime = 0f;

            while (elapsedTime < m_duration)
            {
                elapsedTime += Time.deltaTime;
                float t = elapsedTime / m_duration;
                transform.position = Vector3.Lerp(currentPos, targetPosition, t);
                yield return null;
            }

            transform.position = targetPosition;

            if (m_interactionMenu != null)
            {
                m_interactionMenu.SetActive(true);
                yield return FadeInteractionMenuRoutine(0f, 1f);
            }

            m_isMoving = false;
            App.GameStateManager.SetInputLock(false);
        }

        private IEnumerator FadeInteractionMenuRoutine(float startAlpha, float endAlpha)
        {
            if (m_interactionMenu == null)
            {
                yield break;
            }

            if (m_interactionMenuCanvasGroup == null)
            {
                m_interactionMenuCanvasGroup = m_interactionMenu.GetComponent<CanvasGroup>();

                if (m_interactionMenuCanvasGroup == null)
                {
                    yield break;
                }
            }

            SetInteractionMenuAlpha(startAlpha);

            if (m_fadeDuration <= 0f)
            {
                SetInteractionMenuAlpha(endAlpha);
                yield break;
            }

            float elapsedTime = 0f;

            while (elapsedTime < m_fadeDuration)
            {
                elapsedTime += Time.deltaTime;
                float t = elapsedTime / m_fadeDuration;
                float alpha = Mathf.Lerp(startAlpha, endAlpha, t);
                SetInteractionMenuAlpha(alpha);
                yield return null;
            }

            SetInteractionMenuAlpha(endAlpha);
        }

        private void SetInteractionMenuAlpha(float alpha)
        {
            if (m_interactionMenuCanvasGroup == null)
            {
                return;
            }

            m_interactionMenuCanvasGroup.alpha = alpha;
            m_interactionMenuCanvasGroup.interactable = alpha > 0.99f;
            m_interactionMenuCanvasGroup.blocksRaycasts = alpha > 0.99f;
        }

        private bool IsAtInteractionPosition()
        {
            Vector3 targetPosition = m_originPosition + m_moveOffset;
            return (transform.position - targetPosition).sqrMagnitude <= 0.0001f;
        }
    }
}