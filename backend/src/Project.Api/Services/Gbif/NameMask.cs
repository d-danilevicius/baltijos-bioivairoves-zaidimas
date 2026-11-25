namespace Project.Api.Services;

public static class NameMask
{
    private const char Hidden = '_';

    // VT-033: the first letter of every word is kept and the letters 2, 5, 8... of a word are replaced by "_";
    // spaces and other characters stay, so the same name always gives the same result
    public static string Hide(string name)
    {
        var index = 0;
        var result = new char[name.Length];

        for (var i = 0; i < name.Length; i++)
        {
            var character = name[i];
            if (character == ' ')
            {
                index = 0;
            }
            else if (char.IsLetter(character))
            {
                result[i] = index % 3 == 1 ? Hidden : character;
                index++;
                continue;
            }

            result[i] = character;
        }

        return new string(result);
    }
}
