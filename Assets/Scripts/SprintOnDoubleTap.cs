using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-200)]
public class SprintOnDoubleTap : MonoBehaviour
{
    public float doubleTapWindow = 0.35f;
    public float stopSprintAfterNoMoveSeconds = 0.15f;

    [Tooltip("If true: must double-tap the same direction (Up+Up, Left+Left). If false: any move key twice triggers sprint.")]
    public bool requireSameDirection = true;

    public bool debugLog = false;

    private StarterAssets.StarterAssetsInputs inputs;

    private bool doubleTapSprint;
    private float lastMoveTime;

    private float lastAnyTapTime;
    private readonly float[] lastDirTapTime = new float[4];
    private readonly bool[] prevDirDown = new bool[4];

    private void Awake()
    {
        inputs = GetComponent<StarterAssets.StarterAssetsInputs>();
        if (inputs == null) inputs = GetComponentInParent<StarterAssets.StarterAssetsInputs>();
    }

    private void Update()
    {
        if (inputs == null) return;
        if (Keyboard.current == null) return;

        bool upDown = Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed;
        bool rightDown = Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed;
        bool downDown = Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed;
        bool leftDown = Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed;

        CheckDir(0, upDown);
        CheckDir(1, rightDown);
        CheckDir(2, downDown);
        CheckDir(3, leftDown);

        bool moving = inputs.move.sqrMagnitude > 0.01f;
        if (moving) lastMoveTime = Time.unscaledTime;

        if (doubleTapSprint && !moving && Time.unscaledTime - lastMoveTime > stopSprintAfterNoMoveSeconds)
            doubleTapSprint = false;

        bool shiftHeld = Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed;

        if (doubleTapSprint && moving) inputs.sprint = true;
        else if (!shiftHeld) inputs.sprint = false;
    }

    private void CheckDir(int dir, bool isDown)
    {
        bool downEdge = isDown && !prevDirDown[dir];
        prevDirDown[dir] = isDown;

        if (!downEdge) return;

        float now = Time.unscaledTime;

        bool isDoubleTap =
            requireSameDirection
                ? (now - lastDirTapTime[dir] <= doubleTapWindow)
                : (now - lastAnyTapTime <= doubleTapWindow);

        if (isDoubleTap)
        {
            doubleTapSprint = true;
            if (debugLog) Debug.Log($"DoubleTap sprint ON (dir {dir})");
        }

        lastAnyTapTime = now;
        lastDirTapTime[dir] = now;
    }
}
