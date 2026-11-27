using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Remembers where some rigidbodies started, so a demo scene can put them back (the R key)
/// without reloading the scene. A plain C# class, not a component.
/// </summary>
public class PoseSnapshot
{
    private struct Entry
    {
        public Rigidbody Body;
        public Vector3 Position;
        public Quaternion Rotation;
    }

    private readonly List<Entry> _entries = new List<Entry>();

    public PoseSnapshot(IEnumerable<Rigidbody> bodies)
    {
        foreach (Rigidbody body in bodies)
        {
            if (body == null) continue;
            _entries.Add(new Entry { Body = body, Position = body.position, Rotation = body.rotation });
        }
    }

    public void Restore()
    {
        foreach (Entry entry in _entries)
        {
            if (entry.Body == null) continue;

            // A kinematic body has no velocity to clear (setting it only logs a warning).
            if (entry.Body.gameObject.activeInHierarchy && !entry.Body.isKinematic)
            {
                entry.Body.linearVelocity = Vector3.zero;
                entry.Body.angularVelocity = Vector3.zero;
            }

            entry.Body.position = entry.Position;
            entry.Body.rotation = entry.Rotation;
            entry.Body.transform.SetPositionAndRotation(entry.Position, entry.Rotation);
        }
    }
}
