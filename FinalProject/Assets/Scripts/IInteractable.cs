/// <summary>
/// Interface for any interactive object in the scene that responds to the player's raycast interaction.
/// Attach a MonoBehaviour implementing this interface to an object (or its parent) with a Collider.
/// </summary>
public interface IInteractable
{
    /// <summary>
    /// Called when the player aims at this object within range and presses the interact key (E).
    /// </summary>
    void Interact();

    /// <summary>
    /// Returns the prompt message displayed on the HUD while the player aims at this object.
    /// </summary>
    string GetPromptText();
}
