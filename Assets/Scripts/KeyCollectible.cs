using UnityEngine;
using UnityEngine.InputSystem;

public class KeyCollectible : MonoBehaviour
{

    private bool playerInRange;
    private SpriteRenderer spriteRenderer;
    [SerializeField] private Color highlightColor = Color.white;
    private Color originalColor;
    private PlayerInventory playerInventory;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();

        originalColor = spriteRenderer.color;
    }
    
    void Update()
    {
        
        if (!playerInRange) return;
        if (Keyboard.current == null) return;

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            Debug.Log("Anahtar alındı!");
            playerInventory.AddKey();
            Destroy(gameObject);
        }
        
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
       
        if (other.CompareTag("Player"))
        {
            playerInRange = true;
            spriteRenderer.color = highlightColor;
            playerInventory = other.GetComponent<PlayerInventory>();
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            playerInRange = false;
            spriteRenderer.color = originalColor;
            playerInventory = null; 
        }
    }
}
