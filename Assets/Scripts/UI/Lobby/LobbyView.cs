using System;
using UnityEngine;
using SF = UnityEngine.SerializeField;

namespace UI.Lobby
{
    public class LobbyView : MonoBehaviour
    {
        [SF] private Button duoBattleBtn;
        [SF] private Button battleRoyaleBtn;
        [SF] private Button rankBtn;
        [SF] private Button battleItemBtn;
        [SF] private Button charactersBtn;

        [SF] private LobbyBroker broker;
        
        private void OnEnable()
        {
            AddListeners();
        }
        
        private void AddListeners()
        {
            rankBtn.PressEvent += () => broker.PopUp(PopContents.Rank);
            battleItemBtn.PressEvent += () => broker.PopUp(PopContents.BattleItem);
            charactersBtn.PressEvent += () => broker.PopUp(PopContents.Character);
        }
    }
}