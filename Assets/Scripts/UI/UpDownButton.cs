using System;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Utils;
using SF = UnityEngine.SerializeField;

namespace UI
{
    [RequireComponent(typeof(Image), typeof(RectTransform))]
    public class UpDownButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SF] private bool shouldAlphaHit = true;
        [SF] private float hitThreshold = 0.05f;
        [SF] private Color tintColor = Color.gray5;
        
        private RectTransform _buttonRectTr;
        private Graphic[] _targetGraphics;
        private Color[] _originalColors;
        
        public event Action EventNoArgs;

        private void Awake()
        {
            if (shouldAlphaHit)
                GetComponent<Image>().alphaHitTestMinimumThreshold = hitThreshold;
            
            _buttonRectTr = GetComponent<RectTransform>();
            _targetGraphics = GetComponentsInChildren<Graphic>(true);
            _originalColors = _targetGraphics.Select(g => g.color).ToArray();
            
            LogRecorder.Write($"{this.name}의 Awake 호출, 캐싱된 Graphic? {_targetGraphics.Length}, 캐싱된 Color? {_originalColors.Length}", this, LogLevel.Info, LogCategory.Lobby);
        }

        private void OnEnable()
        {
            EventNoArgs += () => LogRecorder.Write($"{this.name}의 온클릭", this, LogLevel.Info, LogCategory.Lobby); 
        }

        private void OnDisable()
        {
            EventNoArgs = null;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _buttonRectTr.localScale *= 1.05f;
            
            for (int i = 0; i < _targetGraphics.Length; i++)
                _targetGraphics[i].color = _originalColors[i] * tintColor;
            
            LogRecorder.Write($"{this.name}의 포인터 다운", this, LogLevel.Info, LogCategory.Lobby);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _buttonRectTr.localScale = Vector3.one;
            
            for (int i = 0; i < _targetGraphics.Length; i++)
                _targetGraphics[i].color = _originalColors[i];

            GameObject curTargetOfPointer = eventData.pointerCurrentRaycast.gameObject;
            
            LogRecorder.Write($"{this.name}의 포인터 업, 최상단 오브젝트? {curTargetOfPointer?.name}", this, LogLevel.Info, LogCategory.Lobby);
            
            if (curTargetOfPointer == this.gameObject) 
                EventNoArgs?.Invoke();
            
        }
    }
}
