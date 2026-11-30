namespace YOLO.Praktikum13
{
    public interface IInteractable
    {
        string GetPromptText();
        void Interact(RuntimeHUD hud);
    }
}
