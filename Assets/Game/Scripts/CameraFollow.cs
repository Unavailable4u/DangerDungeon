using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    Transform target;
    Vector3 velocity;

    public void Init(Camera camera, Transform follow)
    {
        target = follow;
        camera.orthographic = true;
        camera.orthographicSize = GameConfig.CameraSize;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.07f, 0.06f, 0.11f);
        transform.position = Goal();
    }

    void LateUpdate()
    {
        if (target == null || Time.deltaTime <= 0f) return;   // SmoothDamp breaks when paused
        transform.position = Vector3.SmoothDamp(transform.position, Goal(), ref velocity, 0.12f);
    }

    Vector3 Goal() => new Vector3(target.position.x, Mathf.Max(2f, target.position.y), -10f);
}
