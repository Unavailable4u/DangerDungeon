using UnityEngine;

// Hidden blades shoot up out of the floor instead of just appearing
public class PopRise : MonoBehaviour
{
    float since;

    void OnEnable()
    {
        since = Time.time;
        Set(0.15f);
    }

    void Update() => Set(Mathf.Min(1f, 0.15f + (Time.time - since) / 0.07f));

    void Set(float height)
    {
        for (int i = 0; i < transform.childCount; i++)
            transform.GetChild(i).localScale = new Vector3(1f, height, 1f);
    }
}
