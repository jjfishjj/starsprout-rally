using UnityEngine;

namespace StarSproutRally
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class KartController : MonoBehaviour
    {
        public string RacerName = "Racer";
        public Color RacerColor = Color.white;
        public bool IsPlayer;
        public ItemType HeldItem { get; set; }
        public float Speed => currentForwardSpeed;
        public float RaceProgress { get; set; }
        public int Lap { get; set; }
        public int NextCheckpoint { get; set; }
        public int Place { get; set; }
        public bool Finished { get; set; }
        public int ItemsCollected { get; set; }
        public int ItemsUsed { get; private set; }
        public bool ShieldActive => shieldTime > 0f;
        public bool IsBoosting => boostTime > 0f;
        public bool IsDrifting => wasDrifting;
        public float DriftCharge01 => Mathf.Clamp01(driftCharge / 1.5f);
        public Vector3 RespawnPosition => respawnPosition;
        public Quaternion RespawnRotation => respawnRotation;

        const float DriftMinSpeed = 8f;
        const float DriftMinSteer = .25f;
        const float DriftSideSpeedRatio = .32f;
        const float MaxDriftSideSpeed = 7f;
        const float DriftSideAcceleration = 12f;
        const float SideSpeedRecovery = 22f;

        Rigidbody body;
        IKartDriver driver;
        float boostTime, spinTime, shieldTime, driftCharge;
        float currentForwardSpeed, currentSideSpeed;
        float stuckTime;
        bool wasDrifting;
        Vector3 respawnPosition;
        Quaternion respawnRotation;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.mass = 180f;
            body.centerOfMass = new Vector3(0, -.45f, 0);
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.isKinematic = true;
            body.useGravity = false;
            respawnPosition = transform.position;
            respawnRotation = transform.rotation;
        }

        void Start()
        {
            ResolveDriver();
        }

        void FixedUpdate()
        {
            if (!RaceManager.Instance || RaceManager.Instance.State != RaceState.Racing || Finished) return;
            if (driver == null && !ResolveDriver()) return;
            if (!HasFiniteState()) { Respawn(); return; }
            var input = driver.ReadInput(this);
            if (input.Reset || transform.position.y < -2f) { Respawn(); return; }
            if (input.UseItem) UseHeldItem();
            if (spinTime > 0)
            {
                spinTime -= Time.fixedDeltaTime;
                body.MoveRotation(body.rotation * Quaternion.Euler(0f, 600f * Time.fixedDeltaTime, 0f));
                currentForwardSpeed *= .96f;
                return;
            }

            float forwardSpeed = Speed;
            float maxSpeed = boostTime > 0 ? 31f : 23f;
            if (boostTime > 0) boostTime -= Time.fixedDeltaTime;
            if (shieldTime > 0) shieldTime -= Time.fixedDeltaTime;
            float targetSpeed = input.Brake ? 0f : (input.Throttle >= 0f ? input.Throttle * maxSpeed : input.Throttle * 8f);
            float acceleration = Mathf.Abs(targetSpeed) > Mathf.Abs(forwardSpeed) ? 18f : 28f;
            currentForwardSpeed = Mathf.MoveTowards(forwardSpeed, targetSpeed, acceleration * Time.fixedDeltaTime);
            bool drifting = input.Drift && Mathf.Abs(input.Steer) > DriftMinSteer && currentForwardSpeed > DriftMinSpeed;
            float targetSideSpeed = 0f;
            if (drifting)
            {
                float steerAmount = Mathf.InverseLerp(DriftMinSteer, .75f, Mathf.Abs(input.Steer));
                float maxSideSpeed = Mathf.Min(currentForwardSpeed * DriftSideSpeedRatio, MaxDriftSideSpeed);
                targetSideSpeed = -Mathf.Sign(input.Steer) * maxSideSpeed * steerAmount;
            }
            float sideAcceleration = drifting ? DriftSideAcceleration : SideSpeedRecovery;
            currentSideSpeed = Mathf.MoveTowards(currentSideSpeed, targetSideSpeed, sideAcceleration * Time.fixedDeltaTime);

            float steerSpeed = 95f * Mathf.Clamp01(Mathf.Abs(currentForwardSpeed) / 4f);
            float driftMultiplier = drifting ? 1.15f : 1f;
            float direction = Mathf.Approximately(currentForwardSpeed, 0f) ? 1f : Mathf.Sign(currentForwardSpeed);
            Quaternion nextRotation = body.rotation * Quaternion.Euler(0f, input.Steer * steerSpeed * driftMultiplier * direction * Time.fixedDeltaTime, 0f);
            Vector3 planarVelocity = nextRotation * Vector3.forward * currentForwardSpeed + nextRotation * Vector3.right * currentSideSpeed;
            body.MoveRotation(nextRotation);
            body.MovePosition(body.position + planarVelocity * Time.fixedDeltaTime);

            if (Mathf.Abs(currentForwardSpeed) < .7f && input.Throttle > .5f) stuckTime += Time.fixedDeltaTime;
            else stuckTime = 0f;
            if (stuckTime > 3.5f) { Respawn(); return; }

            if (drifting) driftCharge = Mathf.Min(1.5f, driftCharge + Time.fixedDeltaTime);
            if (wasDrifting && !drifting && driftCharge > .35f) Boost(.35f + driftCharge * .55f);
            if (!drifting) driftCharge = 0;
            wasDrifting = drifting;
        }

        public void Boost(float seconds)
        {
            boostTime = Mathf.Max(boostTime, seconds);
            currentForwardSpeed += 5f;
        }

        public bool HasFiniteState()
        {
            Quaternion rotation = transform.rotation;
            return IsFinite(transform.position.x) && IsFinite(transform.position.y) && IsFinite(transform.position.z)
                && IsFinite(rotation.x) && IsFinite(rotation.y) && IsFinite(rotation.z) && IsFinite(rotation.w);
        }

        static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        bool ResolveDriver()
        {
            driver = GetComponent<IKartDriver>();
            if (driver == null) Debug.LogError($"{name} 沒有可用的駕駛輸入元件。", this);
            return driver != null;
        }

        public void SetRespawn(Vector3 position, Quaternion rotation)
        {
            respawnPosition = position + Vector3.up * .8f;
            respawnRotation = rotation;
        }

        public void Respawn()
        {
            body.position = respawnPosition;
            body.rotation = respawnRotation;
            currentForwardSpeed = 0f;
            currentSideSpeed = 0f;
            spinTime = 0f;
            stuckTime = 0f;
            if (RaceManager.Instance != null) RaceManager.Instance.ResetTrackedPosition(this);
        }
        public void Hit()
        {
            if (shieldTime > 0) { shieldTime = 0; return; }
            spinTime = 1.1f; currentForwardSpeed *= .45f;
        }
        public void Shield(float seconds) => shieldTime = Mathf.Max(shieldTime, seconds);

        void UseHeldItem()
        {
            var item = HeldItem; HeldItem = ItemType.None;
            if (item != ItemType.None) ItemsUsed++;
            switch (item)
            {
                case ItemType.Boost: Boost(1.8f); break;
                case ItemType.Shield: Shield(6f); break;
                case ItemType.Pulse: ItemProjectile.Spawn(this, true); break;
                case ItemType.Mine: ItemProjectile.Spawn(this, false); break;
            }
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = shieldTime > 0 ? Color.cyan : Color.clear;
            Gizmos.DrawWireSphere(transform.position, 1.5f);
        }
    }
}
