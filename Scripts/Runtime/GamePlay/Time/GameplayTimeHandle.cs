using System;

namespace KuroAka
{
    public sealed class GameplayTimeHandle : IDisposable
    {
        private readonly GameplayTimeDomain m_domain;
        private readonly IGameplayTimeScaleListener m_listener;
        private bool m_isDisposed;

        internal GameplayTimeHandle(GameplayTimeDomain domain, IGameplayTimeScaleListener listener)
        {
            m_domain = domain;
            m_listener = listener;
        }

        public GameplayTimeDomain Domain => m_domain;
        public float DeltaTime => GameplayTime.GetDeltaTime(m_domain);
        public float Time => GameplayTime.GetTime(m_domain);
        public float Scale => GameplayTime.GetScale(m_domain);
        internal IGameplayTimeScaleListener Listener => m_listener;

        public void Dispose()
        {
            if (m_isDisposed)
            {
                return;
            }

            m_isDisposed = true;
            GameplayTime.Unsubscribe(this);
        }
    }
}
