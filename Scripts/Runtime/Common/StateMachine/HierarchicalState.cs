// 중첩 상태머신 베이스

namespace KuroAka
{
    public abstract class HierarchicalState<TOwner> : IState<TOwner>
    {
        protected StateMachine<TOwner> Inner { get; private set; }

        // 이 상태에 처음 진입할 때 적용할 서브 상태
        protected abstract int InitialSubState { get; }

        // true면 OnEnter 시 이전 서브 상태로 복귀한다.
        // false면 항상 InitialSubState 로 시작.
        protected virtual bool RestoreHistory => false;

        // 서브 상태 등록
        protected abstract void RegisterSubStates(StateMachine<TOwner> inner, TOwner owner);

        // StateMachine.Register() 에서 자동 호출, 외부에서 직접 호출 불필요
        internal void Initialize(TOwner owner)
        {
            Inner = new StateMachine<TOwner>(owner);
            RegisterSubStates(Inner, owner);
        }

        public virtual void OnEnter(TOwner owner)
        {
            int targetId = (RestoreHistory && Inner.CurrentId >= 0)
                ? Inner.CurrentId   // 이전 서브 상태 복귀
                : InitialSubState;  // 항상 초기 상태

            if (Inner.CurrentId < 0)
            {
                // First entry: start once to avoid running sub-state enter during registration.
                Inner.Start(targetId);
                return;
            }

            Inner.ForceTransitionTo(targetId);
        }

        public virtual void OnUpdate(TOwner owner)
        {
            Inner.Update();
        }

        public virtual void OnExit(TOwner owner)
        {

        }

        public abstract bool CanTransitionTo(int nextStateId);

        // 외부에서 서브 상태를 직접 요청할 때 사용
        public bool RequestSubState(int subId)
        {
            return Inner.TransitionTo(subId);
        }

        public bool RequestSubState<TEnum>(TEnum id) where TEnum : unmanaged, System.Enum
        {
            return RequestSubState(EnumHelper.ToInt32(id));
        }
    }
}