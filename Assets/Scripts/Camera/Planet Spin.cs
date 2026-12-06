using UnityEngine;

public class RotateInPlace : MonoBehaviour
{
    [SerializeField] private Vector3 rotationSpeed;

    void Update()
    {
        transform.Rotate(rotationSpeed * Time.deltaTime);
    }
}

