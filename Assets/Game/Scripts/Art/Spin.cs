using UnityEngine;

// Turns a sprite steadily: portals
public class Spin : MonoBehaviour
{
    public float Speed;
    void Update() => transform.localRotation = Quaternion.Euler(0f, 0f, Time.time * Speed);
}
