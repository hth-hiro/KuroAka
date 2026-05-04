using UnityEngine;
using UnityEngine.UI;
namespace KuroAka
{
    public class MainMenuView : MonoBehaviour
    {
        [SerializeField] private Button m_startButton;
        [SerializeField] private Button m_optionButton;
        [SerializeField] private Button m_creditButton;
        [SerializeField] private Button m_quitButton;
        [SerializeField] private Button m_closeCreditButton;
        public Button StartButton => m_startButton;
        public Button OptionButton => m_optionButton;
        public Button CreditButton => m_creditButton;
        public Button QuitButton => m_quitButton;
        public Button CloseCreditButton => m_closeCreditButton;
    }
}