using UnityEngine;

namespace GamePlay.BattleSystem
{
    public abstract class EntityConfig : ScriptableObject
    {
#if UNITY_EDITOR
        [HideInInspector] public GameObject previewPrefab;
#endif

        [Header("基础实体属性")]
        public AttributeConfig attributeConfig = new AttributeConfig();
        
        [Header("基础移动属性")]
        public MovementConfig movementConfig = new MovementConfig();

        [Header("视角控制属性")]
        public ViewConfig viewConfig = new ViewConfig();
        
        [Header("动画属性")]
        public AnimationConfig animationConfig = new AnimationConfig();

        [Header("战斗属性")]
        public AttackConfig attackConfig = new AttackConfig();

        [Header("能力属性")]
        public SkillTable skillTable;

        public abstract ReactionConfig Reaction { get; }
    }

    public abstract class EntityConfigBase<TReaction> : EntityConfig where TReaction : ReactionConfig, new()
    {
        [Header("被动行为属性")]
        public TReaction reactionConfig = new TReaction();

        public override ReactionConfig Reaction => reactionConfig;
    }
}
