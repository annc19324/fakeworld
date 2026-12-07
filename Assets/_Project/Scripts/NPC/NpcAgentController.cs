using FakeWorld.Core;
using FakeWorld.Data;
using FakeWorld.Dialogue;
using FakeWorld.Player;
using FakeWorld.Quests;
using FakeWorld.World;
using UnityEngine;

namespace FakeWorld.NPC
{
    /// <summary>
    /// Interactive NPC actor supporting stylized 3D rendering, daily activity schedules,
    /// quest status badges, and live reconfiguration by administrators.
    /// </summary>
    public sealed class NpcAgentController : MonoBehaviour, IInteractable
    {
        public NpcData Data { get; private set; }
        public string CurrentActivityLabel { get; private set; } = "Exploring";

        public string InteractionPrompt => Data != null
            ? $"[E] Talk to {Data.displayName} ({Data.profession})"
            : "[E] Talk";

        public Vector3 InteractionPosition => transform.position + Vector3.up * 1.1f;

        private CharacterVisualRig _rig;
        private ProceduralCharacterAnimator _animator;
        private bool _isTalking;
        private Transform _talkingTarget;
        private Vector3 _scheduleTargetPos;
        private float _idleYaw;
        private string _questMarkerPrefix = string.Empty;

        private void Awake()
        {
            _animator = GetComponent<ProceduralCharacterAnimator>();
            if (_animator == null)
            {
                _animator = gameObject.AddComponent<ProceduralCharacterAnimator>();
            }
        }

        public void Initialize(NpcData data)
        {
            ApplyConfig(data);
            EnsureColliders();
        }

        public void ApplyConfig(NpcData data)
        {
            Data = data;
            if (Data == null)
            {
                return;
            }

            gameObject.name = $"NPC_{Data.id}";
            Vector3 spawn = Data.spawnPosition.ToVector3();
            transform.SetPositionAndRotation(spawn, Quaternion.Euler(0f, Data.spawnYaw, 0f));
            _scheduleTargetPos = spawn;
            _idleYaw = Data.spawnYaw;

            Color labelColor = Data.isCelebritySlot
                ? new Color(1.0f, 0.86f, 0.30f)
                : new Color(0.95f, 0.98f, 1.0f);

            _rig = StylizedCharacterMeshBuilder.BuildAvatar(
                transform,
                Data.appearance,
                BuildOverheadText(),
                labelColor,
                addBackpack: false);

            if (_animator != null)
            {
                _animator.BindRig(_rig);
            }

            gameObject.SetActive(Data.isActive);
            RefreshQuestBadge();
        }

        public void RefreshQuestBadge()
        {
            if (Data == null || _rig == null)
            {
                return;
            }

            _questMarkerPrefix = string.Empty;
            if (QuestManager.Instance != null)
            {
                NpcQuestPromptState state = QuestManager.Instance.GetNpcQuestState(Data.id);
                if (state == NpcQuestPromptState.ReadyToTurnIn)
                {
                    _questMarkerPrefix = "[?] ";
                }
                else if (state == NpcQuestPromptState.AvailableToOffer)
                {
                    _questMarkerPrefix = "[!] ";
                }
            }

            Color labelColor = _questMarkerPrefix == "[?] "
                ? new Color(0.32f, 0.96f, 0.56f)
                : _questMarkerPrefix == "[!] "
                    ? new Color(1.0f, 0.86f, 0.25f)
                    : Data.isCelebritySlot
                        ? new Color(0.55f, 0.88f, 1.0f)
                        : Color.white;

            _rig.SetOverheadText(BuildOverheadText(), labelColor);
        }

        public bool CanInteract(Transform interactor)
        {
            return Data != null && Data.isActive && !_isTalking;
        }

        public void Interact(Transform interactor)
        {
            if (DialogueManager.Instance != null && Data != null)
            {
                DialogueManager.Instance.StartDialogue(this, interactor);
            }
        }

        public void SetTalkingState(bool talking, Transform listener)
        {
            _isTalking = talking;
            _talkingTarget = listener;
            if (_animator != null)
            {
                _animator.IsTalking = talking;
                if (talking)
                {
                    _animator.PlayEmote(1, 1.25f);
                }
            }
        }

        private void Update()
        {
            if (Data == null || !Data.isActive)
            {
                return;
            }

            if (_isTalking && _talkingTarget != null)
            {
                FaceDirection(_talkingTarget.position - transform.position, 10f);
                if (_animator != null)
                {
                    _animator.MoveSpeedNormalized = 0f;
                }
                return;
            }

            EvaluateDailySchedule();

            Vector3 flatOffset = _scheduleTargetPos - transform.position;
            flatOffset.y = 0f;
            float dist = flatOffset.magnitude;

            if (dist > 0.28f)
            {
                Vector3 dir = flatOffset / dist;
                float step = Mathf.Min(dist, 2.25f * Time.deltaTime);
                Vector3 nextPos = transform.position + dir * step;
                nextPos.y = _scheduleTargetPos.y;
                transform.position = nextPos;
                FaceDirection(dir, 7f);

                if (_animator != null)
                {
                    _animator.MoveSpeedNormalized = 0.45f;
                }
            }
            else
            {
                Quaternion idleRot = Quaternion.Euler(0f, _idleYaw, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, idleRot, 4f * Time.deltaTime);
                if (_animator != null)
                {
                    _animator.MoveSpeedNormalized = 0f;
                }
            }
        }

        private void EvaluateDailySchedule()
        {
            if (Data.dailySchedule == null || Data.dailySchedule.Count == 0)
            {
                _scheduleTargetPos = Data.spawnPosition.ToVector3();
                CurrentActivityLabel = Data.profession;
                return;
            }

            float hour = DayNightCycleController.Instance != null
                ? DayNightCycleController.Instance.CurrentHour
                : 10.5f;

            for (int i = 0; i < Data.dailySchedule.Count; i++)
            {
                NpcScheduleEntry entry = Data.dailySchedule[i];
                bool matches = entry.startHour <= entry.endHour
                    ? (hour >= entry.startHour && hour < entry.endHour)
                    : (hour >= entry.startHour || hour < entry.endHour);

                if (matches)
                {
                    _scheduleTargetPos = entry.targetPosition.ToVector3();
                    CurrentActivityLabel = entry.activityName;
                    return;
                }
            }

            _scheduleTargetPos = Data.spawnPosition.ToVector3();
            CurrentActivityLabel = Data.profession;
        }

        private void FaceDirection(Vector3 flatDir, float speed)
        {
            flatDir.y = 0f;
            if (flatDir.sqrMagnitude < 0.001f)
            {
                return;
            }

            Quaternion targetRot = Quaternion.LookRotation(flatDir.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, speed * Time.deltaTime);
        }

        private string BuildOverheadText()
        {
            if (Data == null)
            {
                return string.Empty;
            }

            string star = Data.isCelebritySlot ? "* " : string.Empty;
            return $"{_questMarkerPrefix}{star}{Data.displayName}\n[{Data.titleBadge}]";
        }

        private void EnsureColliders()
        {
            CapsuleCollider body = GetComponent<CapsuleCollider>();
            if (body == null)
            {
                body = gameObject.AddComponent<CapsuleCollider>();
            }
            body.center = new Vector3(0f, 0.9f, 0f);
            body.radius = 0.38f;
            body.height = 1.8f;

            SphereCollider interactTrigger = GetComponent<SphereCollider>();
            if (interactTrigger == null)
            {
                interactTrigger = gameObject.AddComponent<SphereCollider>();
            }
            interactTrigger.isTrigger = true;
            interactTrigger.center = new Vector3(0f, 1.0f, 0f);
            interactTrigger.radius = 1.75f;
        }
    }
}
