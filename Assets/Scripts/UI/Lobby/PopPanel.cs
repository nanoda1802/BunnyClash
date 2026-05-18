using System;
using System.Collections.Generic;
using UnityEngine;
using Utils;
using SF = UnityEngine.SerializeField;

namespace UI.Lobby
{
    [RequireComponent(typeof(CanvasGroup))]
    public class PopPanel : MonoBehaviour
    {
        [SF] private Button popBg;

        private CanvasGroup _popGroup;
        
        private readonly Dictionary<PopContents, IPop> _popMap = new ();
        private readonly Stack<IPop> _popLayer = new ();
        
        private bool HasActivePop => _popLayer.Count > 0;
        
        private void Awake()
        {
            _popGroup = GetComponent<CanvasGroup>();
            var pops = GetComponentsInChildren<IPop>(true);
            LogRecorder.Write($"감지된 IPop : {pops.Length}", this, LogLevel.Info, LogCategory.Lobby);
            
            foreach (var pop in pops)
            {
                if (pop.Contents == PopContents.None) continue;
                _popMap.Add(pop.Contents, pop);
                LogRecorder.Write($"PopMap에 {pop.Contents} 추가", this, LogLevel.Info, LogCategory.Lobby);
            }
        }

        private void Start()
        {
            for (int i = 0; i < this.transform.childCount; i++)
            {
                var child = this.transform.GetChild(i);
                child.gameObject.SetActive(false);
            }
        }

        public void PopUp(PopContents popType)
        {
            bool hasTargetPop = _popMap.TryGetValue(popType, out var pop);
            if (hasTargetPop == false) return; 
            
            if (HasActivePop == false) Activate();
            
            _popLayer.Push(pop);
            pop.CloseBtn.PressEvent += PopDown;
            pop.Up();
        }

        public void PopDown()
        {
            bool hasTargetPop = _popLayer.TryPop(out var pop);
            if (hasTargetPop == false) return;
            
            pop.Down();
            
            if (HasActivePop == false)
                Deactivate();  
        }

        private void Activate()
        {
            _popGroup.alpha = 1;
            _popGroup.blocksRaycasts = _popGroup.interactable = true;
                
            popBg.gameObject.SetActive(true);
            popBg.PressEvent += Deactivate;
            
            BlurToggle.SetBlur(true);
        }

        private void Deactivate()
        {
            while (_popLayer.Count > 0)
            {
                bool hasTargetPop = _popLayer.TryPop(out var pop);
                if (hasTargetPop == false) continue;
            
                pop.Down();
            }
            
            _popGroup.alpha = 0;
            _popGroup.blocksRaycasts = _popGroup.interactable = false;
            
            popBg.gameObject.SetActive(false);
            popBg.PressEvent -= Deactivate;
            
            BlurToggle.SetBlur(false);    
        }
    }
}