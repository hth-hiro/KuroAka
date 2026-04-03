using System;
using System.Collections.Generic;

namespace KuroAka
{
    public class Observable<T>
    {
        private T m_value;

        public event Action<T, T> OnChanged;

        public T Value
        {
            get => m_value;
            set
            {
                if (EqualityComparer<T>.Default.Equals(m_value, value))
                {
                    return;
                }

                var prev = m_value;
                m_value = value;
                OnChanged?.Invoke(prev, m_value);
            }
        }

        public Observable(T value)
        {
            m_value = value;
        }
    }
}
