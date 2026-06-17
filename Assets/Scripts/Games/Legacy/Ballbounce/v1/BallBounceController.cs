#if false
// Legacy archive — Ball Bounce v1 controller (stable). Not compiled.
// See BallBounceGame.cs for restore instructions.

using UnityEngine;

namespace BallBounce
{
    public sealed class BallBounceController : MonoBehaviour
    {
        [SerializeField] private float spawnHeight = 2.2f;
        [SerializeField] private float resetHeight = -5f;
        [SerializeField] private float launchX = 2f;
        [SerializeField] private float launchY = 7f;
        [SerializeField] private float bounciness = 0.9f;
        [SerializeField] private float minJumpImpulse = 4f;
        [SerializeField] private float maxJumpImpulse = 12f;
        [SerializeField] private float chargeToMaxSeconds = 0.8f;
        [SerializeField] private float groundedGraceSeconds = 0.12f;
        [SerializeField] private float moveForce = 18f;
        [SerializeField] private float orbitForce = 6f;

        private Transform ballTransform;
        private Rigidbody ballRigidbody;
        private Renderer ballRenderer;
        private bool running;
        private bool isGrounded;
        private bool isChargingJump;
        private float jumpCharge01;
        private float groundedGraceTimer;
        private float orbitAngle;
        private int launchDirectionSign = 1;

        private void Awake()
        {
            var planeObject = FindBestCandidate(true);
            var ballObject = FindBestCandidate(false);

            if (planeObject == null)
            {
                planeObject = GameObject.CreatePrimitive(PrimitiveType.Plane);
                planeObject.name = "Plane";
                planeObject.transform.SetParent(transform, false);
                planeObject.transform.localPosition = Vector3.zero;
                planeObject.transform.localScale = new Vector3(10f, 1f, 10f);
            }

            if (ballObject == null)
            {
                ballObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                ballObject.name = "Sphere";
                ballObject.transform.SetParent(transform, false);
                ballObject.transform.localPosition = new Vector3(0, spawnHeight, 0);
                ballObject.transform.localScale = Vector3.one * 0.65f;
            }

            ballTransform = ballObject.transform;
            ballRigidbody = ballObject.GetComponent<Rigidbody>();
            if (ballRigidbody == null)
            {
                ballRigidbody = ballObject.AddComponent<Rigidbody>();
            }

            var ballCollider = ballObject.GetComponent<Collider>();
            if (ballCollider == null)
            {
                ballCollider = ballObject.AddComponent<SphereCollider>();
            }

            var planeCollider = planeObject.GetComponent<Collider>();
            if (planeCollider == null)
            {
                planeCollider = planeObject.AddComponent<BoxCollider>();
            }

            ballRigidbody.useGravity = true;
            ballRigidbody.drag = 0f;
            ballRigidbody.angularDrag = 0f;
            ballRigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            ballRigidbody.interpolation = RigidbodyInterpolation.Interpolate;

            var material = new PhysicMaterial("BallBounce")
            {
                bounciness = Mathf.Clamp01(bounciness),
                dynamicFriction = 0f,
                staticFriction = 0f,
                bounceCombine = PhysicMaterialCombine.Maximum,
                frictionCombine = PhysicMaterialCombine.Minimum
            };

            ballCollider.material = material;
            planeCollider.material = material;
            Physics.bounceThreshold = 0f;

            ballRenderer = ballObject.GetComponent<Renderer>();
            if (ballRenderer != null)
            {
                ballRenderer.material.color = Color.red;
            }

            ResetBall();
        }

        public void SetRunning(bool shouldRun)
        {
            running = shouldRun;
            if (running)
            {
                ResetBall();
            }
        }

        public void Tick()
        {
            if (!running || ballTransform == null || ballRigidbody == null) return;

            if (groundedGraceTimer > 0f)
            {
                groundedGraceTimer -= Time.deltaTime;
            }

            HandleMovementInput();
            HandleJumpInput();
            ApplyOrbitForce();

            if (ballTransform.localPosition.y < resetHeight) ResetBall();
        }

        private void HandleMovementInput()
        {
            var moveX = Input.GetAxisRaw("Horizontal");
            var moveZ = Input.GetAxisRaw("Vertical");
            if (Mathf.Abs(moveX) > 0.01f || Mathf.Abs(moveZ) > 0.01f)
            {
                ballRigidbody.AddForce(new Vector3(moveX * moveForce, 0f, moveZ * moveForce), ForceMode.Acceleration);
            }
        }

        private void HandleJumpInput()
        {
            var canJump = isGrounded || groundedGraceTimer > 0f;

            if (Input.GetKeyDown(KeyCode.Space) && canJump)
            {
                isChargingJump = true;
                jumpCharge01 = 0f;
            }

            if (isChargingJump && Input.GetKey(KeyCode.Space))
            {
                jumpCharge01 += Time.deltaTime / Mathf.Max(0.01f, chargeToMaxSeconds);
                jumpCharge01 = Mathf.Clamp01(jumpCharge01);
            }

            if (isChargingJump && Input.GetKeyUp(KeyCode.Space))
            {
                var jumpImpulse = Mathf.Lerp(minJumpImpulse, maxJumpImpulse, jumpCharge01);

                var velocity = ballRigidbody.velocity;
                velocity.y = 0f;
                ballRigidbody.velocity = velocity;
                ballRigidbody.AddForce(Vector3.up * jumpImpulse, ForceMode.Impulse);

                isChargingJump = false;
                jumpCharge01 = 0f;
                isGrounded = false;
                groundedGraceTimer = 0f;

                launchDirectionSign = -launchDirectionSign;
            }
        }

        private void ApplyOrbitForce()
        {
            orbitAngle += Time.deltaTime * 90f;
            var sideDir = Mathf.Sin(orbitAngle * Mathf.Deg2Rad) * launchDirectionSign;
            ballRigidbody.AddForce(new Vector3(sideDir * orbitForce, 0f, 0f), ForceMode.Acceleration);
        }

        private GameObject FindBestCandidate(bool isPlane)
        {
            var transforms = GetComponentsInChildren<Transform>(true);
            foreach (var t in transforms)
            {
                if (t == null || t == transform) continue;
                var lower = t.name.ToLowerInvariant();

                if (isPlane)
                {
                    if (lower.Contains("plane") || lower.Contains("ground") || lower.Contains("floor"))
                        return t.gameObject;
                }
                else
                {
                    if (lower.Contains("sphere") || lower.Contains("ball"))
                        return t.gameObject;
                }
            }

            foreach (var t in transforms)
            {
                if (t == null || t == transform) continue;
                if (isPlane && (t.GetComponent<BoxCollider>() != null || t.GetComponent<MeshCollider>() != null)) return t.gameObject;
                if (!isPlane && t.GetComponent<SphereCollider>() != null) return t.gameObject;
            }

            return null;
        }

        private void ResetBall()
        {
            if (ballTransform == null || ballRigidbody == null) return;

            launchDirectionSign = Random.value > 0.5f ? 1 : -1;
            var randomX = launchX * launchDirectionSign * (0.8f + Random.value * 0.4f);
            ballTransform.localPosition = new Vector3(0f, spawnHeight, 0f);
            ballTransform.localRotation = Quaternion.identity;
            ballRigidbody.velocity = new Vector3(randomX, launchY, 0f);
            ballRigidbody.angularVelocity = Vector3.zero;
            isGrounded = false;
            isChargingJump = false;
            jumpCharge01 = 0f;
            groundedGraceTimer = 0f;
            orbitAngle = Random.value * 360f;
        }

        private void OnCollisionStay(Collision collision)
        {
            if (!running || collision == null)
            {
                return;
            }

            for (var i = 0; i < collision.contactCount; i++)
            {
                var contact = collision.GetContact(i);
                if (contact.normal.y > 0.35f)
                {
                    isGrounded = true;
                    groundedGraceTimer = groundedGraceSeconds;
                    return;
                }
            }
        }

        private void OnCollisionExit(Collision _)
        {
            isGrounded = false;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!running || collision == null)
            {
                return;
            }
            launchDirectionSign = -launchDirectionSign;
        }
    }
}

#endif
