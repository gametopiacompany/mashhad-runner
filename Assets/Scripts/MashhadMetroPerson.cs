using UnityEngine;

/// <summary>Walking commuter of the metro hall: paces along the platform and swings its legs. Visual only.</summary>
public sealed class MashhadMetroPerson : MonoBehaviour
{
    public Transform legL;
    public Transform legR;
    public float z0;
    public float z1;
    public float speed;
    public float dir = 1f;

    private float phase;

    private void Update()
    {
        if (speed <= 0f) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        Vector3 p = transform.position;
        p.z += dir * speed * dt;
        if (p.z > z1)
        {
            p.z = z1;
            dir = -1f;
        }
        else if (p.z < z0)
        {
            p.z = z0;
            dir = 1f;
        }
        transform.position = p;
        transform.rotation = Quaternion.Euler(0f, dir > 0f ? 0f : 180f, 0f);

        phase += dt * speed * 5f;
        float swing = Mathf.Sin(phase) * 32f;
        if (legL != null) legL.localRotation = Quaternion.Euler(swing, 0f, 0f);
        if (legR != null) legR.localRotation = Quaternion.Euler(-swing, 0f, 0f);
    }
}
