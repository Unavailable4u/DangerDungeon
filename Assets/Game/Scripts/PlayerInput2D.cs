using UnityEngine.InputSystem;

// Keyboard and gamepad, read once per frame.
public struct PlayerInput2D
{
    public float Move;
    public bool JumpPressed;
    public bool JumpHeld;
    public bool DashPressed;
    public bool AttackPressed;
    public bool PanelPressed;
    public bool SkipPressed;
    public bool ResetPressed;
    public bool AiTogglePressed;
    public bool BossTestPressed;

    public static PlayerInput2D Read()
    {
        var input = new PlayerInput2D();

        var keys = Keyboard.current;
        if (keys != null)
        {
            if (keys.aKey.isPressed || keys.leftArrowKey.isPressed) input.Move -= 1f;
            if (keys.dKey.isPressed || keys.rightArrowKey.isPressed) input.Move += 1f;

            input.JumpPressed = keys.spaceKey.wasPressedThisFrame || keys.wKey.wasPressedThisFrame
                                || keys.upArrowKey.wasPressedThisFrame;
            input.JumpHeld = keys.spaceKey.isPressed || keys.wKey.isPressed || keys.upArrowKey.isPressed;
            input.DashPressed = keys.leftShiftKey.wasPressedThisFrame || keys.kKey.wasPressedThisFrame;
            input.ResetPressed = keys.rKey.wasPressedThisFrame;
            input.AttackPressed = keys.jKey.wasPressedThisFrame;
            input.AiTogglePressed = keys.f2Key.wasPressedThisFrame;
            input.BossTestPressed = keys.f3Key.wasPressedThisFrame;
            input.PanelPressed = keys.f1Key.wasPressedThisFrame || keys.tabKey.wasPressedThisFrame;
            // Not Space, so that someone mashing jump does not skip the story
            input.SkipPressed = keys.enterKey.wasPressedThisFrame || keys.escapeKey.wasPressedThisFrame;
        }

        var mouse = Mouse.current;
        if (mouse != null) input.AttackPressed |= mouse.leftButton.wasPressedThisFrame;

        var pad = Gamepad.current;
        if (pad != null)
        {
            float stick = pad.leftStick.x.ReadValue();
            if (stick > 0.3f) input.Move = 1f;
            else if (stick < -0.3f) input.Move = -1f;

            input.JumpPressed |= pad.buttonSouth.wasPressedThisFrame;
            input.JumpHeld |= pad.buttonSouth.isPressed;
            input.DashPressed |= pad.buttonEast.wasPressedThisFrame;
            input.SkipPressed |= pad.startButton.wasPressedThisFrame;
            input.AttackPressed |= pad.buttonWest.wasPressedThisFrame;
        }

        return input;
    }
}
