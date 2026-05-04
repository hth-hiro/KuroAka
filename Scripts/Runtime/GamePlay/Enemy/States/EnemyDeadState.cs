namespace KuroAka
{
    public class EnemyDeadState : IState<EnemyContext>
    {
        public void OnEnter(EnemyContext owner)
        {
            owner.Controller.OnStateEnter(EnemyStateId.Dead);
        }

        public void OnUpdate(EnemyContext owner)
        {
            owner.Controller.TryReturnToPoolIfReady();
        }

        public void OnExit(EnemyContext owner)
        {
        }

        public bool CanTransitionTo(int nextStateId)
        {
            return false;
        }
    }
}
