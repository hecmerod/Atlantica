public static class BatallionHelpers
{
    public static BatallionMemberSO FindMember(BatallionSO batallion, Character character)
    {
        if (batallion?.Members == null || character == null)
        {
            return null;
        }

        foreach (BatallionMemberSO member in batallion.Members)
        {
            if (member?.Character != null && member.Character.Id == character.Id)
            {
                return member;
            }
        }

        return null;
    }

    public static BatallionMemberSO FindMember(BatallionSO batallion, int row, int column)
    {
        if (batallion?.Members == null)
        {
            return null;
        }

        foreach (BatallionMemberSO member in batallion.Members)
        {
            if (member.Row == row && member.Column == column)
            {
                return member;
            }
        }

        return null;
    }
}
