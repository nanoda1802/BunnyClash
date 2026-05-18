namespace UI.Lobby
{
    public enum PopContents 
    {
        None,
        Rank,
        BattleItem,
        Character
    }

    public interface IPop
    {
        public PopContents Contents { get; }
        public Button CloseBtn { get; }
        public void Up();
        public void Down();
    }
}