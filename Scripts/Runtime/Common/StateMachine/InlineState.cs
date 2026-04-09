using System;

// 별도 클래스 파일이 필요 없는 단순 상태용 헬퍼.
// Idle, Walk, Death 처럼 OnEnter 한 줄로 끝나는 상태에 사용.
//
// 사용 예:
//   sm.Register(AnimatorStateId.Idle, new InlineState<PlayerContext>(
//       onEnter: ctx => ctx.Animator.SetInteger("State", (int)AnimatorStateId.Idle)
//   ));

namespace KuroAka
{
    public class InlineState<TOwner> : IState<TOwner>
    {
        private readonly Action<TOwner> m_onEnter;
        private readonly Action<TOwner> m_onUpdate;
        private readonly Action<TOwner> m_onExit;
        private readonly Func<int, bool> m_canTransition;

        public InlineState(
            Action<TOwner> onEnter = null,
            Action<TOwner> onUpdate = null,
            Action<TOwner> onExit = null,
            Func<int, bool> canTransition = null)
        {
            m_onEnter = onEnter;
            m_onUpdate = onUpdate;
            m_onExit = onExit;
            m_canTransition = canTransition;
        }

        public void OnEnter(TOwner owner)
        {
            m_onEnter?.Invoke(owner);
        }

        public void OnUpdate(TOwner owner)
        {
            m_onUpdate?.Invoke(owner);
        }

        public void OnExit(TOwner owner)
        {
            m_onExit?.Invoke(owner);
        }

        // CanTransitionTo 미지정 시 항상 허용
        public bool CanTransitionTo(int nextStateId)
        {
            return m_canTransition?.Invoke(nextStateId) ?? true;
        }
    }
}