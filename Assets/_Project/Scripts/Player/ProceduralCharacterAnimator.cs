using FakeWorld.Core;
using UnityEngine;

namespace FakeWorld.Player
{
    /// <summary>
    /// Expressive procedural cartoon animation driver for both player avatars (Solo & Multiplayer) and NPCs.
    /// Designed so rigged Animator assets can be swapped in during Phase 2 without changing controllers.
    /// </summary>
    public sealed class ProceduralCharacterAnimator : MonoBehaviour
    {
        public float MoveSpeedNormalized { get; set; }
        public bool IsGrounded { get; set; } = true;
        public int ActiveEmoteId { get; private set; }
        public bool IsTalking { get; set; }

        private CharacterVisualRig _rig;
        private float _walkCycle;
        private float _emoteTimer;
        private float _baseTorsoY = 0.88f;

        private void Awake()
        {
            BindRig(GetComponent<CharacterVisualRig>());
        }

        public void BindRig(CharacterVisualRig rig)
        {
            _rig = rig;
            if (_rig != null && _rig.TorsoPivot != null)
            {
                _baseTorsoY = _rig.TorsoPivot.localPosition.y;
            }
        }

        public void PlayEmote(int emoteId, float duration = 2.4f)
        {
            ActiveEmoteId = emoteId;
            _emoteTimer = emoteId > 0 ? duration : 0f;
        }

        public void SetNetworkEmote(int emoteId)
        {
            if (ActiveEmoteId != emoteId)
            {
                ActiveEmoteId = emoteId;
                _emoteTimer = emoteId > 0 ? 2.4f : 0f;
            }
        }

        private void Update()
        {
            if (_rig == null)
            {
                _rig = GetComponent<CharacterVisualRig>();
                if (_rig == null)
                {
                    return;
                }
            }

            if (_emoteTimer > 0f)
            {
                _emoteTimer -= Time.deltaTime;
                if (_emoteTimer <= 0f)
                {
                    ActiveEmoteId = 0;
                }
            }

            float dt = Time.deltaTime;
            float t = Time.time;
            float speed = Mathf.Clamp01(MoveSpeedNormalized);

            if (speed > 0.05f && IsGrounded)
            {
                _walkCycle += dt * Mathf.Lerp(7f, 13.5f, speed);
            }

            // Target local rotations for limbs
            Quaternion targetLeftLeg = Quaternion.identity;
            Quaternion targetRightLeg = Quaternion.identity;
            Quaternion targetLeftArm = Quaternion.Euler(0f, 0f, 8f);
            Quaternion targetRightArm = Quaternion.Euler(0f, 0f, -8f);
            Quaternion targetHead = Quaternion.identity;
            Vector3 targetTorsoPos = new Vector3(0f, _baseTorsoY, 0f);
            Quaternion targetTorsoRot = Quaternion.identity;

            if (!IsGrounded)
            {
                // Cute mid-air jump pose
                targetLeftLeg = Quaternion.Euler(28f, 0f, 0f);
                targetRightLeg = Quaternion.Euler(-22f, 0f, 0f);
                targetLeftArm = Quaternion.Euler(-35f, 0f, 32f);
                targetRightArm = Quaternion.Euler(-35f, 0f, -32f);
                targetTorsoPos.y = _baseTorsoY + 0.04f;
            }
            else if (speed > 0.05f)
            {
                // Bouncy stylized walk / sprint cycle
                float swing = Mathf.Sin(_walkCycle) * Mathf.Lerp(26f, 52f, speed);
                float bounce = Mathf.Abs(Mathf.Cos(_walkCycle)) * Mathf.Lerp(0.03f, 0.075f, speed);
                targetLeftLeg = Quaternion.Euler(swing, 0f, 0f);
                targetRightLeg = Quaternion.Euler(-swing, 0f, 0f);
                targetLeftArm = Quaternion.Euler(-swing * 0.85f, 0f, 10f);
                targetRightArm = Quaternion.Euler(swing * 0.85f, 0f, -10f);
                targetTorsoPos.y = _baseTorsoY + bounce;
                targetTorsoRot = Quaternion.Euler(speed * 7f, 0f, Mathf.Sin(_walkCycle) * 3.5f);
            }
            else
            {
                // Gentle idle breathing
                float breathe = Mathf.Sin(t * 2.4f);
                targetTorsoPos.y = _baseTorsoY + breathe * 0.018f;
                targetHead = Quaternion.Euler(breathe * 2.5f, Mathf.Sin(t * 0.9f) * 4f, 0f);
            }

            if (IsTalking)
            {
                float nod = Mathf.Sin(t * 6.5f) * 7f;
                targetHead = Quaternion.Euler(nod, 0f, Mathf.Sin(t * 3.2f) * 4f);
                targetRightArm = Quaternion.Euler(-42f + Mathf.Sin(t * 5f) * 10f, 0f, -18f);
            }

            // Emote overrides: 1 = Wave, 2 = Cheer, 3 = Dance
            if (ActiveEmoteId == 1)
            {
                float wave = Mathf.Sin(t * 14f) * 26f;
                targetRightArm = Quaternion.Euler(-150f, 0f, -22f + wave);
                targetHead = Quaternion.Euler(-6f, 0f, Mathf.Sin(t * 7f) * 8f);
            }
            else if (ActiveEmoteId == 2)
            {
                float hop = Mathf.Abs(Mathf.Sin(t * 9f)) * 0.14f;
                targetTorsoPos.y = _baseTorsoY + hop;
                targetLeftArm = Quaternion.Euler(-158f, 0f, 22f + Mathf.Sin(t * 12f) * 14f);
                targetRightArm = Quaternion.Euler(-158f, 0f, -22f - Mathf.Sin(t * 12f) * 14f);
                targetHead = Quaternion.Euler(-10f, 0f, 0f);
            }
            else if (ActiveEmoteId == 3)
            {
                float groove = Mathf.Sin(t * 10f);
                targetTorsoPos.y = _baseTorsoY + Mathf.Abs(groove) * 0.09f;
                targetTorsoRot = Quaternion.Euler(0f, groove * 16f, groove * 9f);
                targetLeftArm = Quaternion.Euler(-70f + groove * 35f, 0f, 35f);
                targetRightArm = Quaternion.Euler(-70f - groove * 35f, 0f, -35f);
                targetLeftLeg = Quaternion.Euler(groove * 20f, 0f, 0f);
                targetRightLeg = Quaternion.Euler(-groove * 20f, 0f, 0f);
            }

            float lerpRate = 14f * dt;
            if (_rig.TorsoPivot != null)
            {
                _rig.TorsoPivot.localPosition = Vector3.Lerp(_rig.TorsoPivot.localPosition, targetTorsoPos, lerpRate);
                _rig.TorsoPivot.localRotation = Quaternion.Slerp(_rig.TorsoPivot.localRotation, targetTorsoRot, lerpRate);
            }

            if (_rig.HeadPivot != null) _rig.HeadPivot.localRotation = Quaternion.Slerp(_rig.HeadPivot.localRotation, targetHead, lerpRate);
            if (_rig.LeftArmPivot != null) _rig.LeftArmPivot.localRotation = Quaternion.Slerp(_rig.LeftArmPivot.localRotation, targetLeftArm, lerpRate);
            if (_rig.RightArmPivot != null) _rig.RightArmPivot.localRotation = Quaternion.Slerp(_rig.RightArmPivot.localRotation, targetRightArm, lerpRate);
            if (_rig.LeftLegPivot != null) _rig.LeftLegPivot.localRotation = Quaternion.Slerp(_rig.LeftLegPivot.localRotation, targetLeftLeg, lerpRate);
            if (_rig.RightLegPivot != null) _rig.RightLegPivot.localRotation = Quaternion.Slerp(_rig.RightLegPivot.localRotation, targetRightLeg, lerpRate);
        }
    }
}
