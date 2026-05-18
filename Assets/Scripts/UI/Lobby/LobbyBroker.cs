using UnityEngine;
using SF = UnityEngine.SerializeField;

namespace UI.Lobby
{
    public class LobbyBroker : MonoBehaviour
    {
        [SF] private PopPanel popPanel;
        
        public void PopUp(PopContents popType)
        {
            popPanel.PopUp(popType);
        }
    }
}