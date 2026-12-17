using Photon.Pun;
using UnityEngine;

public class ExplosionController : MonoBehaviour
{
    [SerializeField] private float duration = 0.5f;
    [SerializeField] private Vector2 collisionCheckSize = new Vector2(0.75f, 0.75f);
    [SerializeField] private LayerMask targetLayers = ~0;
    [SerializeField] private string wallTag = "Muro";
    [SerializeField] private string blockTag = "Block";
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private string bombTag = "Bomb";

    [SerializeField] private float powerUpDropChance = 0.3f;
    [SerializeField] private string[] powerUpPrefabNames =
    {
        "PowerUpSpeed",
        "PowerUpBomb",
        "PowerUpRange",
        "PowerUpInvert"
    };

    private bool isBlockedByWall;

    private void Start()
    {
        CheckCollisions();
        if (!isBlockedByWall)
        {
            Destroy(gameObject, duration);
        }
    }

    private void Update()
    {
        if (Time.timeScale == 0f)
        {
            return;
        }

        if (!isBlockedByWall)
        {
            CheckCollisions();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (Time.timeScale == 0f)
        {
            return;
        }

        ProcessHit(other);
    }

    private void CheckCollisions()
    {
        Collider2D[] hits = Physics2D.OverlapBoxAll(transform.position, collisionCheckSize, 0f, targetLayers);
        foreach (Collider2D hit in hits)
        {
            ProcessHit(hit);
            if (isBlockedByWall)
            {
                return;
            }
        }
    }

    private void ProcessHit(Collider2D hit)
    {
        if (hit == null || hit.gameObject == gameObject)
        {
            return;
        }

        if (!string.IsNullOrEmpty(wallTag) && hit.CompareTag(wallTag))
        {
            isBlockedByWall = true;
            Destroy(gameObject);
            return;
        }

        if (!string.IsNullOrEmpty(blockTag) && hit.CompareTag(blockTag))
        {
            Vector3 blockPosition = hit.transform.position;
            hit.enabled = false;

            if (!GameSession.IsOfflineBotsMode && PhotonNetwork.InRoom)
            {
                if (PhotonNetwork.IsMasterClient)
                {
                    if (MapGenerator.Instance != null)
                    {
                        MapGenerator.Instance.DestroyBlockAtWorldPosition(blockPosition);
                    }
                    else
                    {
                        Destroy(hit.gameObject);
                    }

                    TrySpawnPowerUp(blockPosition);
                }
                else if (MapGenerator.Instance == null)
                {
                    Destroy(hit.gameObject);
                }
            }
            else
            {
                if (MapGenerator.Instance != null)
                {
                    MapGenerator.Instance.DestroyBlockAtWorldPosition(blockPosition);
                }
                else
                {
                    Destroy(hit.gameObject);
                }

                TrySpawnPowerUp(blockPosition);
            }

            return;
        }

        if (!string.IsNullOrEmpty(bombTag) && hit.CompareTag(bombTag))
        {
            BombController bomb = hit.GetComponent<BombController>();
            if (bomb != null)
            {
                bomb.Explode();
            }

            return;
        }

        if (!string.IsNullOrEmpty(playerTag) && hit.CompareTag(playerTag))
        {
            PlayerController player = hit.GetComponent<PlayerController>();
            if (player != null)
            {
                player.Die();
                return;
            }

            PhotonView targetPhotonView = hit.GetComponent<PhotonView>();
            if (targetPhotonView != null && !GameSession.IsOfflineBotsMode && PhotonNetwork.InRoom)
            {
                if (targetPhotonView.IsMine)
                {
                    PhotonNetwork.Destroy(hit.gameObject);
                }
            }
            else
            {
                Destroy(hit.gameObject);
            }
        }
    }

    private void TrySpawnPowerUp(Vector3 spawnPosition)
    {
        if (powerUpPrefabNames == null || powerUpPrefabNames.Length == 0)
        {
            return;
        }

        if (!GameSession.IsOfflineBotsMode && PhotonNetwork.InRoom)
        {
            if (!PhotonNetwork.IsMasterClient)
            {
                return;
            }

            if (Random.value < powerUpDropChance)
            {
                string prefabName = powerUpPrefabNames[Random.Range(0, powerUpPrefabNames.Length)];
                PhotonNetwork.Instantiate(prefabName, spawnPosition, Quaternion.identity);
            }
        }
        else
        {
            if (Random.value < powerUpDropChance)
            {
                string prefabName = powerUpPrefabNames[Random.Range(0, powerUpPrefabNames.Length)];
                GameObject prefab = Resources.Load<GameObject>(prefabName);
                if (prefab != null)
                {
                    Instantiate(prefab, spawnPosition, Quaternion.identity);
                }
            }
        }
    }
}
