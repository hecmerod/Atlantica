using UnityEngine;

public class CharacterController : MonoBehaviour
{
    public Character Character { get; private set; }
    public int Row { get; private set; }
    public int Column { get; private set; }

    public void Setup(Character character, int row, int column)
    {
        Character = character;
        Row = row;
        Column = column;
    }
}
