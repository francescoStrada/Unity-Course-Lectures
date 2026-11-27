using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Scene 08: three lanes, one capsule each, moved in three different ways towards the same obstacles.
/// Space runs, F toggles the fast speed, C toggles Continuous Speculative on the capsules,
/// the keys 1 to 4 take an obstacle (in all three lanes) out of the way and put it back, R resets.
/// </summary>
public class MovingBodiesDemo : MonoBehaviour
{
    /// <summary>One kind of obstacle: its copy in every lane is switched on and off together.</summary>
    [System.Serializable]
    private class ObstacleKind
    {
        [SerializeField] private string _name;
        [SerializeField] private GameObject[] _copies;
        private bool _on = true;

        public string Name => _name;
        public bool On => _on;

        public void Toggle()
        {
            _on = !_on;
            Apply();
        }

        public void Apply()
        {
            foreach (GameObject copy in _copies) copy.SetActive(_on);
        }
    }

    [SerializeField] private Camera _camera;
    [SerializeField] private CapsuleMover[] _capsules;
    [SerializeField] private ObstacleKind[] _obstacles;
    [SerializeField] private Rigidbody[] _resetBodies;
    [SerializeField] private float _walkSpeed = 5f;
    [SerializeField] private float _fastSpeed = 30f;

    private InputAction _runAction;
    private InputAction _fastAction;
    private InputAction _continuousAction;
    private InputAction _obstacleAction;
    private InputAction _resetAction;
    private PoseSnapshot _snapshot;
    private bool _fast;
    private bool _continuous;
    private bool _started;
    private GUIStyle _style;
    private GUIStyle _centeredStyle;

    private static readonly string[] LaneTitles =
    {
        "Lane 1: kinematic, MovePosition",
        "Lane 2: dynamic, MovePosition",
        "Lane 3: dynamic, linearVelocity"
    };

    private static readonly string[] LaneNotes =
    {
        "Nothing stops it: contacts do not move a kinematic body.",
        "The move overrides the contact response every step.",
        "The engine resolves the contacts; Continuous covers speed."
    };

    private float Speed => _fast ? _fastSpeed : _walkSpeed;

    private void Awake()
    {
        _runAction = new InputAction("Run", InputActionType.Button, "<Keyboard>/space");
        _fastAction = new InputAction("Fast", InputActionType.Button, "<Keyboard>/f");
        _continuousAction = new InputAction("Continuous", InputActionType.Button, "<Keyboard>/c");
        _resetAction = new InputAction("Reset", InputActionType.Button, "<Keyboard>/r");

        // One action for the obstacle keys: the digit row and the numeric keypad both work.
        _obstacleAction = new InputAction("Obstacle", InputActionType.Button);
        for (int i = 1; i <= _obstacles.Length; i++)
        {
            _obstacleAction.AddBinding("<Keyboard>/" + i);
            _obstacleAction.AddBinding("<Keyboard>/numpad" + i);
        }

        _snapshot = new PoseSnapshot(_resetBodies);
    }

    private void OnEnable()
    {
        _runAction.Enable();
        _fastAction.Enable();
        _continuousAction.Enable();
        _obstacleAction.Enable();
        _resetAction.Enable();
    }

    private void OnDisable()
    {
        _runAction.Disable();
        _fastAction.Disable();
        _continuousAction.Disable();
        _obstacleAction.Disable();
        _resetAction.Disable();
    }

    private void OnDestroy()
    {
        _runAction.Dispose();
        _fastAction.Dispose();
        _continuousAction.Dispose();
        _obstacleAction.Dispose();
        _resetAction.Dispose();
    }

    // Input is read in Update; the capsules move in their own FixedUpdate.
    private void Update()
    {
        if (_fastAction.WasPressedThisFrame())
        {
            _fast = !_fast;
            foreach (CapsuleMover capsule in _capsules) capsule.SetSpeed(Speed);
        }

        if (_continuousAction.WasPressedThisFrame())
        {
            _continuous = !_continuous;
            foreach (CapsuleMover capsule in _capsules) capsule.SetContinuous(_continuous);
        }

        if (_obstacleAction.WasPressedThisFrame())
        {
            string key = _obstacleAction.activeControl.name;       // "1" ... "4" or "numpad1" ... "numpad4"
            int index = key[key.Length - 1] - '1';
            if (index >= 0 && index < _obstacles.Length) _obstacles[index].Toggle();
        }

        if (_runAction.WasPressedThisFrame())
        {
            _started = true;
            foreach (CapsuleMover capsule in _capsules) capsule.Run(Speed);
        }

        if (_resetAction.WasPressedThisFrame())
        {
            _started = false;
            foreach (CapsuleMover capsule in _capsules) capsule.Halt();

            // Every body is switched on first, so that a block that was taken out is put back in its place too;
            // then the obstacles the user took out are switched off again.
            foreach (Rigidbody body in _resetBodies) body.gameObject.SetActive(true);
            _snapshot.Restore();
            foreach (ObstacleKind obstacle in _obstacles) obstacle.Apply();
        }
    }

    // ---- teaching overlay (IMGUI), so the scene needs no Canvas and no TextMeshPro --------------

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || _camera == null) return;

        int size = Mathf.Max(12, Screen.height / 44);
        if (_style == null || _style.fontSize != size)
        {
            _style = new GUIStyle(GUI.skin.label) { fontSize = size, alignment = TextAnchor.UpperLeft, clipping = TextClipping.Overflow };
            _style.normal.textColor = Color.white;
            _centeredStyle = new GUIStyle(_style) { alignment = TextAnchor.MiddleCenter };
        }

        for (int i = 0; i < _capsules.Length && i < LaneTitles.Length; i++)
        {
            Vector3 anchor = _camera.WorldToScreenPoint(new Vector3(-1.2f, 0f, _capsules[i].transform.position.z + 3f));
            if (anchor.z <= 0f) continue;

            string text = LaneTitles[i] + "     x = " + _capsules[i].X.ToString("0.00") + " m\n" + LaneNotes[i];
            Rect rect = new Rect(anchor.x, Screen.height - anchor.y, size * 27f, size * 2.6f);
            GUI.Box(rect, GUIContent.none);
            GUI.Label(new Rect(rect.x + size * 0.4f, rect.y + size * 0.1f, rect.width, rect.height), text, _style);
        }

        string obstacles = "";
        for (int i = 0; i < _obstacles.Length; i++)
        {
            obstacles += "[" + (i + 1) + "] " + _obstacles[i].Name + " " + (_obstacles[i].On ? "in" : "out") + "   ";
        }

        string state = "Speed " + Speed.ToString("0") + " m/s     Continuous Speculative " + (_continuous ? "ON" : "off")
                       + "     " + (_started ? "running" : "ready");

        Rect obstacleBar = new Rect(0f, Screen.height - size * 5.7f, Screen.width, size * 1.5f);
        GUI.Box(obstacleBar, GUIContent.none);
        GUI.Label(obstacleBar, obstacles, _centeredStyle);

        Rect stateBar = new Rect(0f, Screen.height - size * 3.9f, Screen.width, size * 1.5f);
        GUI.Box(stateBar, GUIContent.none);
        GUI.Label(stateBar, state, _centeredStyle);

        Rect keys = new Rect(0f, Screen.height - size * 2.1f, Screen.width, size * 1.5f);
        GUI.Box(keys, GUIContent.none);
        GUI.Label(keys, "Space: run     F: fast (5 / 30 m/s)     C: Continuous Speculative     1 to 4: obstacle in / out     R: reset", _centeredStyle);
    }
}
