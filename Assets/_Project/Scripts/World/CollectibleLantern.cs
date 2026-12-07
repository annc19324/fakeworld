using System;
using FakeWorld.Core;
using FakeWorld.Player;
using UnityEngine;

namespace FakeWorld.World
{
    /// <summary>
    /// Interactive Hanoi festival lantern pedestal used in Chu Minh's quest and free exploration.
    /// </summary>
    public sealed class CollectibleLantern : MonoBehaviour, IInteractable
    {
        [SerializeField] private string collectibleId = "festival_lantern";
        [SerializeField] private string displayTitle = "Festival Lantern";

        public static event Action<string, CollectibleLantern> OnLanternActivated;

        public bool IsLit { get; private set; }
        public string InteractionPrompt => IsLit ? string.Empty : $"[E] Light {displayTitle}";
        public Vector3 InteractionPosition => transform.position + Vector3.up * 1.1f;

        [SerializeField] private Transform lanternOrb;
        [SerializeField] private Renderer orbRenderer;
        [SerializeField] private Light glowLight;
        [SerializeField] private float baseOrbY = 1.48f;

        private void Awake()
        {
            if (lanternOrb == null)
            {
                lanternOrb = transform.Find("LanternOrb");
            }
            if (orbRenderer == null && lanternOrb != null)
            {
                orbRenderer = lanternOrb.GetComponent<Renderer>();
            }
            if (glowLight == null)
            {
                glowLight = GetComponentInChildren<Light>(true);
            }
            if (lanternOrb != null)
            {
                baseOrbY = lanternOrb.localPosition.y;
            }
        }

        public void Initialize(string id, string title, Transform orbTransform, Renderer orbMatRenderer, Light pointLight)
        {
            collectibleId = id;
            displayTitle = title;
            lanternOrb = orbTransform;
            orbRenderer = orbMatRenderer;
            glowLight = pointLight;
            if (lanternOrb != null)
            {
                baseOrbY = lanternOrb.localPosition.y;
            }

            ApplyVisualState(false);
        }

        public bool CanInteract(Transform interactor)
        {
            return !IsLit;
        }

        public void Interact(Transform interactor)
        {
            if (IsLit)
            {
                return;
            }

            IsLit = true;
            ApplyVisualState(true);

            if (FakeWorldGameManager.Instance != null)
            {
                FakeWorldGameManager.Instance.GrantRewards(20, 15, $"Lit {displayTitle}");
            }

            OnLanternActivated?.Invoke(collectibleId, this);
        }

        private void Update()
        {
            if (lanternOrb == null)
            {
                return;
            }

            float bobSpeed = IsLit ? 3.2f : 1.8f;
            float bobAmp = IsLit ? 0.10f : 0.05f;
            Vector3 p = lanternOrb.localPosition;
            p.y = baseOrbY + Mathf.Sin(Time.time * bobSpeed + transform.position.x) * bobAmp;
            lanternOrb.localPosition = p;
            lanternOrb.Rotate(Vector3.up, (IsLit ? 65f : 22f) * Time.deltaTime, Space.Self);
        }

        private void ApplyVisualState(bool lit)
        {
            if (orbRenderer != null)
            {
                orbRenderer.sharedMaterial = lit
                    ? StylizedMaterialFactory.GetEmissive(new Color(1.0f, 0.42f, 0.16f), new Color(1.0f, 0.72f, 0.22f), 2.5f)
                    : StylizedMaterialFactory.GetColor(new Color(0.95f, 0.85f, 0.72f), 0.25f);
            }

            if (glowLight != null)
            {
                glowLight.enabled = lit;
                glowLight.intensity = lit ? 3.2f : 0f;
            }
        }
    }
}
