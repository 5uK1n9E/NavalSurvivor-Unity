using UnityEngine;

// 让 Main Camera 始终跟随玩家（x/y），保持正交视野大小不变。
public class CameraFollowPlayer : MonoBehaviour
{
    [Header("Follow")]
    public Vector3 positionOffset = Vector3.zero; // 仅影响 x/y（z 会自动保持）
    public float smoothTime = 0.08f;              // 越小跟得越紧

    [Header("World Clamp")]
    public bool clampToWorldBounds = true;
    public float clampPadding = 0f;

    [Header("When to Follow")]
    public bool followOnlyWhenPlaying = true;

    private Transform target;
    private Vector3 velocity;
    private float fixedZ;

    void Start()
    {
        fixedZ = transform.position.z;
        ResolveTarget();
    }

    void LateUpdate()
    {
        if (followOnlyWhenPlaying && GameManager.I != null && GameManager.I.state != GameState.Playing)
            return;

        if (target == null)
        {
            ResolveTarget();
            if (target == null) return;
        }

        Vector3 desired = target.position + positionOffset;
        desired.z = fixedZ;

        if (clampToWorldBounds)
        {
            Camera cam = GetComponent<Camera>();
            if (cam != null && cam.orthographic)
            {
                float halfH = cam.orthographicSize;
                float halfW = halfH * cam.aspect;

                float minX = -GameConfig.W / 2f + halfW + clampPadding;
                float maxX = GameConfig.W / 2f - halfW - clampPadding;
                float minY = -GameConfig.H / 2f + halfH + clampPadding;
                float maxY = GameConfig.H / 2f - halfH - clampPadding;

                desired.x = Mathf.Clamp(desired.x, minX, maxX);
                desired.y = Mathf.Clamp(desired.y, minY, maxY);
            }
        }

        transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, Mathf.Max(0.001f, smoothTime));
    }

    void ResolveTarget()
    {
        if (GameManager.I != null && GameManager.I.player != null)
            target = GameManager.I.player.transform;
        else
        {
            Player p = FindObjectOfType<Player>();
            target = p != null ? p.transform : null;
        }
    }
}
