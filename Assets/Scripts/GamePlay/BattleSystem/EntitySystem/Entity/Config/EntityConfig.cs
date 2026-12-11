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

        [Header("战斗属性")]
        public CombatConfig combatConfig = new CombatConfig();

        [Header("能力属性")]
        public SkillTable skillTable;
        
        [Header("行为图属性")] 
        public BehaviourConfig behaviourConfig;
    }
}
