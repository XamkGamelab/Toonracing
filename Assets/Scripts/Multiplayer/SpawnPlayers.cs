using Car;
using ExitGames.Client.Photon.StructWrapping;
using Game_logic;
using UnityEngine;
using Photon.Pun;
using Scriptables;

public class SpawnPlayers : MonoBehaviour
{
    [SerializeField] private GameObject playerPrefab;
    [SerializeField] private Transform[] spawnPoints;
    [SerializeField] private CarSettings defaultCarSettings;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        var spawnPoint = spawnPoints[PhotonNetwork.LocalPlayer.ActorNumber-1 % spawnPoints.Length];
        //var spawnPoint = spawnPoints[spawnPoints.Length - 1];
        var spawnPosition = spawnPoint.position;
        var spawnRotation = spawnPoint.rotation.eulerAngles;
        var spawnedPlayer = PhotonNetwork.Instantiate(playerPrefab.name, spawnPosition, Quaternion.Euler(0f, spawnRotation.y, 0f)).GetComponent<CarController>();
        spawnedPlayer.tag = "Player";
        // Set the player's userID to the PhotonNetwork.LocalPlayer.UserId. Used when crossing checkpoints and hitting objects
        spawnedPlayer.gameObject.name = PhotonNetwork.LocalPlayer.NickName;
        var playerController = spawnedPlayer.GetComponent<CarController>();
        spawnedPlayer.SetCarSettings(defaultCarSettings);
        if (playerController)
        {
            // Disable controls for the local player until the race starts
            InputHandler.Instance.SetLocalPlayer(playerController);
            InputHandler.Instance.SetInputEnabled(false);
        }
        else
        {
            Debug.LogError("SpawnPlayers: No CarController found on the spawned player prefab.");
        }
        var cameraController = FindAnyObjectByType<CameraController>();
        if(cameraController)
            cameraController.SetLocalPlayer(spawnedPlayer);
    }
}
