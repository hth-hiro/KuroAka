using System;
using System.Collections.Generic;

namespace KuroAka
{
    internal static class DokkaebiSoulAnchorRegistry
    {
        private static readonly List<DokkaebiSoulAnchor> s_anchors = new();

        public static void Register(DokkaebiSoulAnchor anchor)
        {
            if (anchor == null || s_anchors.Contains(anchor))
            {
                return;
            }

            s_anchors.Add(anchor);
        }

        public static void Unregister(DokkaebiSoulAnchor anchor)
        {
            if (anchor == null)
            {
                return;
            }

            s_anchors.Remove(anchor);
        }

        public static void ForEach(Action<DokkaebiSoulAnchor> action)
        {
            if (action == null)
            {
                return;
            }

            for (int i = 0; i < s_anchors.Count; i++)
            {
                DokkaebiSoulAnchor anchor = s_anchors[i];
                if (anchor != null)
                {
                    action(anchor);
                }
            }
        }
    }
}
