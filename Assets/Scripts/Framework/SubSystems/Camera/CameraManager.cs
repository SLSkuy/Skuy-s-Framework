using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

namespace Framework
{
    /// <summary>
    /// 摄像机管理器，管理当前玩家摄像机状态
    /// </summary>
    public class CameraManager : SubSystemBase
    {
        private readonly Dictionary<GameCameraState, CameraEntry> _cameraMap = new();
        private GameCameraState _currentState;
        private Transform _cameraRoot;
        private bool _hasInitializedState;

        #region 属性
        public override int Priority => (int)SubSystemPriority.CameraManager;
        public Camera MainCamera => Camera.main;
        #endregion
        
        public override void Init()
        {
            _cameraRoot = new GameObject("[CameraRoot]").transform;
            Object.DontDestroyOnLoad(_cameraRoot);
            
            // 读取摄像机配置
            CameraConfig config = CameraConfig.Instance;
            foreach (var entry in config.cameras)
            {
                GameObject obj = Object.Instantiate(entry.camera.gameObject, _cameraRoot);
                CinemachineCamera cam = obj.GetComponent<CinemachineCamera>();
                
                CameraEntry runtimeEntry = new()
                {
                    state = entry.state,
                    camera = cam,
                };

                _cameraMap.Add(entry.state, runtimeEntry);
            }
            
            SwitchTo(GameCameraState.Normal);
        }
        
        /// <summary>
        /// 设置指定状态摄像机的注视目标
        /// </summary>
        public void SetLookAt(GameCameraState state, Transform target)
        {
            _cameraMap[state].camera.LookAt = target;
        }

        public void SetFollow(Transform target)
        {
            foreach (var entry in _cameraMap.Values)
            {
                entry.camera.Follow = target;
            }
        }

        /// <summary>
        /// 切换摄像机状态
        /// </summary>
        /// <param name="state">摄像机目标状态</param>
        public void SwitchTo(GameCameraState state)
        {
            if (_currentState == state && _hasInitializedState) return;
            _hasInitializedState = true;
            
            if (!_cameraMap.ContainsKey(state))
            {
                Debug.LogWarning($"[CameraManager] Camera state {state} not found!");
                return;
            }

            _currentState = state;

            foreach (var entry in _cameraMap.Values)
                entry.camera.Priority = 0;

            _cameraMap[state].camera.Priority = 1;
            Debug.Log($"[CameraManager] 切换到 {state}");
        }
        
        public override void Destroy()
        {
            if (_cameraRoot)
            {
                Object.Destroy(_cameraRoot.gameObject);
            }

            _hasInitializedState = false;
            _cameraMap.Clear();
        }
    }
}
