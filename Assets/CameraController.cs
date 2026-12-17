using Photon.Pun;
using UnityEngine;

/// <summary>
/// Follows the local player's Transform in LateUpdate with a fixed Z offset.
/// </summary>
public class CameraController : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(0f, 0f, -10f);

    private void LateUpdate()
    {
        if (target == null)
        {
            if (!GameSession.IsOfflineBotsMode && PhotonNetwork.InRoom)
            {
                PhotonView[] views = FindObjectsByType<PhotonView>(FindObjectsSortMode.None);
                foreach (PhotonView vista in views)
                {
                    if (vista != null && vista.IsMine && vista.CompareTag("Player"))
                    {
                        target = vista.transform;
                        break;
                    }
                }
            }

            if (target == null && (GameSession.IsOfflineBotsMode || !PhotonNetwork.InRoom))
            {
                PlayerController[] players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
                foreach (PlayerController player in players)
                {
                    if (player != null && !player.IsBot && player.CompareTag("Player"))
                    {
                        target = player.transform;
                        break;
                    }
                }

                if (target == null)
                {
                    GameObject localPlayer = GameObject.FindGameObjectWithTag("Player");
                    if (localPlayer != null)
                    {
                        target = localPlayer.transform;
                    }
                }
            }
        }

        if (target == null)
        {
            return;
        }

        transform.position = new Vector3(
            target.position.x + offset.x,
            target.position.y + offset.y,
            offset.z);
    }
}
