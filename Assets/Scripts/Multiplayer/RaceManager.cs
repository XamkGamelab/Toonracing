
using System;
using System.Collections;
using System.Linq;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UI;
using UnityEngine;
using EventType = Items.EventType;

public class RaceManager : MonoBehaviour, IPunObservable, IOnEventCallback
{
    // Make this a singleton so that it can be easily accessed from other scripts
    public static RaceManager Instance { get; private set; }
    [Header("Race Settings")]
    [SerializeField] private int raceLaps = 5;
    [SerializeField] private int checkpointsCount;
    [SerializeField] private double raceStartCountdown = 4f;

    // Variables for the current track

    private int _lapsToComplete;
    // Private variables
    private bool _winnerAnnounceDelayStarted = false;
    private bool _isWinnerAnnounced = false;
    private double _raceStartTime;
    
    // Events for other scripts to subscribe to
    public Action<int, string, double> PlayerFinishedRaceEvent;
    public Action PlayerWonRaceEvent;
    public Action<int, int> LapsUpdatedEvent;
    public Action PlayerPositionUpdatedEvent;
    public Action<double> RaceTimeUpdatedEvent;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this.gameObject);
            return;
        }
        Instance = this;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        if(PhotonNetwork.IsMasterClient)
            Invoke(nameof(SendStartRace), 2f);
        CountCheckpoints();
        LapsUpdatedEvent?.Invoke(0, raceLaps);
    }

    // Update is called once per frame
    private void Update()
    {
        
    }

    private void FixedUpdate()
    {
        var raceTime = PhotonNetwork.Time - _raceStartTime;
        if(raceTime < 0)
            raceTime = 0;
        RaceTimeUpdatedEvent?.Invoke(raceTime);
    }

    private void SendStartRace()
    {
        // Start the race countdown and notify other players
        var raiseEventOptions = new RaiseEventOptions { Receivers = ReceiverGroup.All };
        var eventData = new object[] { PhotonNetwork.Time + raceStartCountdown }; // Send the race start time to other players
        Debug.Log("RaceManager: Sending StartRace event to other players: " + eventData[0]);
        PhotonNetwork.RaiseEvent((byte)EventType.StartRace, eventData, raiseEventOptions, SendOptions.SendReliable);
    }
    
    private IEnumerator RaceStartSequence(double startTime)
    {
        _raceStartTime = startTime;
        var delta = startTime - PhotonNetwork.Time;
        Debug.Log($"RaceManager: Starting race countdown. Time until race starts: {delta} seconds.");
        var phase = 3;
        var changed = false;
        while (delta > 0)
        { 
            delta = startTime - PhotonNetwork.Time;
            switch (phase)
            {
                case 3:
                    if (delta < 3f)
                    {
                        changed = true;
                    }
                    break;
                case 2:
                    if (delta < 2f)
                    {
                        changed = true;
                    }
                    break;
                case 1:
                    if (delta < 1f)
                    {
                        changed = true;
                    }
                    break;
                case 0:
                    if (delta < 0f)
                    {
                        changed = true;
                    }
                    break;
            }

            if (changed)
            {
                changed = false;
                phase--;
                RaceUIManager.Instance.UpdateStartCountdown(phase);
            }
            yield return null;
        }
        InputHandler.Instance.SetInputEnabled(true);
    }

    #region Photon Events

    public void OnEvent(EventData itemEvent)
    {
        var senderId = itemEvent.Sender;
        // Ignore events sent by the server 
        if(senderId <= 0)
            return;
        var eventCode = itemEvent.Code;
        var data = itemEvent.CustomData as object[];
        switch ((EventType)eventCode)
        {
            // Only for the master client 
            case EventType.PlayerHitCheckpoint:
                if(!PhotonNetwork.IsMasterClient)
                    return;
                OnPlayerHitCheckpoint(senderId, (int)data[0], (double)data[1]);
                break;
            // All clients receive this
            case EventType.PlayerFinishedRace:
                // Handle player finished race event
                var clientID = (int)data[0];
                var finishTime = (double)data[1];
                OnClientFinishedRace(clientID, finishTime);
                break;
            // All but the master client receive this
            case EventType.PlayerWonRace:
                // Handle player won race event
                var winnerPlayerID = (int)data[0];
                OnClientWonRace(winnerPlayerID);
                break;
            // Only for the master client
            case EventType.ItemCollected:
                // Handle item collection event
                break;
            // All clients receive this
            case EventType.StartRace:
                // Handle race start event
                Debug.Log($"RaceManager: Received StartRace event. Race will start at {data} (Now {PhotonNetwork.Time})");
                if(data is { Length: > 0 })
                    StartCoroutine(nameof(RaceStartSequence), data[0]);
                break;
            case EventType.PlayerListUpdated:
                // Handle player list update event
                // Update the player data in the DataManager with the received data
                var playerId = (int)data[0];
                var playerData = DataManager.Instance.GetPlayerData(playerId);
                if (playerData == null)
                    break;
                playerData.previousCheckpointIndex = (int)data[1];
                playerData.previousCheckpointHitTime = (double)data[2];
                playerData.lapsElapsed = (int)data[3];
                DataManager.Instance.UpdatePlayerData(playerData);
                // Send event to any subscribers to update the player positions
                PlayerPositionUpdatedEvent?.Invoke();
                break;
        }
        //var eventType = itemEvent.eventType;
        //var playerId = itemEvent.playerID;
        //var hitItemID = itemEvent.hitItemID;
        //var eventTime = itemEvent.timestamp;
    }

    private void OnClientFinishedRace(int playerId, double finishTime)
    {
        PlayerFinishedRaceEvent?.Invoke(playerId, GetPlayerName(playerId), finishTime);
    }
    
    // Is called on all clients when a player finishes the race. If the winner is the local player
    // the game will display a victory message. If the winner is another player, the game will display a message indicating who won.
    private void OnClientWonRace(int playerId)
    {
        if(playerId == PhotonNetwork.LocalPlayer.ActorNumber)
        {
            Debug.Log("RaceManager: You have finished the race!");
            PlayerWonRaceEvent?.Invoke();
        }
        else
        {
            var winnerName = GetPlayerName(playerId);
            Debug.Log($"RaceManager: Player {winnerName} (ID: {playerId}) has finished the race!");
        }
    }
    #endregion
    #region Master Client Responsibilities
    // This method is called when the first event of a player crossing the finish line is received.
    // It announces the winner to all players in the room.
    // Delay the announcement to ensure that all players that are close to the finish line have had a chance to report
    // their finish time.
    private void AnnounceFinish()
    {
        // 1. Check which players have finished the race
        var finishedPlayers = DataManager.Instance.GetAllPlayersData().FindAll(p => p.isFinished);
        // If no players have finished the race, return
        if (!finishedPlayers.Any())
            return;
        // 2. Check which player has the lowest finish time. The player with the lowest finish time is the winner.
        var winner = finishedPlayers.OrderBy(p => p.finishTime).First();
        // 3. Send a message to all players in the room announcing the winner. 
        var raiseEventOptions = new RaiseEventOptions { Receivers = ReceiverGroup.All };
        var eventData = new object[] {winner.playerID};
        PhotonNetwork.RaiseEvent((byte)EventType.PlayerWonRace, eventData, raiseEventOptions, SendOptions.SendReliable);
        _isWinnerAnnounced = true;
    }
    
    public void OnPhotonMasterClientSwitched(Player newMasterClient)
    {
        Debug.Log($"RaceManager: Master client switched to {newMasterClient.NickName} (ID: {newMasterClient.UserId})");
        // Handle master client switch if needed
        if(!PhotonNetwork.IsMasterClient)
            return; 
        // Take over any responsibilities that the previous master client had, such as managing race state, etc.
    }

    // This method is called only on the master client when a player hits a checkpoint.
    private void OnPlayerHitCheckpoint(int playerId, int checkpointIndex, double timestamp)
    {
        // 1. Get the player's data from the DataManager
        var playerData = DataManager.Instance.GetPlayerData(playerId);
        if (playerData == null)
        {
            Debug.Log("RaceManager: Player data not found for player ID: " + playerId);
            return;
        }
        Debug.Log($"Player {playerData.userName} hit checkpoint {checkpointIndex}.");
        // 3. Update the player's checkpoint index and laps elapsed (if applicable) in the DataManager
        // If the checkpoint index is 0, it means the player has crossed the finish line and completed a lap
        // Check if the player has completed the required number of checkpoints to complete a lap 
        if (checkpointIndex == 0)
        {
            if (playerData.previousCheckpointIndex == checkpointsCount)
            {
                playerData.lapsElapsed++;
                LapsUpdatedEvent?.Invoke(playerData.lapsElapsed, raceLaps);
            }
            playerData.previousCheckpointIndex = 0;     // Reset the previous checkpoint index to 0 for the next lap
            if (playerData.lapsElapsed < raceLaps) 
                return;
            // Take the timestamp and save it to the player's data to record the finish time
            playerData.previousCheckpointHitTime = timestamp;
            playerData.finishTime = timestamp;
            DataManager.Instance.UpdatePlayerData(playerData);
            SendPlayerDataUpdate(playerData);
            // Tell all players that this player has finished the race by sending a PlayerFinishedRace event
            var raiseEventOptions = new RaiseEventOptions { Receivers = ReceiverGroup.All };
            var eventData = new object[] {playerId, timestamp};
            PhotonNetwork.RaiseEvent((byte)EventType.PlayerFinishedRace, eventData, raiseEventOptions, SendOptions.SendReliable);
            // 5. Check if this player is the winner
            // Add a delay before announcing the player as the winner to ensure that all players that are close to the finish line
            // have had a chance to report their finish time. This is to avoid a situation where a player finishes the race but is not recognized as the winner because another player reported their finish time first.
            // If the winner has already been announced, do not announce again
            if(_winnerAnnounceDelayStarted)
                return;
            _winnerAnnounceDelayStarted = true;
            if(!_isWinnerAnnounced)
                Invoke(nameof(AnnounceFinish), .5f);
        }
        // Check that the checkpoint index is 1 greater than the previous checkpoint index to avoid cheating
        else if (playerData.previousCheckpointIndex + 1 == checkpointIndex)
        {
            playerData.previousCheckpointIndex = checkpointIndex;
            DataManager.Instance.UpdatePlayerData(playerData);
            SendPlayerDataUpdate(playerData);
            PlayerPositionUpdatedEvent?.Invoke();
        }
        // 4. Optional: Notify the UI to update the player's progress in the race
    }
    
    // Master client sends the updated player's data to all clients in the room.
    // This is called when a player hits a checkpoint and their data is updated in the DataManager.
    private static void SendPlayerDataUpdate(UserData playerData)
    {
        var raiseEventOptions = new RaiseEventOptions { Receivers = ReceiverGroup.All };
        // Create the event data
        var eventData = new object[] {playerData.playerID, 
            playerData.previousCheckpointIndex, 
            playerData.previousCheckpointHitTime,
            playerData.lapsElapsed
        };
        PhotonNetwork.RaiseEvent((byte)EventType.PlayerListUpdated, eventData, raiseEventOptions, SendOptions.SendUnreliable);
    }
    
    // This method is called when local player hits a checkpoint. It sends an event to the master client with the checkpoint index and the current timestamp.
    public void PlayerHitCheckpoint(string playerName, int checkpointIndex)
    {
        // Only the local player should send the event to avoid duplicate events being sent by all clients
        if(playerName != PhotonNetwork.NickName)
            return;
        // Send an event to the master-client that a player has hit a checkpoint
        var eventTimestamp = PhotonNetwork.Time;
        var raiseEventOptions = new RaiseEventOptions { Receivers = ReceiverGroup.MasterClient };
        var eventData = new object[] {checkpointIndex, eventTimestamp };
        PhotonNetwork.RaiseEvent((byte)EventType.PlayerHitCheckpoint, eventData, raiseEventOptions, SendOptions.SendReliable);
    }

    private static string GetPlayerName(int playerID)
    {
        var player = PhotonNetwork.CurrentRoom.GetPlayer(playerID);
        return player != null ? player.NickName : "Unknown Player";
    }

    public int GetLocalPlayerId()
    {
        return PhotonNetwork.LocalPlayer.ActorNumber;
    }
    #endregion
    private void CountCheckpoints()
    {
        var checkpoints = FindObjectsByType<Checkpoint>();
        checkpointsCount = checkpoints.Length - 1; // Subtract 1 to exclude the finish line checkpoint
    }
    
    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if(stream.IsWriting)
        {
            // Send data to other players
            // Send race start time to other
            // Send finish line crossing events to other players
            // Push item pickup effects to the player who picked up the item first
        }
        else
        {
            // Receive data from other players
            // Receive other players' finish line crossing events and update race state accordingly
            // Receive other players' events regarding item pickups and usage, and update race state accordingly
        }
    }

    public void SetGamePaused(bool paused)
    {
        if(paused)
        {
            Time.timeScale = 0f;
        }
        else
        {
            Time.timeScale = 1f;
        }
    }
    
    private void OnEnable()
    {
        PhotonNetwork.AddCallbackTarget(this);
        Debug.Log("RaceManager added as callback target for Photon events.");
    }

    private void OnDisable()
    {
        PhotonNetwork.RemoveCallbackTarget(this);
        Debug.Log("RaceManager removed as callback target for Photon events.");
    }
    // Input system callbacks
    public void OnQuit()
    {
        var isPaused = Time.timeScale > 0.5f;
        // Pause the game and show the quit confirmation panel
        RaceUIManager.Instance.ShowQuitVerifyPanel(isPaused);
        InputHandler.Instance.SetInputEnabled(!isPaused);
    }
}
