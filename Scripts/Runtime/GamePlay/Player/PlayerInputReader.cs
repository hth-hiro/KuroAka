using UnityEngine;

using UnityEngine.InputSystem;



namespace KuroAka

{

    public class PlayerInputReader : MonoBehaviour

    {

        [SerializeField] private string m_moveActionName = "Move";

        [SerializeField] private string m_jumpActionName = "Jump";

        [SerializeField] private string m_ropeActionName = "Rope";

        [SerializeField] private string m_executionActionName = "Execution";

        [SerializeField] private string m_ultimateActionName = "Ultimate";

        [SerializeField] private string m_rangedAttackActionName = "RangedAttack";

        [SerializeField] private string m_meleeAttackActionName = "MeleeAttack";

        [SerializeField] private string m_reloadActionName = "Reload";

        [SerializeField] private string m_lookActionName = "Look";

        [SerializeField] private string m_ultHoldActionName = "UltHold";

        [SerializeField] private string m_slot1ActionName = "Slot1";

        [SerializeField] private string m_slot2ActionName = "Slot2";

        [SerializeField] private string m_slot3ActionName = "Slot3";



        private InputBindingManager m_inputBindingManager;



        private InputAction m_moveAction;

        private InputAction m_jumpAction;

        private InputAction m_ropeAction;

        private InputAction m_executionAction;

        private InputAction m_ultimateAction;

        private InputAction m_rangedAttackAction;

        private InputAction m_meleeAttackAction;

        private InputAction m_reloadAction;

        private InputAction m_lookAction;

        private InputAction m_ultHoldAction;

        private InputAction m_slot1Action;

        private InputAction m_slot2Action;

        private InputAction m_slot3Action;



        public Vector2 MoveInput { get; private set; }

        public bool JumpHeld { get; private set; }

        public bool JumpPressed { get; private set; }

        public bool RopePressed { get; private set; }

        public bool ExecutionPressed { get; private set; }

        public bool UltimatePressed { get; private set; }

        public bool RangedAttackPressed { get; private set; }

        public bool RangedAttackHeld { get; private set; }

        public bool MeleeAttackPressed { get; private set; }

        public bool ReloadPressed { get; private set; }

        public bool UltHoldHeld { get; private set; }

        public bool Slot1Pressed { get; private set; }

        public bool Slot2Pressed { get; private set; }

        public bool Slot3Pressed { get; private set; }



        private void Awake()

        {

            m_inputBindingManager = App.InputBindingManager;

        }



        private void Start()

        {

            m_moveAction = m_inputBindingManager.GetGameplayAction(m_moveActionName);

            m_jumpAction = m_inputBindingManager.GetGameplayAction(m_jumpActionName);

            m_ropeAction = m_inputBindingManager.GetGameplayAction(m_ropeActionName);

            m_executionAction = m_inputBindingManager.GetGameplayAction(m_executionActionName);

            m_ultimateAction = m_inputBindingManager.GetGameplayAction(m_ultimateActionName);

            m_rangedAttackAction = m_inputBindingManager.GetGameplayAction(m_rangedAttackActionName);

            m_meleeAttackAction = m_inputBindingManager.GetGameplayAction(m_meleeAttackActionName);

            m_reloadAction = m_inputBindingManager.GetGameplayAction(m_reloadActionName);

            m_lookAction = m_inputBindingManager.GetGameplayAction(m_lookActionName);

            m_ultHoldAction = m_inputBindingManager.GetGameplayAction(m_ultHoldActionName);

            m_slot1Action = m_inputBindingManager.GetGameplayAction(m_slot1ActionName);

            m_slot2Action = m_inputBindingManager.GetGameplayAction(m_slot2ActionName);

            m_slot3Action = m_inputBindingManager.GetGameplayAction(m_slot3ActionName);



            m_moveAction.performed += OnMovePerformed;

            m_moveAction.canceled += OnMoveCanceled;

            m_jumpAction.started += OnJumpStarted;

            m_jumpAction.canceled += OnJumpCanceled;

            m_ropeAction.performed += OnRopePerformed;

            m_executionAction.performed += OnExecutionPerformed;

            m_ultimateAction.performed += OnUltimatePerformed;

            m_rangedAttackAction.started += OnRangedAttackStarted;

            m_rangedAttackAction.canceled += OnRangedAttackCanceled;

            m_rangedAttackAction.performed += OnRangedAttackPerformed;

            m_meleeAttackAction.performed += OnMeleeAttackPerformed;

            m_reloadAction.performed += OnReloadPerformed;

            m_ultHoldAction.started += OnUltHoldStarted;

            m_ultHoldAction.canceled += OnUltHoldCanceled;

            m_slot1Action.performed += OnSlot1Performed;

            m_slot2Action.performed += OnSlot2Performed;

            m_slot3Action.performed += OnSlot3Performed;



            UltHoldHeld = m_ultHoldAction.IsPressed();

        }



        private void OnDisable()

        {

            m_moveAction.performed -= OnMovePerformed;

            m_moveAction.canceled -= OnMoveCanceled;

            m_jumpAction.started -= OnJumpStarted;

            m_jumpAction.canceled -= OnJumpCanceled;

            m_ropeAction.performed -= OnRopePerformed;

            m_executionAction.performed -= OnExecutionPerformed;

            m_ultimateAction.performed -= OnUltimatePerformed;

            m_rangedAttackAction.started -= OnRangedAttackStarted;

            m_rangedAttackAction.canceled -= OnRangedAttackCanceled;

            m_rangedAttackAction.performed -= OnRangedAttackPerformed;

            m_meleeAttackAction.performed -= OnMeleeAttackPerformed;

            m_reloadAction.performed -= OnReloadPerformed;

            m_ultHoldAction.started -= OnUltHoldStarted;

            m_ultHoldAction.canceled -= OnUltHoldCanceled;

            m_slot1Action.performed -= OnSlot1Performed;

            m_slot2Action.performed -= OnSlot2Performed;

            m_slot3Action.performed -= OnSlot3Performed;

        }



        public void ConsumeOneFrameInputs()

        {

            JumpPressed = false;

            RopePressed = false;

            ExecutionPressed = false;

            UltimatePressed = false;

            RangedAttackPressed = false;

            MeleeAttackPressed = false;

            ReloadPressed = false;

            Slot1Pressed = false;

            Slot2Pressed = false;

            Slot3Pressed = false;

        }



        public Vector2 ReadLookDelta()

        {

            return m_lookAction.ReadValue<Vector2>();

        }



        private void OnMovePerformed(InputAction.CallbackContext ctx)

        {

            MoveInput = ctx.ReadValue<Vector2>();

        }



        private void OnMoveCanceled(InputAction.CallbackContext ctx)

        {

            MoveInput = Vector2.zero;

        }



        private void OnJumpStarted(InputAction.CallbackContext ctx)

        {

            JumpHeld = true;

            JumpPressed = true;

        }



        private void OnJumpCanceled(InputAction.CallbackContext ctx)

        {

            JumpHeld = false;

        }



        private void OnRopePerformed(InputAction.CallbackContext ctx)

        {

            RopePressed = true;

        }



        private void OnExecutionPerformed(InputAction.CallbackContext ctx)

        {

            ExecutionPressed = true;

        }



        private void OnUltimatePerformed(InputAction.CallbackContext ctx)

        {

            UltimatePressed = true;

        }



        private void OnRangedAttackStarted(InputAction.CallbackContext ctx)

        {

            RangedAttackHeld = true;

            RangedAttackPressed = true;

        }



        private void OnRangedAttackCanceled(InputAction.CallbackContext ctx)

        {

            RangedAttackHeld = false;

        }



        private void OnRangedAttackPerformed(InputAction.CallbackContext ctx)

        {

            RangedAttackPressed = true;

        }



        private void OnMeleeAttackPerformed(InputAction.CallbackContext ctx)

        {

            MeleeAttackPressed = true;

        }



        private void OnReloadPerformed(InputAction.CallbackContext ctx)

        {

            ReloadPressed = true;

        }



        private void OnUltHoldStarted(InputAction.CallbackContext ctx)

        {

            UltHoldHeld = true;

        }



        private void OnUltHoldCanceled(InputAction.CallbackContext ctx)

        {

            UltHoldHeld = false;

        }



        private void OnSlot1Performed(InputAction.CallbackContext ctx)

        {

            Slot1Pressed = true;

        }



        private void OnSlot2Performed(InputAction.CallbackContext ctx)

        {

            Slot2Pressed = true;

        }



        private void OnSlot3Performed(InputAction.CallbackContext ctx)

        {

            Slot3Pressed = true;

        }

    }

}

