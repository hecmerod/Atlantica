using System.Collections.Generic;

public class Batallion
{
    public List<Character> Characters { get; private set; }

    public Batallion(List<Character> characters) 
        => Characters = characters;    
}