namespace Wordys.Core
{
    /// <summary>
    /// Result for one letter of a guess. Order matters: a higher value is a
    /// better hint, so keyboard keys only ever upgrade their state.
    /// </summary>
    public enum LetterState
    {
        None = 0,
        NotInWord = 1,
        WrongPlace = 2,
        Correct = 3
    }
}
