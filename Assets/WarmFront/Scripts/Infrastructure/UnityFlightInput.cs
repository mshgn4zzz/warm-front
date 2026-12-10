using System;
using UnityEngine;
using UnityEngine.InputSystem;
using WarmFront.Domain;

namespace WarmFront.Infrastructure
{
    public class UnityFlightInput : IDisposable
    {
        private readonly InputActionMap _actions;
        private readonly InputAction _steer;
        private readonly InputAction _fold;
        private readonly InputAction _accept;
        private readonly InputAction _pause;
        private readonly InputAction _retry;

        public UnityFlightInput()
        {
            _actions = new InputActionMap("Flight");
            _steer = _actions.AddAction("Steer", InputActionType.Value);
            _steer.AddCompositeBinding("2DVector(mode=1)")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            _steer.AddCompositeBinding("2DVector(mode=1)")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            _steer.AddBinding("<Gamepad>/leftStick");
            _fold = AddButton("Fold", "<Keyboard>/space", "<Gamepad>/rightTrigger");
            _accept = AddButton("Accept", "<Keyboard>/enter", "<Gamepad>/buttonSouth");
            _accept.AddBinding("<Keyboard>/numpadEnter");
            _pause = AddButton("Pause", "<Keyboard>/escape", "<Gamepad>/start");
            _retry = AddButton("Retry", "<Keyboard>/r", "<Gamepad>/buttonEast");
            _actions.Enable();
        }

        public bool IsAcceptPressed => _accept.WasPressedThisFrame();
        public bool IsPausePressed => _pause.WasPressedThisFrame();
        public bool IsRetryPressed => _retry.WasPressedThisFrame();

        public void Dispose()
        {
            _actions.Disable();
            _actions.Dispose();
        }

        public FlightControl ReadFlight()
        {
            Vector2 steer = _steer.ReadValue<Vector2>();
            return new FlightControl(steer.x, steer.y, _fold.IsPressed());
        }

        public int ReadCourse()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return -1;
            }

            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame)
            {
                return 0;
            }

            if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame)
            {
                return 1;
            }

            if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame)
            {
                return 2;
            }

            return -1;
        }

        private InputAction AddButton(string name, string keyboard, string gamepad)
        {
            InputAction action = _actions.AddAction(name, InputActionType.Button);
            action.AddBinding(keyboard);
            action.AddBinding(gamepad);
            return action;
        }
    }
}
