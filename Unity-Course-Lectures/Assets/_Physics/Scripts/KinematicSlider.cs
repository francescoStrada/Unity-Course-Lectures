using UnityEngine;

/// <summary>
/// Moves a kinematic Rigidbody left and right with MovePosition.
/// The body is driven from FixedUpdate, which is the clock the physics engine runs on.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class KinematicSlider : MonoBehaviour
{
    [SerializeField] private Vector3 _axis = Vector3.right;
    [SerializeField] private float _amplitude = 1.5f;
    [Tooltip("Seconds for one full left-right-left cycle.")]
    [SerializeField] private float _period = 4f;

    private Rigidbody _body;
    private Vector3 _origin;
    private float _time;

    private void Awake()
    {
        _body = GetComponent<Rigidbody>();
        _origin = _body.position;
    }

    private void FixedUpdate()
    {
        _time += Time.fixedDeltaTime;
        float offset = _amplitude * Mathf.Sin(2f * Mathf.PI * _time / _period);
        _body.MovePosition(_origin + _axis.normalized * offset);
    }

    /// <summary>Where the body will be in the given number of seconds (used to aim a ball at it).</summary>
    public Vector3 PredictPosition(float secondsAhead)
    {
        float offset = _amplitude * Mathf.Sin(2f * Mathf.PI * (_time + secondsAhead) / _period);
        return _origin + _axis.normalized * offset;
    }

    /// <summary>Starts the cycle again from the centre (call after the pose was restored).</summary>
    public void RestartCycle()
    {
        _time = 0f;
    }
}
