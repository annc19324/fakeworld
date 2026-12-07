using UnityEngine;

namespace FakeWorld.Player
{
    /// <summary>
    /// Shared interaction contract implemented by NPCs, festival lanterns, quest boards,
    /// and future Phase 4 shops, doors, and vehicles.
    /// </summary>
    public interface IInteractable
    {
        string InteractionPrompt { get; }
        Vector3 InteractionPosition { get; }
        bool CanInteract(Transform interactor);
        void Interact(Transform interactor);
    }
}
