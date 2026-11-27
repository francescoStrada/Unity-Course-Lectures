using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Scene 06: Space throws two balls at every target cube (one from the front, one dropped from above),
/// R puts everything back. The input actions are built here in code, so the scene does not depend
/// on the project's Input Actions asset.
/// </summary>
public class BallThrower : MonoBehaviour
{
    [SerializeField] private Transform[] _targets;
    [SerializeField] private Rigidbody[] _resetBodies;
    [SerializeField] private KinematicSlider[] _sliders;
    [SerializeField] private Material _ballMaterial;
    [SerializeField] private PhysicsMaterial _ballPhysicsMaterial;
    [SerializeField] private float _ballRadius = 0.2f;
    [SerializeField] private float _ballMass = 1f;
    [SerializeField] private float _throwSpeed = 12f;
    [SerializeField] private float _throwDistance = 3f;
    [SerializeField] private float _dropHeight = 3.5f;
    [Tooltip("Seconds between the dropped ball and the ball thrown from the front, so the two do not disturb each other.")]
    [SerializeField] private float _frontDelay = 1.5f;
    [SerializeField] private float _ballLinearDamping = 0.2f;
    [SerializeField] private float _ballAngularDamping = 1f;
    [SerializeField] private float _ballLifetime = 20f;

    private InputAction _throwAction;
    private InputAction _resetAction;
    private PoseSnapshot _snapshot;
    private float[] _startY;
    private readonly List<GameObject> _balls = new List<GameObject>();
    private readonly List<float> _frontDue = new List<float>();      // when each front throw is due
    private readonly List<int> _frontTarget = new List<int>();       // and at which target
    private GUIStyle _hintStyle;

    private void Awake()
    {
        _throwAction = new InputAction("Throw", InputActionType.Button, "<Keyboard>/space");
        _resetAction = new InputAction("Reset", InputActionType.Button, "<Keyboard>/r");

        _snapshot = new PoseSnapshot(_resetBodies);
        _startY = new float[_targets.Length];
        for (int i = 0; i < _targets.Length; i++)
        {
            _startY[i] = _targets[i].position.y;
        }
    }

    private void OnEnable()
    {
        _throwAction.Enable();
        _resetAction.Enable();
    }

    private void OnDisable()
    {
        _throwAction.Disable();
        _resetAction.Disable();
    }

    private void OnDestroy()
    {
        _throwAction.Dispose();
        _resetAction.Dispose();
    }

    // Input is read in Update; the balls are only created here and move on the physics clock.
    private void Update()
    {
        if (_throwAction.WasPressedThisFrame())
        {
            ThrowAtAll();
        }

        ThrowDueBalls();

        if (_resetAction.WasPressedThisFrame())
        {
            ResetScene();
        }
    }

    // Where a target will be in a moment: a kinematic cube is on the move, so the ball is aimed ahead of it.
    private Vector3 Aim(int index, float secondsAhead)
    {
        Transform target = _targets[index];
        KinematicSlider slider = target.GetComponent<KinematicSlider>();
        Vector3 position = slider != null ? slider.PredictPosition(secondsAhead) : target.position;
        position.y = _startY[index];
        return position;
    }

    private void ThrowAtAll()
    {
        // Fall time of the dropped ball from its height down to the top of a cube, about.
        float fall = Mathf.Sqrt(2f * Mathf.Max(0.1f, _dropHeight - 0.8f) / 9.81f);

        for (int i = 0; i < _targets.Length; i++)
        {
            // Dropped from above, straight onto the cube, now ...
            SpawnBall("Ball from above at " + _targets[i].name, Aim(i, fall) + new Vector3(0f, _dropHeight, 0f), Vector3.zero);

            // ... and the ball from the front a moment later, once the first one has landed.
            _frontDue.Add(Time.time + _frontDelay);
            _frontTarget.Add(i);
        }
    }

    private void ThrowDueBalls()
    {
        for (int k = _frontDue.Count - 1; k >= 0; k--)
        {
            if (Time.time < _frontDue[k]) continue;

            int i = _frontTarget[k];
            float flight = _throwDistance / _throwSpeed;
            // From the front, towards the cube (the camera looks along +z). The upward speed is chosen
            // so that gravity brings the ball back to the cube's centre height when it arrives.
            Vector3 aim = Aim(i, flight);
            float rise = 0.5f * 9.81f * flight;
            SpawnBall("Ball from the front at " + _targets[i].name, aim + new Vector3(0f, 0f, -_throwDistance), new Vector3(0f, rise, _throwSpeed));

            _frontDue.RemoveAt(k);
            _frontTarget.RemoveAt(k);
        }
    }

    private void SpawnBall(string ballName, Vector3 position, Vector3 velocity)
    {
        GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.name = ballName;
        ball.transform.position = position;
        ball.transform.localScale = Vector3.one * (_ballRadius * 2f);
        ball.GetComponent<Renderer>().sharedMaterial = _ballMaterial;
        ball.GetComponent<Collider>().sharedMaterial = _ballPhysicsMaterial;

        Rigidbody body = ball.AddComponent<Rigidbody>();
        body.mass = _ballMass;
        body.linearDamping = _ballLinearDamping;
        body.angularDamping = _ballAngularDamping;
        body.linearVelocity = velocity;

        _balls.Add(ball);
        Destroy(ball, _ballLifetime);
    }

    private void ResetScene()
    {
        foreach (GameObject ball in _balls)
        {
            if (ball != null) Destroy(ball);
        }
        _balls.Clear();
        _frontDue.Clear();
        _frontTarget.Clear();

        _snapshot.Restore();
        foreach (KinematicSlider slider in _sliders)
        {
            slider.RestartCycle();
        }
    }

    // Teaching overlay (IMGUI): the key hints, so the scene needs no Canvas.
    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;

        int size = Mathf.Max(12, Screen.height / 36);
        if (_hintStyle == null || _hintStyle.fontSize != size)
        {
            _hintStyle = new GUIStyle(GUI.skin.label) { fontSize = size, alignment = TextAnchor.MiddleCenter };
            _hintStyle.normal.textColor = Color.white;
        }

        Rect rect = new Rect(0f, Screen.height - size * 2.2f, Screen.width, size * 1.6f);
        GUI.Box(rect, GUIContent.none);
        GUI.Label(rect, "Space: throw two balls at each cube (one from the front, one from above)     R: reset", _hintStyle);
    }
}
