using System;
using UnityEngine;
using SF = UnityEngine.SerializeField;

namespace UI
{
    public enum ButtonType
    {
        UpDown,
        Click
    }
    
    [Serializable]
    public struct ButtonSettings
    {
        public ButtonType PerformType;
        public bool ShouldAlphaHit;
        public float AlphaHitThreshold;
        public Color TintColor;
    }
}