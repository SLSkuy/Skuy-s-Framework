using BehaviorDesigner.Runtime;
using BehaviorDesigner.Runtime.Tasks;
using Framework;
using UnityEngine;
using Tooltip = BehaviorDesigner.Runtime.Tasks.TooltipAttribute;

namespace GamePlay.BattleSystem.BehaviourTreeNode
{
    /// <summary>
    /// 分段静止观察或八向移动，直到目标离开徘徊范围或主树中断
    /// </summary>
    public class CombatStrafeAction : EnemyBaseActionNode
    {
        [Tooltip("连续超距多少秒后交还主树")] public SharedFloat exitDelay = 2f;
        
        [Tooltip("该距离内强制后退")] public SharedFloat closeDistance = 1.5f;
        [Tooltip("退至该距离后恢复徘徊")] public SharedFloat retreatEndDistance = 2.5f;
        [Tooltip("超过该距离时向前靠近")] public SharedFloat approachDistance = 4f;
        [Tooltip("超过该距离时停步并开始退出计时")] public SharedFloat exitDistance = 8f;
        
        [Tooltip("每段移动的最短和最长秒数")] public SharedVector2 moveDuration = new Vector2(1.5f, 2f);
        [Tooltip("静止观察的最短和最长秒数")] public SharedVector2 pauseDuration = new Vector2(3f, 5f);
        
        [Tooltip("每次决策选择静止的概率")] public SharedFloat pauseChance = 0.5f;
        [Tooltip("下一次侧移反向的基础概率")] public SharedFloat reverseChance = 0.5f;
        [Tooltip("选中移动后向前的概率")] public SharedFloat forwardChance = 0.25f;
        [Tooltip("选中移动后向后的概率")] public SharedFloat backwardChance = 0.15f;

        private const float BLOCK_INTERVAL = 0.3f;
        private const float RETURN_DISTANCE = 2f;
        
        private bool _previousFocus;
        private bool _approaching;
        private bool _avoidingObstacle;
        
        private int _sameSideCount;
        private float _side;
        
        private Vector3 _startPosition;
        private Vector2 _direction;
        private float _remaining;
        private float _movingTime;

        private bool _retreating;
        private float _exitElapsed;

        public override void OnStart()
        {
            _sameSideCount = 0;
            _avoidingObstacle = false;
            _retreating = false;
            _exitElapsed = 0f;
            _previousFocus = Character.IsFocus();
            Character.SetFocus(true);
            BeginSegment(Vector2.zero, 0f);
        }

        public override TaskStatus OnUpdate()
        {
            if (!Character.IsTargetValid()) return TaskStatus.Failure;

            float distance = Mathf.Sqrt(Character.GetTargetPlanarDistanceSquared());
            float deltaTime = Global.Get<BattleManager>().TickDeltaTime;
            if (distance > exitDistance.Value)
            {
                Character.StopMove();
                return WaitForExit(deltaTime);
            }

            _exitElapsed = 0f;
            _remaining -= deltaTime;
            if (ShouldRetreat(distance))
            {
                UpdateRetreat(deltaTime);
            }
            else
            {
                UpdateSegment(distance, deltaTime);
            }

            if (_direction == Vector2.zero) Character.StopMove();
            else Character.MoveInFocus(_direction);
            return TaskStatus.Running;
        }

        public override void OnEnd()
        {
            Character.StopMove();
            Character.SetFocus(_previousFocus && Character.IsTargetValid());
        }

        private TaskStatus WaitForExit(float deltaTime)
        {
            if (_exitElapsed == 0f)
            {
                _retreating = false;
                _avoidingObstacle = false;
                BeginSegment(Vector2.zero, 0f);
            }

            _exitElapsed += deltaTime;
            return _exitElapsed >= exitDelay.Value || Mathf.Approximately(_exitElapsed, exitDelay.Value) ? TaskStatus.Success : TaskStatus.Running;
        }

        private bool ShouldRetreat(float distance)
        {
            bool retreat = _retreating ? distance < retreatEndDistance.Value : distance <= closeDistance.Value;
            if (_retreating != retreat)
            {
                _retreating = retreat;
                _avoidingObstacle = false;
                BeginSegment(Vector2.zero, 0f);
            }

            return retreat;
        }

        private void UpdateRetreat(float deltaTime)
        {
            if (_direction == Vector2.zero)
            {
                if (_remaining <= 0f) BeginSegment(Vector2.down, float.PositiveInfinity);
                return;
            }

            // 后方受阻先停步，稍后只重试后退，不进入随机侧移。
            if (CheckBlocked(deltaTime)) BeginSegment(Vector2.zero, BLOCK_INTERVAL);
        }

        private void UpdateSegment(float distance, float deltaTime)
        {
            // 提前一小步结束试探，避免自己退过外沿后马上折返。
            float step = Context.Config.movementConfig.walkSpeed * deltaTime;
            float stopDistance = _approaching
                ? Mathf.Clamp(RETURN_DISTANCE, closeDistance.Value, approachDistance.Value)
                : closeDistance.Value;
            if ((_direction.y > 0f && distance <= stopDistance + step) ||
                (_direction.y < 0f && distance >= approachDistance.Value - step))
            {
                BeginPause();
            }

            if (_direction != Vector2.zero && CheckBlocked(deltaTime))
            {
                if (_direction.x != 0f && !_avoidingObstacle)
                {
                    _side = -_side;
                    _sameSideCount = 1;
                    _avoidingObstacle = true;
                    BeginMove(Vector2.right * _side);
                }
                else
                {
                    BeginPause();
                    _avoidingObstacle = true;
                }
                return;
            }

            if (_avoidingObstacle && _remaining > 0f) return;
            _avoidingObstacle = false;
            if (distance > approachDistance.Value && !_approaching)
            {
                BeginSegment(Vector2.up, float.PositiveInfinity);
                _approaching = true;
            }
            else if (_remaining <= 0f)
            {
                ChooseSegment(distance, step);
            }
        }

        private void ChooseSegment(float distance, float step)
        {
            if (Random.value < pauseChance.Value)
            {
                BeginPause();
                return;
            }

            // 前后概率以本次已选中移动为条件。
            float roll = Random.value;
            if (distance > closeDistance.Value + step && roll < forwardChance.Value)
            {
                BeginMove(Vector2.up);
                return;
            }

            if (distance < approachDistance.Value - step &&
                roll >= forwardChance.Value && roll < forwardChance.Value + backwardChance.Value)
            {
                BeginMove(Vector2.down);
                return;
            }

            if (_sameSideCount == 0)
            {
                _side = Random.value < 0.5f ? -1f : 1f;
            }
            else if (Random.value < 1f - Mathf.Pow(1f - Mathf.Clamp01(reverseChance.Value), _sameSideCount))
            {
                _side = -_side;
                _sameSideCount = 0;
            }

            _sameSideCount++;
            // 左右沿用反向概率，纵向在距离允许时可选前斜或后斜。
            int forward = Random.Range(-1, 2);
            if ((forward > 0 && distance <= closeDistance.Value + step) ||
                (forward < 0 && distance >= approachDistance.Value - step))
            {
                forward = 0;
            }

            BeginMove(new Vector2(_side, forward).normalized);
        }

        private void BeginMove(Vector2 direction)
        {
            BeginSegment(direction, Random.Range(moveDuration.Value.x, moveDuration.Value.y));
        }

        private void BeginPause()
        {
            BeginSegment(Vector2.zero, Random.Range(pauseDuration.Value.x, pauseDuration.Value.y));
        }

        private void BeginSegment(Vector2 direction, float duration)
        {
            _direction = direction;
            _remaining = duration;
            _movingTime = 0f;
            _approaching = false;
        }

        /// <summary>
        /// 检测当前是否被障碍阻塞移动
        /// </summary>
        private bool CheckBlocked(float deltaTime)
        {
            Vector3 position = Character.transform.position;
            if (_movingTime == 0f) _startPosition = position;
            _movingTime += deltaTime;
            if (_movingTime < BLOCK_INTERVAL) return false;

            Vector3 offset = position - _startPosition;
            offset.y = 0f;
            float minimumProgress = Context.DesiredSpeed * _movingTime * 0.2f;
            _movingTime = 0f;
            if (offset.sqrMagnitude < minimumProgress * minimumProgress) return true;

            _avoidingObstacle = false;
            return false;
        }
    }
}
