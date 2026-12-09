namespace Code.UI.Habitat
{
    /// <summary>필드 클릭이 무엇을 하는가. 기본은 시설 고르기다.</summary>
    public enum HabitatPlayMode
    {
        None = 0,
        Place = 1,
        Move = 2,

        /// <summary>고른 일꾼을 붙일 시설을 누른다.</summary>
        Assign = 3
    }
}
