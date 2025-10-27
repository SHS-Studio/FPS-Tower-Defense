// Copyright 2021, Infima Games. All Rights Reserved.

using System.Collections;
using System.Linq;
using UnityEngine;

namespace InfimaGames.LowPolyShooterPack
{
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class Movement : MovementBehaviour
    {
        #region ENUMS
        public enum MovementState
        {
            Grounded,
            Jumping,
            Falling
        }
        #endregion

        #region SERIALIZED FIELDS

        [Header("Audio Clips")]
        [SerializeField] private AudioClip audioClipWalking;
        [SerializeField] private AudioClip audioClipRunning;

        [Header("Speeds")]
        [SerializeField] private float speedWalking = 5.0f;
        [SerializeField] private float speedRunning = 9.0f;

        [Header("Jump Settings")]
        [SerializeField] private float jumpForce = 10f;
        [SerializeField] private float jumpPadForce = 15f;
        [SerializeField] private float apexThreshold = 0.5f;
        [SerializeField] private float directionalBoost = 6f;

        [Header("Custom Gravity Settings")]
        [SerializeField] private float baseGravity = -9.81f;
        [SerializeField] private float fallGravityMultiplier = 2.5f;
        [SerializeField] private float lowJumpGravityMultiplier = 1.5f;
        [SerializeField] private float apexGravityMultiplier = 0.5f;

        #endregion

        #region PRIVATE FIELDS

        private Rigidbody rigidBody;
        private CapsuleCollider capsule;
        private AudioSource audioSource;
        private CharacterBehaviour playerCharacter;
        private WeaponBehaviour equippedWeapon;

        private readonly RaycastHit[] groundHits = new RaycastHit[8];

        private bool grounded;
        private bool isJumping;

        public MovementState currentState = MovementState.Grounded;

        private Vector3 Velocity
        {
            get => rigidBody.linearVelocity;
            set => rigidBody.linearVelocity = value;
        }

        #endregion

        #region UNITY METHODS

        protected override void Awake()
        {
            playerCharacter = ServiceLocator.Current.Get<IGameModeService>().GetPlayerCharacter();
        }

        protected override void Start()
        {
            rigidBody = GetComponent<Rigidbody>();
            rigidBody.constraints = RigidbodyConstraints.FreezeRotation;

            capsule = GetComponent<CapsuleCollider>();
            audioSource = GetComponent<AudioSource>();
            audioSource.clip = audioClipWalking;
            audioSource.loop = true;
        }

        private void OnCollisionStay()
        {
            Bounds bounds = capsule.bounds;
            Vector3 extents = bounds.extents;
            float radius = extents.x - 0.01f;

            Physics.SphereCastNonAlloc(bounds.center, radius, Vector3.down,
                groundHits, extents.y - radius * 0.5f, ~0, QueryTriggerInteraction.Ignore);

            if (groundHits.Any(hit => hit.collider != null && hit.collider != capsule))
            {
                grounded = true;
                if (currentState != MovementState.Jumping)
                    currentState = MovementState.Grounded;
            }

            for (int i = 0; i < groundHits.Length; i++)
                groundHits[i] = new RaycastHit();
        }

        protected override void FixedUpdate()
        {
            UpdateState();

            switch (currentState)
            {
                case MovementState.Grounded:
                    MoveCharacter();
                    break;

                case MovementState.Jumping:
                case MovementState.Falling:
                    ApplyCustomGravity();
                    MoveCharacter(); // optional: air control
                    break;
            }

            grounded = false;
        }

        protected override void Update()
        {
            equippedWeapon = playerCharacter.GetInventory().GetEquipped();
            PlayFootstepSounds();
        }

        #endregion

        #region STATE LOGIC

        private void UpdateState()
        {
            if (isJumping && Velocity.y <= 0f)
            {
                isJumping = false;
                currentState = MovementState.Falling;
            }
            else if (!grounded && !isJumping)
            {
                currentState = MovementState.Falling;
            }
            else if (grounded && !isJumping)
            {
                currentState = MovementState.Grounded;
            }
        }

        #endregion

        #region JUMP LOGIC

        /// <summary>
        /// Normal upward jump triggered by player input.
        /// </summary>
        public void Jump()
        {
            if (currentState != MovementState.Grounded)
                return;

            StartCoroutine(NormalJumpRoutine());
        }

        /// <summary>
        /// Directional jump triggered externally (e.g., jump pad or scripted boost).
        /// </summary>
        public void DirectionalJump(Vector3 direction)
        {
            if (currentState == MovementState.Jumping)
                return;

            StartCoroutine(DirectionalJumpRoutine(direction));
        }

        private IEnumerator NormalJumpRoutine()
        {
            isJumping = true;
            grounded = false;
            currentState = MovementState.Jumping;

            // Regular vertical jump
            Vector3 velocity = rigidBody.linearVelocity;
            velocity.y = jumpForce;
            rigidBody.linearVelocity = velocity;

            yield return null;
            yield return new WaitUntil(() => rigidBody.linearVelocity.y <= 0f);
            isJumping = false;
        }

        private IEnumerator DirectionalJumpRoutine(Vector3 direction)
        {
            isJumping = true;
            grounded = false;
            currentState = MovementState.Jumping;

            // Normalize and apply boost
            Vector3 force = direction.normalized * jumpPadForce;
            force += Vector3.up * directionalBoost;
            rigidBody.linearVelocity = force;

            yield return null;
            yield return new WaitUntil(() => rigidBody.linearVelocity.y <= 0f);
            isJumping = false;
        }

        #endregion

        #region MOVEMENT & AUDIO

        private void MoveCharacter()
        {
            Vector2 frameInput = playerCharacter.GetInputMovement();
            Vector3 movement = new Vector3(frameInput.x, 0.0f, frameInput.y);

            movement *= playerCharacter.IsRunning() ? speedRunning : speedWalking;
            movement = transform.TransformDirection(movement);

            Vector3 currentVelocity = rigidBody.linearVelocity;
            rigidBody.linearVelocity = new Vector3(movement.x, currentVelocity.y, movement.z);
        }

        private void ApplyCustomGravity()
        {
            if (grounded) return;

            float gravityMultiplier = 1f;
            float verticalVelocity = rigidBody.linearVelocity.y;

            if (Mathf.Abs(verticalVelocity) < apexThreshold)
                gravityMultiplier = apexGravityMultiplier;
            else if (verticalVelocity > 0f)
                gravityMultiplier = lowJumpGravityMultiplier;
            else if (verticalVelocity < 0f)
                gravityMultiplier = fallGravityMultiplier;

            rigidBody.AddForce(Vector3.up * baseGravity * gravityMultiplier * Time.fixedDeltaTime, ForceMode.VelocityChange);
        }

        private void PlayFootstepSounds()
        {
            if (currentState == MovementState.Grounded && rigidBody.linearVelocity.sqrMagnitude > 0.1f)
            {
                audioSource.clip = playerCharacter.IsRunning() ? audioClipRunning : audioClipWalking;
                if (!audioSource.isPlaying)
                    audioSource.Play();
            }
            else if (audioSource.isPlaying)
                audioSource.Pause();
        }

        #endregion
    }
}
