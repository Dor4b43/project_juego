using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AI;
using FishNet.Object;
using FishNet.Object.Synchronizing;

public class RobotAI : NetworkBehaviour
{
    public Transform target;
    public float maxHealth = 100f;
    
    // FishNet v4 SyncVar
    public readonly SyncVar<float> currentHealth = new SyncVar<float>();
    
    public Slider healthBar;
    
    public float damagePerSecond = 10f;
    public float attackDistance = 2.5f;
    public float moveSpeed = 3.5f;

    private void Awake()
    {
        currentHealth.OnChange += OnHealthChanged;
    }

    public override void OnStartServer()
    {
        base.OnStartServer();
        currentHealth.Value = maxHealth;
    }

    private void Start()
    {
        if (healthBar != null)
        {
            healthBar.maxValue = maxHealth;
            healthBar.value = currentHealth.Value;
        }

        Animator anim = GetComponent<Animator>();
        if (anim != null) anim.applyRootMotion = false;
        
        UnityEngine.AI.NavMeshAgent agent = GetComponent<UnityEngine.AI.NavMeshAgent>();
        if (agent != null) Destroy(agent);

        MonoBehaviour[] scripts = GetComponents<MonoBehaviour>();
        foreach (MonoBehaviour s in scripts)
        {
            if (s != this && (s.GetType().Name.Contains("Controller") || s.GetType().Name.Contains("Player")))
            {
                s.enabled = false;
            }
        }
    }

    private void OnHealthChanged(float oldVal, float newVal, bool asServer)
    {
        if (healthBar) healthBar.value = newVal;
        if (newVal <= 0 && asServer)
        {
            base.Despawn();
        }
    }

    private void Update()
    {
        if (!base.IsServer) return; // Solo el servidor controla al robot

        if (target == null)
        {
            PlayerController[] players = Object.FindObjectsOfType<PlayerController>();
            if (players.Length > 0)
            {
                // Encontrar al jugador más cercano
                float minDistance = float.MaxValue;
                foreach (PlayerController p in players)
                {
                    float dist = Vector3.Distance(transform.position, p.transform.position);
                    if (dist < minDistance)
                    {
                        minDistance = dist;
                        target = p.transform;
                    }
                }
            }
            if (target == null) return;
        }
        
        float distance = Vector3.Distance(transform.position, target.position);
        
        if (distance > attackDistance)
        {
            Vector3 direction = (target.position - transform.position).normalized;
            direction.y = 0; 
            
            transform.position += direction * moveSpeed * Time.deltaTime;
            
            if (direction != Vector3.zero)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), Time.deltaTime * 8f);
            }
        }
        else
        {
            PlayerController player = target.GetComponent<PlayerController>();
            if (player != null)
            {
                player.TakeDamage(damagePerSecond * Time.deltaTime);
            }
        }
    }
    
    private void LateUpdate()
    {
        if (healthBar != null && healthBar.GetComponent<RectTransform>() != null)
        {
            Transform canvasTransform = healthBar.transform.parent;
            if (canvasTransform != null && Camera.main != null)
            {
                canvasTransform.LookAt(canvasTransform.position + Camera.main.transform.rotation * Vector3.forward, Camera.main.transform.rotation * Vector3.up);
            }
        }
    }

    public void TakeDamage(float amount)
    {
        if (!base.IsServer) return;
        currentHealth.Value -= amount;
        if (currentHealth.Value <= 0) currentHealth.Value = 0;
    }
}
