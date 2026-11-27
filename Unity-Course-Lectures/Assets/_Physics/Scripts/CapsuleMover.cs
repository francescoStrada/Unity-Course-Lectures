using UnityEngine;

/// <summary>How a capsule is moved along its lane.</summary>
public enum CapsuleMoveMode
{
    /// <summary>Is Kinematic on; moved with MovePosition.</summary>
    KinematicMovePosition,
    /// <summary>Is Kinematic off; moved with MovePosition.</summary>
    DynamicMovePosition,
    /// <summary>Is Kinematic off; steered by setting linearVelocity.</summary>
    DynamicLinearVelocity
}

/// <summary>
/// Moves one capsule along +x at a given speed, in one of three ways. Everything physical happens
/// in FixedUpdate; MovingBodiesDemo only tells it when to run and how fast.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class CapsuleMover : MonoBehaviour
{
    [SerializeField] private CapsuleMoveMode _mode;
    [Tooltip("The capsule stops being driven beyond this x, so it stays on the floor.")]
    [SerializeField] private float _stopAtX = 19f;

    private Rigidbody _body;
    private Collider _collider;
    private bool _running;
    private float _speed;

    public CapsuleMoveMode Mode => _mode;
    public float X => _body.position.x;

    private void Awake()
    {
        _body = GetComponent<Rigidbody>();
        _collider = GetComponent<Collider>();
    }

    public void Run(float speed)
    {
        _speed = speed;
        _running = true;
    }

    public void Halt()
    {
        _running = false;
    }

    public void SetSpeed(float speed)
    {
        _speed = speed;
    }

    public void SetContinuous(bool on)
    {
        _body.collisionDetectionMode = on ? CollisionDetectionMode.ContinuousSpeculative : CollisionDetectionMode.Discrete;

        if (!on)
        {
            // Measured in Unity 6000.3: after a run with Continuous Speculative, the body kept its
            // speculative contacts when the mode went back to Discrete. Switching the collider off and
            // on makes the engine build the shape again, so Discrete really is Discrete.
            _collider.enabled = false;
            _collider.enabled = true;
        }
    }

    private void FixedUpdate()
    {
        bool drive = _running && _body.position.x < _stopAtX;

        switch (_mode)
        {
            case CapsuleMoveMode.KinematicMovePosition:
            case CapsuleMoveMode.DynamicMovePosition:
                if (drive)
                {
                    _body.MovePosition(_body.position + Vector3.right * (_speed * Time.fixedDeltaTime));
                }
                break;

            case CapsuleMoveMode.DynamicLinearVelocity:
                // Keep the vertical speed, so gravity still works.
                _body.linearVelocity = new Vector3(drive ? _speed : 0f, _body.linearVelocity.y, 0f);
                break;
        }
    }
}
