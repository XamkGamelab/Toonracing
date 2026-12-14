using System.Collections.Generic;
using System.Linq;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    public class RaceUIManager : MonoBehaviour
    {
        [Header("Gui Elements")]
        [SerializeField] private TMP_Text startCountdownText;
        [SerializeField] private GameObject quitVerifyPanel;
        [SerializeField] private Button quitButton;
        [SerializeField] private Button cancelButton;
        [Header("UI Information elements")]
        [SerializeField] private TMP_Text raceTimeText;
        [SerializeField] private TMP_Text lapCountText;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private TMP_Text racePositionsText;
        
        public static RaceUIManager Instance;
        
        // Text fade and scale animation variables
        private float fadeSpeed = 2f;

        private Vector3 scaleMax = new Vector3(5f, 5f, 5f);
        // Start is called once before the first execution of Update after the MonoBehaviour is created
        private void Start()
        {
            if(Instance)
            {
                Destroy(this.gameObject);
                return;
            }
            Instance = this;
            if (startCountdownText)
            {
                startCountdownText.text = "";
                startCountdownText.alpha = 0f;
                startCountdownText.transform.localScale = Vector3.one;
            }
            if(quitButton)
                quitButton.onClick.AddListener(OnQuitButtonClicked);
            if(cancelButton)
                cancelButton.onClick.AddListener(OnCancelButtonClicked);
            if(quitVerifyPanel)
                quitVerifyPanel.SetActive(false);
            if(racePositionsText)
                racePositionsText.text = "";
            if(lapCountText)
                lapCountText.text = "";
            if(raceTimeText)
                raceTimeText.text = $"Time: 0.00 s";
            if(messageText)
                messageText.text = "";
            RaceManager.Instance.RaceTimeUpdatedEvent += OnRaceTimeUpdated;
            RaceManager.Instance.LapsUpdatedEvent += OnLapCountUpdated;
            RaceManager.Instance.PlayerPositionUpdatedEvent += OnPlayerPositionUpdated;
            RaceManager.Instance.PlayerFinishedRaceEvent += OnRaceFinished;
            
        }

        // Update is called once per frame
        private void Update()
        {
            if(startCountdownText)
            {
                startCountdownText.alpha = Mathf.Lerp(startCountdownText.alpha, 0, Time.deltaTime * fadeSpeed);
                startCountdownText.transform.localScale = Vector3.Lerp(startCountdownText.transform.localScale, scaleMax, Time.deltaTime * fadeSpeed);
            }
        }
    
        public void UpdateStartCountdown(int countdown)
        {
            if(!startCountdownText)
                return;
            startCountdownText.text = countdown > 0 ? countdown.ToString() : "GO!";
            startCountdownText.alpha = 1f;
            startCountdownText.transform.localScale = Vector3.one;
        }
        
        private void OnCancelButtonClicked()
        {
            ShowQuitVerifyPanel(false);
        }
        
        public void ShowQuitVerifyPanel(bool show)
        {
            if(quitVerifyPanel)
                quitVerifyPanel.SetActive(show);
        }

        #region  Event callbacks

        private void OnPlayerPositionUpdated()
        {
            if(!racePositionsText)
                return;
            var positionsText = "";
            // Get updated player positins from Datamanager and update the racePositionsText
            var players = DataManager.Instance.GetAllPlayersData();
            // Sort players by their current lap and checkpoint index
            var sortedPlayers = SortPlayersByPosition(players);
            var position = 1;
            foreach (var player in sortedPlayers)
            {
                positionsText += $"{position}. {player.userName}\n";
                position++;
            }
            racePositionsText.text = positionsText;
        }
        
        private static List<UserData> SortPlayersByPosition(List<UserData> players)
        {
            // Sort players by lapsElapsed (descending) and previousCheckpointIndex (descending)
            return players
                .OrderByDescending(p => p.lapsElapsed)
                .ThenByDescending(p => p.previousCheckpointIndex)
                .ThenBy(p => p.previousCheckpointHitTime).ToList();
        }

        private void OnRaceFinished(int playerId, string name, double finishTime)
        {
            if(!messageText)
                return;
            // Handle race finished event
            if(playerId == RaceManager.Instance.GetLocalPlayerId())
            {
                // Show race finished UI only for the local player
                messageText.text = $"FINISHED at {finishTime:F2} seconds!";
            }

        }
        
        private void OnQuitButtonClicked()
        {
            // Handle quit button click
            Debug.Log("Quit button clicked. Returning to main menu...");
            // Load the main menu scene or perform any other necessary actions
            //UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
            #if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
            #else
                Application.Quit();
            #endif
        }
        
        private void OnRaceTimeUpdated(double raceTime)
        {
            if(raceTimeText)
                raceTimeText.text = $"Time: {raceTime:F2}s";
        }
        
        private void OnLapCountUpdated(int currentLap, int lapCount)
        {
            if(lapCountText)
                lapCountText.text = $"Laps: {currentLap}/{lapCount}";
        }
        
        private void OnMessageUpdated(string message)
        {
            if(messageText)
                messageText.text = message;
        }
        #endregion
    }
}
