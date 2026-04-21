using UnityEngine;
using UnityEngine.AI;

namespace KuroAka
{
    public class EnemyContext
    {
        public EnemyContext(
            EnemyController controller,
            NavMeshAgent agent,
            Animator animator,
            Damageable damageable,
            Health health,
            EnemyConfig config,
            EnemyRuntimeState runtimeState)
        {
            Controller = controller;
            Agent = agent;
            Animator = animator;
            Damageable = damageable;
            Health = health;
            Config = config;
            Runtime = runtimeState;
        }

        public EnemyController Controller { get; }
        public NavMeshAgent Agent { get; }
        public Animator Animator { get; }
        public Damageable Damageable { get; }
        public Health Health { get; }
        public EnemyConfig Config { get; }
        public EnemyRuntimeState Runtime { get; }
    }
}
