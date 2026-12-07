using System;
using FakeWorld.Core;
using FakeWorld.Player;
using UnityEngine;

namespace FakeWorld.World
{
    /// <summary>
    /// Area trigger marking a Vietnamese city landmark for discovery rewards and VisitLocation quests.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class LandmarkTrigger : MonoBehaviour
    {
        [SerializeField] private string landmarkId;
        [SerializeField] private string landmarkDisplayName;

        public static event Action<string, string> OnLandmarkVisited;

        public string LandmarkId => landmarkId;
        public string LandmarkDisplayName => landmarkDisplayName;

        public void Initialize(string id, string displayName, Vector3 triggerSize)
        {
            landmarkId = id;
            landmarkDisplayName = displayName;

            BoxCollider box = GetComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = triggerSize;
        }

        private void OnTriggerEnter(Collider other)
        {
            ThirdPersonPlayerController player = other.GetComponentInParent<ThirdPersonPlayerController>();
            if (player == null || !player.ControlEnabled)
            {
                return;
            }

            if (FakeWorldGameManager.Instance != null)
            {
                FakeWorldGameManager.Instance.RegisterLandmarkDiscovery(landmarkId, landmarkDisplayName);
            }

            OnLandmarkVisited?.Invoke(landmarkId, landmarkDisplayName);
        }
    }
}
