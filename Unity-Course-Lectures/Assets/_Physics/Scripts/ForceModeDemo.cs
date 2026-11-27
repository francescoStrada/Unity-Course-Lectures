using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Scene 07: the same number is passed to AddForce for a light and a heavy crate on ice, with the
/// force mode chosen by the keys 1 to 4. Force and Acceleration are applied on every FixedUpdate
/// for a second; Impulse and VelocityChange are applied once. R resets.
/// </summary>
public class ForceModeDemo : MonoBehaviour
{
    [SerializeField] private Rigidbody _lightCrate;
    [SerializeField] private Rigidbody _heavyCrate;
    [Tooltip("The number passed to AddForce, for both crates.")]
    [SerializeField] private float _amount = 2f;
    [Tooltip("How long Force and Acceleration are applied, in seconds.")]
    [SerializeField] private float _pushDuration = 1f;

    private static readonly ForceMode[] Modes =
    {
        ForceMode.Force, ForceMode.Acceleration, ForceMode.Impulse, ForceMode.VelocityChange
    };

    private InputAction _modeAction;
    private InputAction _pushAction;
    private InputAction _resetAction;
    private PoseSnapshot _snapshot;
    private int _modeIndex;
    private int _stepsLeft;
    private bool _kickPending;
    private GUIStyle _style;
    private GUIStyle _centeredStyle;

    private bool IsContinuous => Modes[_modeIndex] == ForceMode.Force || Modes[_modeIndex] == ForceMode.Acceleration;

    private void Awake()
    {
        // One action per mode key; the digit row and the numeric keypad both work.
        _modeAction = new InputAction("Mode", InputActionType.Button);
        for (int i = 1; i <= 4; i++)
        {
            _modeAction.AddBinding("<Keyboard>/" + i);
            _modeAction.AddBinding("<Keyboard>/numpad" + i);
        }
        _pushAction = new InputAction("Push", InputActionType.Button, "<Keyboard>/space");
        _resetAction = new InputAction("Reset", InputActionType.Button, "<Keyboard>/r");

        _snapshot = new PoseSnapshot(new[] { _lightCrate, _heavyCrate });
    }

    private void OnEnable()
    {
        _modeAction.Enable();
        _pushAction.Enable();
        _resetAction.Enable();
    }

    private void OnDisable()
    {
        _modeAction.Disable();
        _pushAction.Disable();
        _resetAction.Disable();
    }

    private void OnDestroy()
    {
        _modeAction.Dispose();
        _pushAction.Dispose();
        _resetAction.Dispose();
    }

    // Input is read in Update (a key press lasts one frame) ...
    private void Update()
    {
        if (_modeAction.WasPressedThisFrame())
        {
            string key = _modeAction.activeControl.name;           // "1" ... "4" or "numpad1" ... "numpad4"
            _modeIndex = Mathf.Clamp(key[key.Length - 1] - '1', 0, Modes.Length - 1);
        }

        if (_pushAction.WasPressedThisFrame() && _stepsLeft == 0 && !_kickPending)
        {
            if (IsContinuous)
            {
                _stepsLeft = Mathf.RoundToInt(_pushDuration / Time.fixedDeltaTime);
            }
            else
            {
                _kickPending = true;
            }
        }

        if (_resetAction.WasPressedThisFrame())
        {
            _stepsLeft = 0;
            _kickPending = false;
            _snapshot.Restore();
        }
    }

    // ... and the forces are applied in FixedUpdate, once per physics step.
    private void FixedUpdate()
    {
        if (_stepsLeft > 0 || _kickPending)
        {
            ApplyPush(_lightCrate);
            ApplyPush(_heavyCrate);
            _stepsLeft = Mathf.Max(0, _stepsLeft - 1);
            _kickPending = false;
        }
    }

    private void ApplyPush(Rigidbody crate)
    {
        crate.AddForce(Vector3.right * _amount, Modes[_modeIndex]);
    }

    // ---- teaching overlay (IMGUI), so the scene needs no Canvas and no TextMeshPro ------------

    private string Unit()
    {
        switch (Modes[_modeIndex])
        {
            case ForceMode.Force: return "N";
            case ForceMode.Acceleration: return "m/s²";
            case ForceMode.Impulse: return "N·s";
            default: return "m/s";
        }
    }

    // What the engine really pushes with: Acceleration and VelocityChange ignore the mass,
    // so the engine multiplies by it (a bigger force or impulse for the heavy crate).
    private string EngineSide(Rigidbody crate)
    {
        bool ignoresMass = Modes[_modeIndex] == ForceMode.Acceleration || Modes[_modeIndex] == ForceMode.VelocityChange;
        float value = ignoresMass ? _amount * crate.mass : _amount;
        string unit = IsContinuous ? "N" : "N·s";
        return value.ToString("0.0") + " " + unit;
    }

    private string CrateLine(string name, Rigidbody crate)
    {
        return string.Format("{0}: mass {1:0.0} kg   speed {2:0.00} m/s   pushed with {3}",
            name, crate.mass, crate.linearVelocity.x, EngineSide(crate));
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;

        int size = Mathf.Max(12, Screen.height / 34);
        if (_style == null || _style.fontSize != size)
        {
            _style = new GUIStyle(GUI.skin.label) { fontSize = size, alignment = TextAnchor.UpperLeft };
            _style.normal.textColor = Color.white;
            _centeredStyle = new GUIStyle(_style) { alignment = TextAnchor.MiddleCenter };
        }

        string duration = IsContinuous ? "every FixedUpdate for " + _pushDuration.ToString("0.#") + " s" : "once";
        string text =
            "Mode " + (_modeIndex + 1) + ":  AddForce(" + _amount.ToString("0.#") + ", ForceMode." + Modes[_modeIndex] + ")   in " + Unit() + ", " + duration + "\n"
            + CrateLine("Light crate", _lightCrate) + "\n"
            + CrateLine("Heavy crate", _heavyCrate);

        GUI.Box(new Rect(size * 0.5f, size * 0.5f, size * 40f, size * 5f), GUIContent.none);
        GUI.Label(new Rect(size, size * 0.8f, size * 39f, size * 4.5f), text, _style);

        Rect hint = new Rect(0f, Screen.height - size * 2.2f, Screen.width, size * 1.6f);
        GUI.Box(hint, GUIContent.none);
        GUI.Label(hint, "1 Force   2 Acceleration   3 Impulse   4 VelocityChange        Space: push        R: reset", _centeredStyle);
    }
}
