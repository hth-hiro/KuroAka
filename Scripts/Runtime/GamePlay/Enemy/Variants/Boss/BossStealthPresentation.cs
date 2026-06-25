using UnityEngine;

namespace KuroAka
{
    public static class BossStealthPresentation
    {
        public static void Apply(
            EnemyController controller,
            GameObject bodyVisualRoot,
            GameObject stealthVisualRoot,
            bool isStealth)
        {
            GameObject body = bodyVisualRoot;
            if (body == null && controller != null)
            {
                Animator animator = controller.GetComponentInChildren<Animator>(true);
                if (animator != null)
                {
                    body = animator.gameObject;
                }
            }

            if (body != null)
            {
                body.SetActive(!isStealth);
            }

            if (stealthVisualRoot != null)
            {
                stealthVisualRoot.SetActive(isStealth);
            }
        }
    }
}
