using Photon.Pun;
using UnityEngine;

public enum PowerUpType
{
    Speed,
    BombCapacity,
    ExplosionRange,
    InvertControls
}

[RequireComponent(typeof(PhotonView), typeof(BoxCollider2D), typeof(Rigidbody2D))]
public class PowerUpController : MonoBehaviourPun
{
    public PowerUpType type;

    private bool isCollected;
    private BoxCollider2D triggerCollider;
    private Rigidbody2D rb2d;

    private void Reset()
    {
        ConfigurePhysics();
    }

    private void Awake()
    {
        ConfigurePhysics();
    }

    private void ConfigurePhysics()
    {
        if (triggerCollider == null)
        {
            triggerCollider = GetComponent<BoxCollider2D>();
        }

        if (triggerCollider != null)
        {
            triggerCollider.isTrigger = true;
        }

        if (rb2d == null)
        {
            rb2d = GetComponent<Rigidbody2D>();
        }

        if (rb2d != null)
        {
            rb2d.bodyType = RigidbodyType2D.Kinematic;
            rb2d.gravityScale = 0f;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isCollected || !other.CompareTag("Player"))
        {
            return;
        }

        PlayerController player = other.GetComponent<PlayerController>();
        if (player == null)
        {
            return;
        }

        if (!GameSession.IsOfflineBotsMode && PhotonNetwork.InRoom)
        {
            if (player.photonView != null && !player.photonView.IsMine)
            {
                return;
            }

            isCollected = true;
            player.ApplyPowerUp(type);

            if (photonView.IsMine)
            {
                PhotonNetwork.Destroy(gameObject);
            }
            else
            {
                HideLocally();
                photonView.RPC(nameof(RpcRequestDestroy), RpcTarget.All);
            }
        }
        else
        {
            isCollected = true;
            player.ApplyPowerUp(type);
            Destroy(gameObject);
        }
    }

    [PunRPC]
    private void RpcRequestDestroy()
    {
        isCollected = true;
        HideLocally();

        if (photonView.IsMine)
        {
            PhotonNetwork.Destroy(gameObject);
        }
    }

    private void HideLocally()
    {
        if (triggerCollider != null)
        {
            triggerCollider.enabled = false;
        }

        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            r.enabled = false;
        }
    }
}
