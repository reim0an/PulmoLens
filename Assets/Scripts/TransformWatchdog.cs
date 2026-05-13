using UnityEngine;

public class TransformWatchdog : MonoBehaviour
{
    private Vector3 lastPos;
    private Quaternion lastRot;
    private Vector3 lastScale;

    private void Start()
    {
        lastPos = transform.position;
        lastRot = transform.rotation;
        lastScale = transform.localScale;
    }

    private void Update()
    {
        if (transform.position != lastPos)
        {
            Debug.Log($"{name} POSITION changed to {transform.position}", this);
            lastPos = transform.position;
        }

        if (transform.rotation != lastRot)
        {
            Debug.Log($"{name} ROTATION changed to {transform.rotation.eulerAngles}", this);
            lastRot = transform.rotation;
        }

        if (transform.localScale != lastScale)
        {
            Debug.Log($"{name} SCALE changed to {transform.localScale}", this);
            lastScale = transform.localScale;
        }
    }
}