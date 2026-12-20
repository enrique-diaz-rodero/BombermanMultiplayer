using UnityEngine;

public class BombSpriteAnimator : MonoBehaviour
{
    [SerializeField] private SpriteRenderer sr;
    [SerializeField] private Sprite[] frames;
    [SerializeField] private float framesPerSecond = 7f;

    private float timer;
    private int index;

    private void Awake()
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        if (sr != null && frames != null && frames.Length > 0)
            sr.sprite = frames[0];
    }

    private void Update()
    {
        if (sr == null || frames == null || frames.Length <= 1) return;

        timer += Time.deltaTime;
        float step = 1f / Mathf.Max(1f, framesPerSecond);

        while (timer >= step)
        {
            timer -= step;
            index = (index + 1) % frames.Length;
            sr.sprite = frames[index];
        }
    }
}
