using Photon.Pun;
using UnityEngine;

/// <summary>
/// Follows the local human player's Transform in LateUpdate with a fixed Z offset.
/// </summary>
public class CameraController : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 offset = new Vector3(0f, 0f, -10f);

    private void LateUpdate()
    {
        if (!IsValidTarget(target))
        {
            target = null;
            target = FindLocalHumanTarget();
        }

        if (target == null)
        {
            MapGenerator mapGen = MapGenerator.Instance != null
                ? MapGenerator.Instance
                : FindFirstObjectByType<MapGenerator>();
            if (mapGen != null)
            {
                mapGen.FitCameraToBoard();
            }

            return;
        }

        transform.position = new Vector3(
            target.position.x + offset.x,
            target.position.y + offset.y,
            offset.z);
    }

    private static bool IsValidTarget(Transform candidate)
    {
        if (candidate == null || !candidate.gameObject.activeInHierarchy || !candidate.CompareTag("Player"))
        {
            return false;
        }

        PlayerController player = candidate.GetComponent<PlayerController>();
        if (player == null || player.IsBot)
        {
            return false;
        }

        if (PhotonNetwork.InRoom && !GameSession.IsOfflineBotsMode)
        {
            return player.photonView != null && player.photonView.IsMine;
        }

        return true;
    }

    private static Transform FindLocalHumanTarget()
    {
        bool isOnlineRoom = PhotonNetwork.InRoom && !GameSession.IsOfflineBotsMode;
        PlayerController[] players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);

        foreach (PlayerController player in players)
        {
            if (player == null || player.IsBot || !player.gameObject.activeInHierarchy || !player.CompareTag("Player"))
            {
                continue;
            }

            if (isOnlineRoom)
            {
                if (player.photonView != null && player.photonView.IsMine)
                {
                    return player.transform;
                }
            }
            else
            {
                return player.transform;
            }
        }

        return null;
    }
}
