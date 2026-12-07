using System;
using FakeWorld.Core;
using FakeWorld.Input;
using UnityEngine;

namespace FakeWorld.Player
{
    /// <summary>
    /// Scans nearby IInteractable objects (NPCs, collectible lanterns, quest boards)
    /// and dispatches player interaction input cleanly.
    /// </summary>
    public sealed class PlayerInteractionScanner : MonoBehaviour
    {
        [SerializeField] private float interactRadius = 3.7f;

        public IInteractable CurrentTarget { get; private set; }
        public event Action<IInteractable> OnTargetChanged;

        private PlayerInputReader _input;
        private readonly Collider[] _overlapBuffer = new Collider[32];

        public void Initialize(PlayerInputReader inputReader)
        {
            _input = inputReader;
        }

        private void Update()
        {
            bool modalOpen = FakeWorldGameManager.Instance != null && FakeWorldGameManager.Instance.IsUiModalOpen;
            if (modalOpen)
            {
                SetCurrentTarget(null);
                return;
            }

            IInteractable nearest = FindNearestInteractable();
            SetCurrentTarget(nearest);

            if (CurrentTarget != null && _input != null && _input.ConsumeInteractPressed())
            {
                CurrentTarget.Interact(transform);
            }
        }

        private IInteractable FindNearestInteractable()
        {
            int hitCount = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up * 0.9f, interactRadius, _overlapBuffer, ~0, QueryTriggerInteraction.Collide);
            IInteractable best = null;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _overlapBuffer[i];
                if (col == null || col.transform == transform || col.transform.IsChildOf(transform))
                {
                    continue;
                }

                IInteractable interactable = col.GetComponentInParent<IInteractable>();
                if (interactable == null || !interactable.CanInteract(transform))
                {
                    continue;
                }

                float dSq = (interactable.InteractionPosition - transform.position).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = interactable;
                }
            }

            return best;
        }

        private void SetCurrentTarget(IInteractable target)
        {
            if (ReferenceEquals(CurrentTarget, target))
            {
                return;
            }

            CurrentTarget = target;
            OnTargetChanged?.Invoke(CurrentTarget);
        }
    }
}
