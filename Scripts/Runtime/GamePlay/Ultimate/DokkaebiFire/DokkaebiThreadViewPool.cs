using System.Collections.Generic;
using UnityEngine;

namespace KuroAka
{
    public sealed class DokkaebiThreadViewPool : MonoBehaviour
    {
        [SerializeField] private DokkaebiThreadView m_prefab;
        [SerializeField] private int m_prewarmCount = 8;

        private readonly Stack<DokkaebiThreadView> m_inactive = new();
        private readonly List<DokkaebiThreadView> m_active = new();

        private void Awake()
        {
            Prewarm();
        }

        public DokkaebiThreadView Get()
        {
            DokkaebiThreadView view = m_inactive.Count > 0 ? m_inactive.Pop() : Create();
            view.gameObject.SetActive(true);
            view.Clear();
            if (!m_active.Contains(view))
            {
                m_active.Add(view);
            }

            return view;
        }

        public void Release(DokkaebiThreadView view)
        {
            if (view == null)
            {
                return;
            }

            view.Clear();
            view.gameObject.SetActive(false);
            m_active.Remove(view);
            if (!m_inactive.Contains(view))
            {
                m_inactive.Push(view);
            }
        }

        public void ReleaseAll()
        {
            for (int i = m_active.Count - 1; i >= 0; i--)
            {
                Release(m_active[i]);
            }
        }

        private void Prewarm()
        {
            int count = Mathf.Max(0, m_prewarmCount);
            for (int i = 0; i < count; i++)
            {
                DokkaebiThreadView view = Create();
                view.gameObject.SetActive(false);
                m_inactive.Push(view);
            }
        }

        private DokkaebiThreadView Create()
        {
            if (m_prefab == null)
            {
                throw new MissingReferenceException($"{nameof(DokkaebiThreadViewPool)} requires a thread view prefab.");
            }

            DokkaebiThreadView view = Instantiate(m_prefab, transform);
            view.Clear();
            return view;
        }
    }
}
