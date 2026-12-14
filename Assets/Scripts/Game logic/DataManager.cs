using System;
using System.Collections.Generic;
using System.Reflection;
using Multiplayer;
using UnityEngine;

[Serializable]
public class UserData
{
    public string userName;
    public int playerID;
    public Color playerColor;
    public int previousCheckpointIndex;
    public double previousCheckpointHitTime; // Timestamp of the last checkpoint hit
    public int lapsElapsed;
    public double finishTime;
    public bool isFinished;
    // Add other user data fields as needed
    
    private static readonly FieldInfo[] InstanceFields = typeof(UserData)
        .GetFields(BindingFlags.Public | BindingFlags.Instance);
    
    public UserData(UserData source)
    {
        if(source == null)
            return;
        userName = source.userName;
        playerID = source.playerID;
        playerColor = source.playerColor;
        previousCheckpointIndex = source.previousCheckpointIndex;
        previousCheckpointHitTime = source.previousCheckpointHitTime;
        lapsElapsed = source.lapsElapsed;
        finishTime = source.finishTime;
        isFinished = source.isFinished;
    }

    public UserData()
    {
        
    }
    public UserData Clone()
    {
        return new UserData(this);
    }
    
    public void CopyFieldsFrom(UserData source)
    {
        if (source == null) return;

        foreach (var field in InstanceFields)
        {
            field.SetValue(this, field.GetValue(source));
        }
    }
}

public class DataManager : MonoBehaviour
{
    public static DataManager Instance { get; private set; }
    //private UserData userData;

    [SerializeField] private List<UserData> Players;
    [SerializeField] private List<UserData> RaceResults;
    
    private void Awake()
    {
        // Singleton pattern to ensure only one instance of DataManager exists
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(this.gameObject);
        }
        else if (Instance != null && Instance != this)
        {
            Destroy(this.gameObject);
            return;
        }
    }
    
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        //userData = new UserData();
        Players = new List<UserData>();
        var candJRoom = FindAnyObjectByType<CreateAndJoinRooms>();
        if(candJRoom != null)
        {
            candJRoom.OnPlayerJoinedRoom += AddPlayerData;
        }
    }

    public void SetUserName(int playerId, string userName)
    {
        var player = GetUserData(playerId);
        if (player == null) 
            AddPlayerData(userName, playerId, Color.black); // Default color if not set
        player.userName = userName;
        PlayerPrefs.SetString("UserName", userName);
    }
    
    public void SetUserID(string name, int playerId)
    {
        var player = Players.Find(p => p.userName == name);
        if (player == null)
            return;
        player.playerID = playerId;
    }
    
    public void SetPlayerColor(int playerId, Color color)
    {
        var player = GetUserData(playerId);
        if (player == null) 
            return;
        player.playerColor = color;
        PlayerPrefs.SetString("PlayerColor", ColorUtility.ToHtmlStringRGBA(color));
    }
    
    private UserData GetUserData(int playerId)
    {
        return Players.Find(p => p.playerID == playerId);
    }
    
    public void AddPlayerData(string playerName, int playerId, Color playerColor)
    {
        var user = new UserData
        {
            playerID = playerId,
            userName = playerName,
            playerColor = playerColor,
            previousCheckpointIndex = -1,
            lapsElapsed = 0,
            finishTime = double.MaxValue, // Initialize finish time to a large value
            isFinished = false
        };
        Players.Add(user);
    }
    
    public void UpdatePlayerData(int playerId, int checkpointIndex, int laps)
    {
        // Find the player in the list
        var player = GetPlayerData(playerId);
        // If the player is not found, we can create a new UserData object and add it to the list
        if(player == null)
        {
            return;
        }
        player.previousCheckpointIndex = checkpointIndex;
        player.lapsElapsed = laps;
    }

    public void UpdatePlayerData(UserData data)
    {
        // Find the player in the list
        var player = GetPlayerData(data.playerID);
        if(player == null)
        {
            // If the player is not found, we can create a new UserData object and add it to the list
            Players.Add(data.Clone());
            return;
        }
        player.CopyFieldsFrom(data);
    }

    public UserData GetPlayerData(int playerId)
    {
        return Players.Find(p => p.playerID == playerId);
    }
    
    public void SetFinishTime(int playerId, double finishTime)
    {
        var player = GetUserData(playerId);
        if (player == null) 
            return;
        player.finishTime = finishTime;
        player.isFinished = true;
    }
    public void RemovePlayerData(int playerId)
    {
        Players.RemoveAll(player => player.playerID == playerId);
    }

    public void ClearOthersPlayerData()
    {
        Players.Clear();
    }
    
    public List<UserData> GetAllPlayersData()
    {
        return Players;
    }
    
    public int GetFinishedAmount()
    {
        return Players.FindAll(p => p.isFinished).Count;
    }
}
