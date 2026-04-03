using UnityEngine;

namespace KuroAka
{
    public class NewMonoBehaviourScript_Sample : MonoBehaviour
    {
        public ObservableTest ObservableTest;

        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {
            KuLogger.Log("로그");
            KuLogger.LogWarning("로그 경고");
            KuLogger.LogError("로그 에러");

            ObservableTest.Hp.OnChanged += OnHpChange;
        }

        // Update is called once per frame
        void Update()
        {
            
        }

        void OnHpChange(int prev, int value)
        {
            KuLogger.Log("체력 변경됨!");
            KuLogger.Log($"이전 체력: {prev}, 현재 체력: {value}");
        }

        private void OnDestroy()
        {
            ObservableTest.Hp.OnChanged -= OnHpChange;
        }
    }
}
