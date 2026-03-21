public interface IInteractable
{
    void Interact();

    bool CanInteract();

    string GetPromptText();
}