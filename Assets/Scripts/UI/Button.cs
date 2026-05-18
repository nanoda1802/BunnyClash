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
    public class Button : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        [SF] private ButtonSettings settings =  new ButtonSettings() { ShouldAlphaHit = true, AlphaHitThreshold = 0.05f, TintColor = Color.gray7};
        
        private RectTransform _buttonRectTr;
        private Graphic[] _targetGraphics;
        private Color[] _originalColors;
        
        public event Action PressEvent;

        private void Awake()
        {
            if (settings.ShouldAlphaHit)
                GetComponent<Image>().alphaHitTestMinimumThreshold = settings.AlphaHitThreshold;
            
            _buttonRectTr = GetComponent<RectTransform>();
            _targetGraphics = GetComponentsInChildren<Graphic>(true);
            _originalColors = _targetGraphics.Select(g => g.color).ToArray();
        }

        private void OnEnable()
        {
            PressEvent += () => LogRecorder.Write($"{this.name}의 버튼 작동", this, LogLevel.Info, LogCategory.Lobby); 
        }

        private void OnDisable()
        {
            PressEvent = null;
            LogRecorder.Write($"{this.name} 비활성화, 구독자 수 : {PressEvent?.GetInvocationList()}", this, LogLevel.Info, LogCategory.Lobby);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (settings.PerformType != ButtonType.UpDown) return;

            TempTween(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (settings.PerformType != ButtonType.UpDown) return;
            
            TempTween(false);

            GameObject curTargetOfPointer = eventData.pointerCurrentRaycast.gameObject;
            
            LogRecorder.Write($"{this.name}의 포인터 업, 최상단 오브젝트? {curTargetOfPointer?.name}", this, LogLevel.Info, LogCategory.Lobby);
            
            if (curTargetOfPointer == this.gameObject) 
                PressEvent?.Invoke();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (settings.PerformType != ButtonType.Click) return;
            
            GameObject curTargetOfPointer = eventData.pointerCurrentRaycast.gameObject;
            
            if (curTargetOfPointer == this.gameObject) 
                PressEvent?.Invoke();
        }

        private void TempTween(bool isDown)
        {
            if (isDown)
            {
                _buttonRectTr.localScale *= 1.05f;
                for (int i = 0; i < _targetGraphics.Length; i++)
                    _targetGraphics[i].color = _originalColors[i] * settings.TintColor;    
            }
            else
            {
                _buttonRectTr.localScale = Vector3.one;
                for (int i = 0; i < _targetGraphics.Length; i++)
                    _targetGraphics[i].color = _originalColors[i];    
            }
        }
    }
}
