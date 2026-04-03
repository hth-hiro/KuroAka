using UnityEngine;
using UnityEditor;

namespace KuroAka.Editor
{
    public class MyCustomWindow_EditorSample : EditorWindow
    {
        string myString = "Hello World";
        bool groupEnabled;
        float myFloat = 1.23f;

        // 상단 메뉴 [Window > My Custom Window] 생성
        [MenuItem("Window/My Custom Window")]
        public static void ShowWindow()
        {
            // 윈도우 인스턴스 생성 및 표시
            GetWindow<MyCustomWindow_EditorSample>("Custom Tool");
        }

        private void OnGUI()
        {
            GUILayout.Label("기본 설정", EditorStyles.boldLabel);

            myString = EditorGUILayout.TextField("이름", myString);

            groupEnabled = EditorGUILayout.BeginToggleGroup("추가 옵션", groupEnabled);
            myFloat = EditorGUILayout.Slider("강도", myFloat, 0, 10);
            EditorGUILayout.EndToggleGroup();

            if (GUILayout.Button("설정 적용"))
            {
                Debug.Log($"적용된 이름: {myString}, 강도: {myFloat}");
            }
        }
    }
}
