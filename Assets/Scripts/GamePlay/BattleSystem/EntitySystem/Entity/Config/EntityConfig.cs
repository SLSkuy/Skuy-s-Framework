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

        [Header("装备属性")]
        public EquipmentConfig equipmentConfig = new EquipmentConfig();

        [Header("能力属性")]
        public ActionTable actionTable;

        public abstract ReactionConfig Reaction { get; }

        public abstract AttackConfig Attack { get; }
    }

    public abstract class EntityConfigBase<TReaction, TAttack> : EntityConfig 
        where TReaction : ReactionConfig, new()
        where TAttack : AttackConfig, new()
    {
        [Header("被动行为属性")]
        public TReaction reactionConfig = new TReaction();

        [Header("战斗属性")] 
        public TAttack attackConfig = new TAttack();

        public override ReactionConfig Reaction => reactionConfig;
        public override AttackConfig Attack => attackConfig;
    }
}
