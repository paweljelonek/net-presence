namespace NetPresence.Services.Input;

public interface IInputSimulator
{
    void MoveMouse(int dx, int dy);
    void PressKey();
    void Scroll();
}
