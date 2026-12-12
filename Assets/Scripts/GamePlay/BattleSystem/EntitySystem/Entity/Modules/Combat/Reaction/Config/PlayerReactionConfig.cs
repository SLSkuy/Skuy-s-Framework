using System;
using UnityEngine;

namespace GamePlay.BattleSystem
{
    [Serializable]
    public class PlayerReactionConfig : ReactionConfig
    {
        [Header("落地动画")] 
        public uint lightLand;
        public uint heavyLand;
        public uint launchLand;
    }
}
