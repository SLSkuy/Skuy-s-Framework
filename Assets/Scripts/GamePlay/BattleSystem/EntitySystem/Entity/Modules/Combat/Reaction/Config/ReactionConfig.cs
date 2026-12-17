using System;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    [Serializable]
    public class ReactionConfig
    {
        [Header("出生动画")] 
        public uint birth;
        
        [Header("死亡动画")] 
        public uint death;

        [Header("轻击受击动画")] 
        public uint hurtFront;
        public uint hurtBack;
        public uint hurtLeft;
        public uint hurtRight;
        
        [Header("重击受击动画")]
        public uint launchFront;
        public uint launchBack;
        public uint launchLeft;
        public uint launchRight;
    }
}