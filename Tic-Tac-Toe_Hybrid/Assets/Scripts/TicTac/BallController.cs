// File: Assets/Scripts/HotUpdate/BallController.cs
using UnityEngine;

/// <summary>
/// Hot-updatable MonoBehaviour that controls a ball with physics.
/// </summary>
public class BallController : MonoBehaviour
{
    private Rigidbody rb;
    public float xspeed = 500f;
    public float yspeed = 150f;
    public float zspeed = 100f;
    public float bounceFactor = 1f;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
        }
        
        rb.useGravity = true;
        Physics.gravity = new Vector3(0, -981f, 0); 

        rb.velocity = new Vector3(xspeed, yspeed, zspeed); 
        rb.GetComponentInChildren<Renderer>().material.color = new Color(1f, 0f, 0f, 1f); 
        
        var collider = GetComponent<SphereCollider>();
        if (collider != null)
        {
            PhysicMaterial bounceMaterial = new PhysicMaterial();
            bounceMaterial.bounciness = bounceFactor;
            bounceMaterial.bounceCombine = PhysicMaterialCombine.Maximum;
            collider.material = bounceMaterial;
        }

        Debug.Log("[BallController] 🎮 Hot-updated MonoBehaviour started!");
    }

    public static void FreezeAll()
    {
        var balls = Object.FindObjectsOfType<BallController>();
        Debug.Log($"[BallController] Attempting to freeze {balls.Length} balls.");
        foreach (var ball in balls)
        {
            if (ball.GetComponent<Rigidbody>() != null)
            {
                Debug.Log($"[BallController] Freezing Rigidbody on {ball.name} at {ball.transform.position}");
                var rb = ball.GetComponent<Rigidbody>();
                // Force sleep and kinematic to stop physics engine immediately
                rb.velocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.Sleep(); 
                rb.isKinematic = true; 
                
                // Disable the collider so it doesn't interact with anything else
                var col = ball.GetComponent<Collider>();
                if (col != null) col.enabled = false;

                ball.enabled = false; 
            }
        }
    }

    void OnDestroy()
    {
        Debug.Log("[BallController] 🛑 Hot-updated MonoBehaviour destroyed");
    }
}