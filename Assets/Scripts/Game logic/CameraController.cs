using Car;
using Unity.Cinemachine;
using UnityEngine;

namespace Game_logic
{
    public class CameraController : MonoBehaviour
    {
        enum CameraState
        {
            StartCamera,
            SideviewCamera,
            PlayerOutsideCamera,
            FinishCamera
        }
        [Header("Cinemachine Cameras")]
        [SerializeField] private CinemachineBrain cinemachineBrain;
        [SerializeField] private CinemachineCamera startCamera;
        [SerializeField] private CinemachineCamera sideviewCamera;
    
        [Header("Camera settings")]
        [SerializeField] private float finishCameraRotationSpeed = 1f;
        //[SerializeField] private CinemachineCamera PlayerOutsideCamera;
    
        [SerializeField] private CameraState currentCameraState;
    
        // Privates 
        private bool _isPlayerSet;
        private CinemachineCamera _drivingCamera;
        private CinemachineCamera _finishCamera;
        private float _finishCameraRotation;
        private CinemachineOrbitalFollow _finishCameraOrbitalFollow;
        private void Start()
        {
            currentCameraState = CameraState.StartCamera;
            startCamera.Priority = 10;
            sideviewCamera.Priority = 5;
            RaceManager.Instance.PlayerFinishedRaceEvent += OnPlayerFinishedRace;
        }
        private void Update()
        {
            if(cinemachineBrain.IsBlending)
                return;
            if (!_drivingCamera)
                return;
            switch (currentCameraState)
            {
                case CameraState.StartCamera:
                    currentCameraState = CameraState.SideviewCamera;
                    startCamera.Priority = 0;
                    sideviewCamera.Priority = 10;
                    break;
                case CameraState.SideviewCamera:
                    if(!_isPlayerSet)
                        break;
                    currentCameraState = CameraState.PlayerOutsideCamera;
                    startCamera.Priority = 0;
                    _drivingCamera.Priority = 10;
                    break;
                case CameraState.PlayerOutsideCamera:
                    // Do nothing, stay on the PlayerOutsideCamera
                    break;
                case CameraState.FinishCamera:
                    _drivingCamera.Priority = 0;
                    _finishCamera.Priority = 10;
                    if (_finishCameraOrbitalFollow)
                    {
                        _finishCameraOrbitalFollow.HorizontalAxis.Value += finishCameraRotationSpeed * Time.deltaTime * finishCameraRotationSpeed;
                        if(_finishCameraRotation >= 180f)
                            _finishCameraRotation = -180f;
                    }
                    break;
            }
        }
    
        private void OnPlayerFinishedRace(int playerId, string playerName, double finishTime)
        {
            if(!_isPlayerSet)
                return;
            currentCameraState = CameraState.FinishCamera;
            _finishCamera.Priority = 10;
            _drivingCamera.Priority = 0;
        }
        public void SetLocalPlayer(CarController player)
        {
            _drivingCamera = player.GetDrivingCamera();
            _finishCamera = player.GetFinishCamera();
            _finishCameraOrbitalFollow = _finishCamera.GetComponent<CinemachineOrbitalFollow>();
            _drivingCamera.Priority = 0;
            _finishCamera.Priority = 0;
            _isPlayerSet = true;
        }
    
    }
}
