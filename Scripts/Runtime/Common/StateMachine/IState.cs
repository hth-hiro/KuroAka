// 상태 인터페이스

namespace KuroAka
{
    public interface IState<TOwner>
    {
        public void OnEnter(TOwner owner);
        public void OnUpdate(TOwner owner);
        public void OnExit(TOwner owner);

        public bool CanTransitionTo(int nextStateId);
    }
}