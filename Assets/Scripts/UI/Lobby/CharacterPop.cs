using UnityEngine;
using SF = UnityEngine.SerializeField;

namespace UI.Lobby
{
    public class CharacterPop : MonoBehaviour, IPop
    {
        [SF] private PopContents contents = PopContents.Character;
        [SF] private Button closeBtn;
        
        public PopContents Contents => contents;
        public Button CloseBtn => closeBtn;
        
        public void Up()
        {
            this.gameObject.SetActive(true);    
        }

        public void Down()
        {
            this.gameObject.SetActive(false);
        }
    }
}