using Photon.Pun;
using UnityEngine;

[RequireComponent(typeof(PhotonView))]
public class BombController : MonoBehaviourPun, IPunInstantiateMagicCallback
{
    public int range = 2;

    [SerializeField] private float fuseDuration = 3f;
    [SerializeField] private int explosionRange = 2;
    [SerializeField] private float gridSize = 1f;
    [SerializeField] private GameObject explosionPrefab;
    [SerializeField] private LayerMask obstacleLayer = ~0;
    [SerializeField] private string wallTag = "Muro";
    [SerializeField] private string blockTag = "Block";
    [Header("Explosion Visual")]

    [SerializeField] private float explosionVisualScale = 0.8f;
    [SerializeField] private Sprite explosionCenterSprite;
    [SerializeField] private Sprite explosionHorizontalSprite;
    [SerializeField] private Sprite explosionVerticalSprite;
    [SerializeField] private Sprite explosionLeftSprite;
    [SerializeField] private Sprite explosionRightSprite;
    [SerializeField] private Sprite explosionUpSprite;
    [SerializeField] private Sprite explosionDownSprite;
    [Header("Explosion Audio")]
    [SerializeField] private AudioClip explosionClip;
    [SerializeField] private float explosionVolume = 0.8f;

    [Header("Place Audio")]
    [SerializeField] private AudioClip placeBombClip;
    [SerializeField] private float placeBombVolume = 0.7f;

    private float fuseTimer;
    
    private bool hasExploded;
    private bool explosionRequested;
    private PlayerController owner;
    private bool hasNotifiedOwner;

    public void OnPhotonInstantiate(PhotonMessageInfo info)
    {
        if (info.photonView != null &&
            info.photonView.InstantiationData != null &&
            info.photonView.InstantiationData.Length > 0 &&
            info.photonView.InstantiationData[0] is int syncedRange)
        {
            Initialize(syncedRange);
        }
    }

    private void Awake()
    {
        if (range <= 0)
        {
            range = Mathf.Max(1, explosionRange);
        }
    }

    private void Start()
    {
        fuseTimer = fuseDuration;
        if (placeBombClip != null)
        {
            AudioSource.PlayClipAtPoint(placeBombClip, transform.position, placeBombVolume);
        }
    }

    private void Update()
    {
        if (hasExploded)
        {
            return;
        }

        if (!GameSession.IsOfflineBotsMode && PhotonNetwork.InRoom && !photonView.IsMine)
        {
            return;
        }

        fuseTimer -= Time.deltaTime;
        if (fuseTimer <= 0f)
        {
            Explode();
        }
    }

    public void Initialize(int bombRange)
    {
        range = Mathf.Max(1, bombRange);
        explosionRange = range;
    }

    [PunRPC]
    public void RpcInitialize(int bombRange)
    {
        Initialize(bombRange);
    }

    public void SetOwner(PlayerController playerController)
    {
        owner = playerController;
    }


    public void Explode()
    {
        if (hasExploded || explosionRequested)
        {
            return;
        }

        if (!GameSession.IsOfflineBotsMode && PhotonNetwork.InRoom)
        {
            explosionRequested = true;
            photonView.RPC(nameof(RpcExplode), RpcTarget.All, transform.position, range);
            return;
        }

        hasExploded = true;
        explosionRequested = true;
        SpawnExplosionPattern(transform.position);
        NotifyOwner();
        Destroy(gameObject);
    }

    [PunRPC]
    private void RpcExplode(Vector3 explosionOrigin, int syncedRange)
    {
        if (hasExploded)
        {
            return;
        }

        Initialize(syncedRange);
        hasExploded = true;
        explosionRequested = true;
        HideBombVisuals();
        SpawnExplosionPattern(explosionOrigin);
        NotifyOwner();

        if (!GameSession.IsOfflineBotsMode && PhotonNetwork.InRoom && photonView.IsMine)
        {
            PhotonNetwork.Destroy(gameObject);
        }
    }

    private void HideBombVisuals()
    {
        foreach (Collider2D col in GetComponentsInChildren<Collider2D>())
        {
            col.enabled = false;
        }

        foreach (Renderer rend in GetComponentsInChildren<Renderer>())
        {
            rend.enabled = false;
        }
    }

    private void SpawnExplosionPattern(Vector3 explosionOrigin)
    {
        if (explosionPrefab == null)
        {
            Debug.LogWarning("BombController: explosionPrefab is not assigned.");
            return;
        }

        if (explosionClip != null)
        {
            Vector3 soundPos = Camera.main != null ? Camera.main.transform.position : explosionOrigin;
            AudioSource.PlayClipAtPoint(explosionClip, soundPos, explosionVolume);
        }

        // Centro
        SpawnExplosion(explosionOrigin, explosionOrigin, explosionCenterSprite);

        Vector2[] directions =
        {
            Vector2.up,
            Vector2.down,
            Vector2.left,
            Vector2.right
        };

        Vector2 checkSize = Vector2.one * (gridSize * 0.6f);

        foreach (Vector2 direction in directions)
        {
            for (int step = 1; step <= range; step++)
            {
                Vector3 targetPosition = explosionOrigin + (Vector3)(direction * (step * gridSize));
                Collider2D[] hits = Physics2D.OverlapBoxAll(targetPosition, checkSize, 0f, obstacleLayer);

                bool hitWall = false;
                bool hitBlock = false;

                foreach (Collider2D hit in hits)
                {
                    if (!string.IsNullOrEmpty(wallTag) && hit.CompareTag(wallTag))
                    {
                        hitWall = true;
                        break;
                    }

                    if (!string.IsNullOrEmpty(blockTag) && hit.CompareTag(blockTag))
                    {
                        hitBlock = true;
                    }
                }

                if (hitWall)
                {
                    break;
                }

                bool isTip = hitBlock || step == range;
                Sprite spriteToUse = GetExplosionSprite(direction, isTip);

                SpawnExplosion(targetPosition, explosionOrigin, spriteToUse);

                if (hitBlock)
                {
                    break;
                }
            }
        }
    }

    private Sprite GetExplosionSprite(Vector2 direction, bool isTip)
    {
        if (direction == Vector2.up)
        {
            return isTip ? explosionUpSprite : explosionVerticalSprite;
        }
        if (direction == Vector2.down)
        {
            return isTip ? explosionDownSprite : explosionVerticalSprite;
        }
        if (direction == Vector2.left)
        {
            return isTip ? explosionLeftSprite : explosionHorizontalSprite;
        }
        if (direction == Vector2.right)
        {
            return isTip ? explosionRightSprite : explosionHorizontalSprite;
        }

        return explosionCenterSprite;
    }

    private void SpawnExplosion(Vector3 truePosition, Vector3 origin, Sprite sprite)
    {
        GameObject explosionInstance = Instantiate(explosionPrefab, truePosition, Quaternion.identity);

        Transform visual = explosionInstance.transform.Find("Visual");
        if (visual == null)
        {
            return;
        }

        visual.localScale = Vector3.one * explosionVisualScale;
        visual.position = origin + (truePosition - origin) * explosionVisualScale;

        SpriteRenderer sr = visual.GetComponent<SpriteRenderer>();
        if (sr != null && sprite != null)
        {
            sr.sprite = sprite;
        }
    }

    private void NotifyOwner()
    {
        if (hasNotifiedOwner)
        {
            return;
        }

        hasNotifiedOwner = true;
        if (owner != null)
        {
            owner.OnBombExploded();
        }
    }

    private void OnDestroy()
    {
        NotifyOwner();
    }

}
