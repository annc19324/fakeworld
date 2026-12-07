using FakeWorld.Core;
using FakeWorld.Input;
using UnityEngine;

namespace FakeWorld.Player
{
    /// <summary>
    /// Smooth stylized third-person orbital camera with mouse/gamepad/touch orbit, scroll zoom,
    /// SphereCast wall collision avoidance, and gentle NPC dialogue framing.
    /// </summary>
    public sealed class ThirdPersonCameraController : MonoBehaviour
    {
        [Header("Orbit Settings")]
        [SerializeField] private Vector3 pivotOffset = new Vector3(0f, 1.48f, 0f);
        [SerializeField] private float defaultDistance = 6.8f;
        [SerializeField] private float minDistance = 3.8f;
        [SerializeField] private float maxDistance = 12.5f;
        [SerializeField] private float minPitch = -8f;
        [SerializeField] private float maxPitch = 60f;
        [SerializeField] private float followSmoothTime = 0.08f;
        [SerializeField] private float collisionRadius = 0.28f;

        private Transform _target;
        private PlayerInputReader _input;
        private Transform _dialogueFocusTarget;

        private float _yaw = 18f;
        private float _pitch = 22f;
        private float _targetDistance;
        private float _currentDistance;
        private Vector3 _smoothedPivot;
        private Vector3 _pivotVelocity;

        private void Awake()
        {
            _targetDistance = defaultDistance;
            _currentDistance = defaultDistance;
        }

        public void Initialize(Transform followTarget, PlayerInputReader inputReader, float initialYaw = 18f)
        {
            _target = followTarget;
            _input = inputReader;
            _yaw = initialYaw;
            _pitch = 20f;
            _targetDistance = defaultDistance;
            _currentDistance = defaultDistance;

            if (_target != null)
            {
                _smoothedPivot = _target.position + pivotOffset;
            }
        }

        public void SetTarget(Transform followTarget)
        {
            _target = followTarget;
            if (_target != null)
            {
                _smoothedPivot = _target.position + pivotOffset;
            }
        }

        public void SetDialogueFocus(Transform npcTransform)
        {
            _dialogueFocusTarget = npcTransform;
        }

        private void LateUpdate()
        {
            if (_target == null)
            {
                return;
            }

            bool modalOpen = FakeWorldGameManager.Instance != null && FakeWorldGameManager.Instance.IsUiModalOpen;

            if (_dialogueFocusTarget != null)
            {
                FrameDialogueConversation();
                return;
            }

            if (_input != null && !modalOpen)
            {
                float sens = GameSessionConfig.MouseSensitivity;
                Vector2 look = _input.LookInput;
                _yaw += look.x * 1.65f * sens;
                _pitch = Mathf.Clamp(_pitch - look.y * 1.25f * sens, minPitch, maxPitch);

                if (Mathf.Abs(_input.ZoomDelta) > 0.001f)
                {
                    _targetDistance = Mathf.Clamp(_targetDistance - _input.ZoomDelta * 3.0f, minDistance, maxDistance);
                }
            }

            Vector3 desiredPivot = _target.position + pivotOffset;
            _smoothedPivot = Vector3.SmoothDamp(_smoothedPivot, desiredPivot, ref _pivotVelocity, followSmoothTime);

            Quaternion orbitRot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 desiredDir = orbitRot * Vector3.back;
            float safeDistance = ComputeCollisionSafeDistance(_smoothedPivot, desiredDir, _targetDistance);
            _currentDistance = Mathf.Lerp(_currentDistance, safeDistance, 14f * Time.deltaTime);

            Vector3 camPos = _smoothedPivot + desiredDir * _currentDistance;
            camPos.y = Mathf.Max(camPos.y, 0.55f);

            transform.position = camPos;
            transform.LookAt(_smoothedPivot + Vector3.up * 0.12f);
        }

        private void FrameDialogueConversation()
        {
            Vector3 playerHead = _target.position + Vector3.up * 1.45f;
            Vector3 npcHead = _dialogueFocusTarget.position + Vector3.up * 1.45f;
            Vector3 midpoint = (playerHead + npcHead) * 0.5f;

            Vector3 toNpc = (npcHead - playerHead);
            toNpc.y = 0f;
            if (toNpc.sqrMagnitude < 0.01f)
            {
                toNpc = _target.forward;
            }

            toNpc.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, toNpc).normalized;
            Vector3 desiredPos = midpoint - toNpc * 3.2f + side * 1.85f + Vector3.up * 0.75f;
            desiredPos.y = Mathf.Max(desiredPos.y, 1.15f);

            transform.position = Vector3.Lerp(transform.position, desiredPos, 6f * Time.deltaTime);
            Quaternion lookRot = Quaternion.LookRotation((midpoint - transform.position).normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, 7f * Time.deltaTime);
        }

        private float ComputeCollisionSafeDistance(Vector3 origin, Vector3 direction, float desiredDist)
        {
            RaycastHit[] hits = Physics.SphereCastAll(origin, collisionRadius, direction, desiredDist, ~0, QueryTriggerInteraction.Ignore);
            float nearest = desiredDist;

            for (int i = 0; i < hits.Length; i++)
            {
                Transform hitTransform = hits[i].transform;
                if (hitTransform == _target || hitTransform.IsChildOf(_target))
                {
                    continue;
                }

                if (hits[i].collider.isTrigger)
                {
                    continue;
                }

                float candidate = Mathf.Max(1.35f, hits[i].distance - 0.15f);
                if (candidate < nearest)
                {
                    nearest = candidate;
                }
            }

            return nearest;
        }
    }
}
