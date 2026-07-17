using UnityEngine;

public class LifeTimer : MonoBehaviour
{
    float remain;
    bool running;
    public void Initialize(float time)
    {
        remain = time;
        running = true;
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void FixedUpdate()
    {
        if (!running) return;
        if (remain > 0)
        {
            remain -= Time.fixedDeltaTime;
        }
        else
        {
            remain = 0;
            running = false;
            Destroy(gameObject);
        }
    }
}
