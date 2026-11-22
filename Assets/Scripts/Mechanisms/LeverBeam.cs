using UnityEngine;

// Рычаг: балка на шарнире (HingeJoint2D). Груз на коротком плече поднимает длинное плечо.
// Само ограничение поворота сделано физическими упорами на уровне (опора, пол), а не лимитами шарнира.
[RequireComponent(typeof(Rigidbody2D))]
public class LeverBeam : MonoBehaviour, IResettable
{
    Rigidbody2D rb;
    Vector3 startPos;
    Quaternion startRot;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        startPos = transform.position;
        startRot = transform.rotation;
    }

    public void ResetToStart()
    {
        rb.SetVelocity(Vector2.zero);
        rb.angularVelocity = 0;
        transform.SetPositionAndRotation(startPos, startRot);
        rb.position = startPos;
        rb.rotation = startRot.eulerAngles.z;
    }
}
