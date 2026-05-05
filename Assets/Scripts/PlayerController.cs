using UnityEngine;
using UnityEngine.UI;
using FishNet.Object;
using FishNet.Object.Synchronizing;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : NetworkBehaviour
{
    public float speed = 5f;
    public float jumpSpeed = 8f;
    public float gravity = 20f;
    public float maxHealth = 100f;
    
    // FishNet v4 SyncVar
    public readonly SyncVar<float> currentHealth = new SyncVar<float>();
    
    public Slider healthBar;
    
    public float damageRadius = 4f;
    public float damagePerSecond = 20f;

    private Vector3 moveDirection = Vector3.zero;
    private CharacterController controller;
    private Animator animator;

    private void Awake()
    {
        currentHealth.OnChange += OnHealthChanged;
    }

    public override void OnStartServer()
    {
        base.OnStartServer();
        currentHealth.Value = maxHealth;
    }

    public override void OnStartClient()
    {
        base.OnStartClient();
        if (base.IsOwner)
        {
            CameraFollow camFollow = Camera.main.GetComponent<CameraFollow>();
            if (camFollow != null) camFollow.target = this.transform;

            GameObject hpObj = GameObject.Find("WitchHealthBar");
            if (hpObj != null) 
            {
                healthBar = hpObj.GetComponent<Slider>();
                healthBar.maxValue = maxHealth;
                healthBar.value = currentHealth.Value;
            }
        }
    }

    void Start()
    {
        controller = GetComponent<CharacterController>();
        controller.center = new Vector3(0, 1f, 0); 
        controller.height = 2f;
        animator = GetComponentInChildren<Animator>();
    }

    void Update()
    {
        if (!base.IsOwner) return;

        float moveX = Input.GetAxis("Horizontal");
        float moveZ = Input.GetAxis("Vertical");
        Vector3 inputDir = new Vector3(moveX, 0, moveZ).normalized;

        if (controller.isGrounded)
        {
            moveDirection.x = inputDir.x * speed;
            moveDirection.z = inputDir.z * speed;
            
            // Fuerza hacia abajo para mantenerlo pegado al piso y evitar parpadeos de isGrounded
            if (moveDirection.y < 0) 
                moveDirection.y = -2f; 

            if (Input.GetButtonDown("Jump"))
            {
                moveDirection.y = jumpSpeed;
                if (animator && animator.runtimeAnimatorController != null) animator.SetTrigger("Jump");
            }
        }
        else
        {
            moveDirection.x = inputDir.x * speed;
            moveDirection.z = inputDir.z * speed;
        }

        if (inputDir != Vector3.zero)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(inputDir), Time.deltaTime * 10f);
        }

        if (animator && animator.runtimeAnimatorController != null) 
        {
            animator.SetFloat("Speed", new Vector3(moveDirection.x, 0, moveDirection.z).magnitude);
        }

        moveDirection.y -= gravity * Time.deltaTime;
        controller.Move(moveDirection * Time.deltaTime);

        Collider[] hitColliders = Physics.OverlapSphere(transform.position, damageRadius);
        foreach (var hitCollider in hitColliders)
        {
            RobotAI robot = hitCollider.GetComponentInParent<RobotAI>();
            if (robot == null) robot = hitCollider.GetComponent<RobotAI>();
            
            if (robot != null)
            {
                CmdDamageRobot(robot.gameObject, damagePerSecond * Time.deltaTime);
            }
        }
    }

    [ServerRpc]
    public void CmdDamageRobot(GameObject robotObj, float amount)
    {
        RobotAI robot = robotObj.GetComponent<RobotAI>();
        if (robot != null)
        {
            robot.TakeDamage(amount);
        }
    }

    private void OnHealthChanged(float oldHealth, float newHealth, bool asServer)
    {
        if (base.IsOwner && healthBar != null) 
        {
            healthBar.value = newHealth;
        }
        
        if (newHealth <= 0 && oldHealth > 0)
        {
            if (animator && animator.runtimeAnimatorController != null) animator.SetTrigger("Die");
            if (base.IsOwner) this.enabled = false;
        }
    }

    [ServerRpc(RequireOwnership = false)]
    public void TakeDamage(float amount)
    {
        currentHealth.Value -= amount;
        if (currentHealth.Value <= 0) currentHealth.Value = 0;
    }
}
