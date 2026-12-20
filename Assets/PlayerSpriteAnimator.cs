using UnityEngine;

public class PlayerSpriteAnimator : MonoBehaviour
{
    [System.Serializable]
    public struct DirectionFrames { public Sprite[] down, left, right, up; }
    [SerializeField] private DirectionFrames[] skins = new DirectionFrames[4];
    [SerializeField] private float framesPerSecond = 9f;
    [SerializeField] private SpriteRenderer spriteRenderer;

    private int currentSkin;
    private FacingDirection currentFacing = FacingDirection.Down;
    private bool isMoving;
    private float timer;
    private int frameIndex;

    private void Awake() { if (!spriteRenderer) spriteRenderer = GetComponent<SpriteRenderer>(); }

    public void SetSkin(int i) { currentSkin = Mathf.Clamp(i, 0, skins.Length - 1); frameIndex = 0; timer = 0; ApplyFrame(0); }
    public void SetFacing(FacingDirection d) { if (currentFacing == d) return; currentFacing = d; frameIndex = 0; timer = 0; ApplyFrame(0); }
    public void SetMoving(bool m) { isMoving = m; if (!m) { frameIndex = 0; timer = 0; ApplyFrame(0); } }

    private void Update()
    {
        if (!spriteRenderer || skins == null || skins.Length == 0) return;
        if (!isMoving) { ApplyFrame(0); return; }
        timer += Time.deltaTime;
        float dur = 1f / Mathf.Max(1f, framesPerSecond);
        while (timer >= dur) { timer -= dur; frameIndex = (frameIndex + 1) % 4; }
        ApplyFrame(frameIndex);
    }

    private void ApplyFrame(int idx)
    {
        if (!spriteRenderer || skins == null || skins.Length == 0) return;
        DirectionFrames df = skins[Mathf.Clamp(currentSkin, 0, skins.Length - 1)];
        Sprite[] f = currentFacing == FacingDirection.Down ? df.down :
                     currentFacing == FacingDirection.Left ? df.right : 
                     currentFacing == FacingDirection.Right ? df.left : df.up;
        if (f != null && f.Length > 0) spriteRenderer.sprite = f[Mathf.Clamp(idx, 0, f.Length - 1)];
    }
}
