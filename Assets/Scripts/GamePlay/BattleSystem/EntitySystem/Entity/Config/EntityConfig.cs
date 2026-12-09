using UnityEngine;

namespace GamePlay.BattleSystem
{
    public abstract class EntityConfig : ScriptableObject
    {
        [Header("基础实体属性")]
        public AttributeConfig attributeConfig = new AttributeConfig();
        
        [Header("基础移动属性")]
        public MovementConfig movementConfig = new MovementConfig();

        [Header("视角控制属性")]
        public ViewConfig viewConfig = new ViewConfig();
        
        [Header("动画属性")]
        public AnimationConfig animationConfig = new AnimationConfig();

        [Header("行为图配置")] 
        public BehaviourConfig behaviourConfig;

        // TODO: 创建独立的战斗配置
        public LayerMask targetLayerMask;
        public float searchRange = 5f;
        public float searchHalfAngle = 90f;
        public float desiredDistance = 0.8f;
        public float stepSpeed = 10f;
    }
}
