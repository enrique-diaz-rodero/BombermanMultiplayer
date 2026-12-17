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

        SpawnExplosion(explosionOrigin);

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

                SpawnExplosion(targetPosition);

                if (hitBlock)
                {
                    break;
                }
            }
        }
    }

    private void SpawnExplosion(Vector3 position)
    {
        Instantiate(explosionPrefab, position, Quaternion.identity);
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
