using System;
using FakeWorld.Core;
using FakeWorld.Input;
using UnityEngine;

namespace FakeWorld.Player
{
    /// <summary>
    /// Responsive third-person player movement controller using Unity's CharacterController.
    /// Supports camera-relative walk/sprint, jumping with coyote time, emotes, and world boundary clamping.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class ThirdPersonPlayerController : MonoBehaviour
    {
        [Header("Movement Tuning")]
        [SerializeField] private float walkSpeed = 5.2f;
        [SerializeField] private float sprintSpeed = 8.4f;
        [SerializeField] private float jumpHeight = 1.65f;
        [SerializeField] private float gravity = -22.0f;
        [SerializeField] private float rotationSmoothSpeed = 13.0f;
        [SerializeField] private float coyoteTime = 0.12f;

        [Header("City Playable Bounds")]
        [SerializeField] private float cityHalfExtent = 34.5f;

        public bool ControlEnabled { get; set; } = true;
        public float CurrentSpeedNormalized { get; private set; }
        public bool IsGrounded { get; private set; } = true;

        public event Action<int, Vector3> OnEmotePerformed;

        private CharacterController _controller;
        private PlayerInputReader _input;
        private ProceduralCharacterAnimator _animator;
        private Transform _cameraTransform;

        private float _verticalVelocity;
        private float _lastGroundedTime;
        private float _smoothedSpeed;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            ConfigureCharacterController();
            _animator = GetComponent<ProceduralCharacterAnimator>();
        }

        public void Initialize(PlayerInputReader inputReader, Transform cameraTransform)
        {
            _input = inputReader;
            _cameraTransform = cameraTransform;
            if (_animator == null)
            {
                _animator = GetComponent<ProceduralCharacterAnimator>();
            }
        }

        private void ConfigureCharacterController()
        {
            if (_controller == null)
            {
                return;
            }

            _controller.height = 1.74f;
            _controller.radius = 0.34f;
            _controller.center = new Vector3(0f, 0.87f, 0f);
            _controller.slopeLimit = 46f;
            _controller.stepOffset = 0.42f;
            _controller.skinWidth = 0.05f;
        }

        private void Update()
        {
            if (_controller == null || !_controller.enabled)
            {
                return;
            }

            bool modalBlocked = FakeWorldGameManager.Instance != null && FakeWorldGameManager.Instance.IsUiModalOpen;
            if (!ControlEnabled || _input == null || modalBlocked)
            {
                ApplyGravityOnly();
                UpdateAnimatorState(0f);
                return;
            }

            if (_cameraTransform == null && Camera.main != null)
            {
                _cameraTransform = Camera.main.transform;
            }

            // Emotes (1 = Wave, 2 = Cheer, 3 = Dance)
            int emoteSlot = _input.ConsumeEmoteSlot();
            if (emoteSlot > 0)
            {
                TriggerEmote(emoteSlot);
            }

            Vector2 moveInput = _input.MoveInput;
            Vector3 moveDir = ComputeCameraRelativeDirection(moveInput);

            float targetSpeed = moveDir.sqrMagnitude > 0.001f
                ? (_input.IsSprinting ? sprintSpeed : walkSpeed)
                : 0f;

            _smoothedSpeed = Mathf.MoveTowards(_smoothedSpeed, targetSpeed, 28f * Time.deltaTime);

            if (moveDir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSmoothSpeed * Time.deltaTime);
            }

            IsGrounded = _controller.isGrounded;
            if (IsGrounded)
            {
                _lastGroundedTime = Time.time;
                if (_verticalVelocity < 0f)
                {
                    _verticalVelocity = -2.2f;
                }
            }

            bool canCoyoteJump = (Time.time - _lastGroundedTime) <= coyoteTime;
            if (_input.ConsumeJumpPressed() && canCoyoteJump)
            {
                _verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                IsGrounded = false;
                _lastGroundedTime = -10f;
            }

            _verticalVelocity += gravity * Time.deltaTime;

            Vector3 velocity = moveDir * _smoothedSpeed + Vector3.up * _verticalVelocity;
            _controller.Move(velocity * Time.deltaTime);

            ClampWithinCityBounds();

            CurrentSpeedNormalized = Mathf.Clamp01(_smoothedSpeed / sprintSpeed);
            UpdateAnimatorState(CurrentSpeedNormalized);
        }

        public void TriggerEmote(int emoteId)
        {
            if (_animator != null)
            {
                _animator.PlayEmote(emoteId);
            }

            OnEmotePerformed?.Invoke(emoteId, transform.position);
        }

        public void TeleportTo(Vector3 position, float yawDegrees)
        {
            if (_controller != null)
            {
                _controller.enabled = false;
                transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yawDegrees, 0f));
                _controller.enabled = true;
            }
            else
            {
                transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yawDegrees, 0f));
            }

            _verticalVelocity = 0f;
        }

        private Vector3 ComputeCameraRelativeDirection(Vector2 input)
        {
            if (input.sqrMagnitude < 0.001f)
            {
                return Vector3.zero;
            }

            if (_cameraTransform == null)
            {
                return new Vector3(input.x, 0f, input.y).normalized;
            }

            Vector3 camForward = _cameraTransform.forward;
            Vector3 camRight = _cameraTransform.right;
            camForward.y = 0f;
            camRight.y = 0f;
            camForward.Normalize();
            camRight.Normalize();

            Vector3 combined = camForward * input.y + camRight * input.x;
            return combined.sqrMagnitude > 0.0001f ? combined.normalized : Vector3.zero;
        }

        private void ApplyGravityOnly()
        {
            IsGrounded = _controller.isGrounded;
            if (IsGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }

            _verticalVelocity += gravity * Time.deltaTime;
            _controller.Move(Vector3.up * (_verticalVelocity * Time.deltaTime));
            _smoothedSpeed = Mathf.MoveTowards(_smoothedSpeed, 0f, 30f * Time.deltaTime);
            CurrentSpeedNormalized = 0f;
        }

        private void ClampWithinCityBounds()
        {
            Vector3 pos = transform.position;
            bool clamped = false;
            if (pos.x < -cityHalfExtent || pos.x > cityHalfExtent)
            {
                pos.x = Mathf.Clamp(pos.x, -cityHalfExtent, cityHalfExtent);
                clamped = true;
            }
            if (pos.z < -cityHalfExtent || pos.z > cityHalfExtent)
            {
                pos.z = Mathf.Clamp(pos.z, -cityHalfExtent, cityHalfExtent);
                clamped = true;
            }
            if (pos.y < -3f)
            {
                pos = new Vector3(-6f, 0.5f, -18f);
                _verticalVelocity = 0f;
                clamped = true;
            }

            if (clamped)
            {
                _controller.enabled = false;
                transform.position = pos;
                _controller.enabled = true;
            }
        }

        private void UpdateAnimatorState(float normalizedSpeed)
        {
            if (_animator == null)
            {
                return;
            }

            _animator.MoveSpeedNormalized = normalizedSpeed;
            _animator.IsGrounded = IsGrounded;
        }
    }
}
