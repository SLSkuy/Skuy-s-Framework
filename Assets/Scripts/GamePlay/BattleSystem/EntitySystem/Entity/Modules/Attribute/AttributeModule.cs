using System;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    /// <summary>
    /// 实体属性组件，记录实体属性（攻击/防御/生命等），提供伤害/治疗等接口
    /// </summary>
    public class AttributeModule : EntitySnapshotModuleBase<AttributeSnapshot>
    {
        private bool _isDied;
        
        private float _hp;
        private float _mp;
        private float _atk;
        private float _def;
        
        #region 属性
        public override ModuleType Type => ModuleType.Heath;

        public bool IsDied => _isDied;

        /// <summary>最大生命值</summary>
        public float MaxHp => Config.attributeConfig.hp;
        public float CurrentHp => _hp;
        public float HpPercent => _hp / MaxHp;
        
        /// <summary>最大法力值</summary>
        public float MaxMp => Config.attributeConfig.mp;
        public float CurrentMp => _mp;
        public float MpPercent => _hp / MaxMp;
        
        public float CurrentAtk => _atk;
        
        public float CurrentDef => _def;
        #endregion

        #region 事件
        /// <summary>实体生命值清空</summary>
        public event Action OnHealthEmpty;
        /// <summary>实体受伤</summary>
        public event Action<DamageResult> OnDamage;
        #endregion

        #region 生命管理

        public void Damage(AttributeModule attacker)
        {
            // 已死亡实体不再接收伤害
            if (_isDied) return;
            
            // TODO: 后续考虑添加伤害类型
            DamageResult damageResult = AttributeUtils.CalculateDamageResult(attacker, this);
            
            // 输出伤害结果
            Debug.Log(damageResult);
            
            _hp -= damageResult.appliedDamage;
            OnDamage?.Invoke(damageResult);

            if (damageResult.fatalDamage)
            {
                _hp = 0;
                _isDied = true;
                OnHealthEmpty?.Invoke();
            }
        }

        public void Heal(float heal)
        {
            
        }

        #endregion

        #region 快照处理

        public override AttributeSnapshot CaptureSnapshot()
        {
            throw new System.NotImplementedException();
        }

        public override void RestoreSnapshot(in AttributeSnapshot state)
        {
            throw new System.NotImplementedException();
        }

        #endregion

        #region 生命周期

        protected override void OnBound(EntityCharacter target)
        {
            Reset();
        }

        public override void Reset()
        {
            _isDied = false;
            _hp = Config.attributeConfig.hp;
            _mp = Config.attributeConfig.mp;
            _atk = Config.attributeConfig.atk;
            _def = Config.attributeConfig.def;
        }
        
        #endregion
    }
}