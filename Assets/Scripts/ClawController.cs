using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class ClawController : MonoBehaviour
{
    [Header("Attachment")]
    public Transform player;                 // player transform to parent to (optional)
    public bool attachToPlayer = true;
    public bool worldPositionStays = true;

    [Header("Grabbing")]
    public Transform clawTip;                // origin point for the raycast
    public float reach = 2f;
    public LayerMask grabbableMask;          // assign a "Grabbable" layer mask
    public float jointBreakForce = 1000f;    // break force for the joint
    public float throwForce = 5f;            // applied on release when throwing
    public KeyCode closeKey = KeyCode.E;
    public KeyCode openKey = KeyCode.Q;

    [Header("Finger Animation (procedural)")]
    public Transform leftFinger;
    public Transform rightFinger;
    public Vector3 leftOpenLocalEuler = new Vector3(0f, 0f, 30f);
    public Vector3 leftClosedLocalEuler = new Vector3(0f, 0f, 0f);
    public Vector3 rightOpenLocalEuler = new Vector3(0f, 0f, -30f);
    public Vector3 rightClosedLocalEuler = new Vector3(0f, 0f, 0f);
    public float fingerSpeed = 8f;

    [Header("Animator (optional)")]
    public Animator animator;                // if present, uses animator bool "Closed"

    // runtime
    private FixedJoint currentJoint;
    private Rigidbody grabbedRb;
    private bool isClosed = false;
    private Rigidbody rb; // this claw's rigidbody (should be kinematic)

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        // Claw should be kinematic so it is controlled by the player transform
        rb.isKinematic = true;

        if (attachToPlayer && player != null)
            transform.SetParent(player, worldPositionStays);

        // Validation
        if (clawTip == null) clawTip = transform;
    }

    void Update()
    {
        // Input
        if (Input.GetKeyDown(closeKey)) CloseClaw();
        if (Input.GetKeyDown(openKey)) OpenClaw();

        // Procedural finger animation when animator not assigned
        if (animator == null && leftFinger != null && rightFinger != null)
        {
            Quaternion leftTarget = Quaternion.Euler(isClosed ? leftClosedLocalEuler : leftOpenLocalEuler);
            Quaternion rightTarget = Quaternion.Euler(isClosed ? rightClosedLocalEuler : rightOpenLocalEuler);
            leftFinger.localRotation = Quaternion.Slerp(leftFinger.localRotation, leftTarget, Time.deltaTime * fingerSpeed);
            rightFinger.localRotation = Quaternion.Slerp(rightFinger.localRotation, rightTarget, Time.deltaTime * fingerSpeed);
        }
    }

    void CloseClaw()
    {
        isClosed = true;
        if (animator != null) animator.SetBool("Closed", true);
        TryGrab();
    }

    void OpenClaw()
    {
        isClosed = false;
        if (animator != null) animator.SetBool("Closed", false);
        Release(grabbedRb, applyThrow: false);
    }

    void TryGrab()
    {
        if (currentJoint != null) return; // already holding something

        Ray ray = new Ray(clawTip.position, clawTip.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, reach, grabbableMask))
        {
            Rigidbody targetRb = hit.rigidbody;
            if (targetRb == null) return; // nothing to grab

            // Create a FixedJoint on the claw GameObject to attach the target rigidbody
            currentJoint = gameObject.AddComponent<FixedJoint>();
            currentJoint.connectedBody = targetRb;
            currentJoint.breakForce = jointBreakForce;
            currentJoint.breakTorque = jointBreakForce;

            grabbedRb = targetRb;

            // optional: make grabbed object continuous for better physics
            targetRb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        }
    }

    // Release or optionally throw
    public void Release(Rigidbody thrownObject, bool applyThrow = false)
    {
        if (currentJoint != null)
        {
            // detach
            currentJoint.connectedBody = null;
            Destroy(currentJoint);
            currentJoint = null;

            if (thrownObject != null && applyThrow)
            {
                // apply forward impulse from clawTip direction
                thrownObject.AddForce(clawTip.forward * throwForce, ForceMode.Impulse);
            }
        }
        grabbedRb = null;
    }

    // optional: allow external call to grab/release with throw
    public void ReleaseWithThrow()
    {
        Release(grabbedRb, applyThrow: true);
    }

    void OnDrawGizmosSelected()
    {
        if (clawTip != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(clawTip.position, clawTip.position + clawTip.forward * reach);
            Gizmos.DrawWireSphere(clawTip.position + clawTip.forward * reach, 0.05f);
        }
    }

    // handle joint break event
    void OnJointBreak(float breakForce)
    {
        currentJoint = null;
        grabbedRb = null;
        isClosed = false;
        if (animator != null) animator.SetBool("Closed", false);
    }
}
