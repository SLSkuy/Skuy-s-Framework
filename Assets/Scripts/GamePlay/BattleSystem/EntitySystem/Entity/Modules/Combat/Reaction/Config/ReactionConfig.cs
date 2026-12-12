using System;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    [Serializable]
    public class ReactionConfig
    {
        [Header("死亡动画")] 
        public uint death;

        [Header("受击动画")] 
        public uint hurtFront;
        public uint hurtBack;
        public uint hurtLeft;
        public uint hurtRight;
        
        [Header("击飞动画")]
        public uint launchFront;
        public uint launchBack;
        public uint launchLeft;
        public uint launchRight;
    }
}