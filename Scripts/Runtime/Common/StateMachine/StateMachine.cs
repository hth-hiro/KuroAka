using System;
using System.Collections.Generic;
using UnityEngine;

// 상태 머신 베이스
// 플레이어, 적 등 공용으로 사용
namespace KuroAka
{
    public class StateMachine<TOwner>
    {
        private readonly TOwner m_owner;
        private readonly Dictionary<int, IState<TOwner>> m_states = new();
        private readonly HashSet<int> m_blocked = new();

        private IState<TOwner> m_current;

        public int CurrentId { get; private set; } = -1;
        public int PreviousId { get; private set; } = -1;

        public StateMachine(TOwner owner)
        {
            m_owner = owner;
        }

        // 상태 등록
        public void Register(int id, IState<TOwner> state)
        {
            if (state is HierarchicalState<TOwner> h)
            {
                h.Initialize(m_owner);
            }

            m_states[id] = state;
        }

        // 최초 시작
        public void Start(int initialId)
        {
            ForceTransitionTo(initialId);
        }

        // 상태 업데이트
        public void Update()
        {
            m_current?.OnUpdate(m_owner);
        }

        // 전환
        // CanTransitionTo 통과해야 전환 가능
        public bool TransitionTo(int nextId)
        {
            if (m_blocked.Contains(nextId))
            {
                return false;
            }

            if (!m_states.ContainsKey(nextId))
            {
                Debug.LogWarning($"[StateMachine] 등록되지 않은 상태 ID: {nextId}");
                return false;
            }

            if (m_current != null && !m_current.CanTransitionTo(nextId))
            {
                return false;
            }

            DoTransitionTo(nextId);

            return true;
        }

        // 강제 전환, DEATH, 피격 등
        public bool ForceTransitionTo(int nextId)
        {
            if (!m_states.ContainsKey(nextId))
            {
                Debug.LogWarning($"[StateMachine] 등록되지 않은 상태 ID: {nextId}");
                return false;
            }

            DoTransitionTo(nextId);

            return true;
        }

        // 전환 차단
        public void SetStatesBlock(params int[] ids)
        {
            foreach (var id in ids)
            {
                m_blocked.Add(id);
            }
        }

        public void SetStatesBlock<TEnum>(params TEnum[] ids) where TEnum : unmanaged, Enum
        {
            foreach (var id in ids)
            {
                m_blocked.Add(EnumHelper.ToInt32(id));
            }
        }

        //지정한 상태들의 차단만 해제
        public void UnblockStates(params int[] ids)
        {
            foreach (var id in ids)
            {
                m_blocked.Remove(id);
            }
        }

        public void UnblockStates<TEnum>(params TEnum[] ids) where TEnum : unmanaged, Enum
        {
            foreach (var id in ids)
            {
                m_blocked.Remove(EnumHelper.ToInt32(id));
            }
        }

        // 차단 목록 전체 초기화
        public void ClearBlock()
        {
            m_blocked.Clear();
        }

        // 현재 차단 여부 조회
        public bool IsBlocked(int id)
        {
            return m_blocked.Contains(id);
        }

        // enum 편의 오버로드
        public bool IsBlocked<TEnum>(TEnum id) where TEnum : unmanaged, Enum
        {
            return m_blocked.Contains(EnumHelper.ToInt32(id));
        }

        public void Register<TEnum>(TEnum id, IState<TOwner> state) where TEnum : unmanaged, Enum
        {
            Register(EnumHelper.ToInt32(id), state);
        }

        public void Start<TEnum>(TEnum id) where TEnum : unmanaged, Enum
        {
            Start(EnumHelper.ToInt32(id));
        }

        public bool TransitionTo<TEnum>(TEnum id) where TEnum : unmanaged, Enum
        {
            return TransitionTo(EnumHelper.ToInt32(id));
        }

        public bool ForceTransition<TEnum>(TEnum id) where TEnum : unmanaged, Enum
        {
            return ForceTransitionTo(EnumHelper.ToInt32(id));
        }

        public bool IsIn<TEnum>(TEnum id) where TEnum : unmanaged, Enum
        {
            return CurrentId == EnumHelper.ToInt32(id);
        }

        // 내부 전환용
        private void DoTransitionTo(int nextId)
        {
            m_current?.OnExit(m_owner);
            PreviousId = CurrentId;
            CurrentId = nextId;
            m_current = m_states[nextId];
            m_current.OnEnter(m_owner);
        }
    }
}