namespace NetPresence.Services.Input;

public interface IInputPermission
{
    bool IsGranted();
    void OpenSettings();
}
