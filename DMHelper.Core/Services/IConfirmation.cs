namespace DMHelper.Core.Services;

public interface IConfirmation
{
    bool Ask(string title, string question);
}
