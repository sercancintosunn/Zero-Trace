using UnityEngine;
using UnityEngine.InputSystem;

public class KeyCollectible : MonoBehaviour
{

    private bool playerInRange;
   
    void Start()
    {
        
    }

    
    void Update()
    {
        
        if (!playerInRange) return;
        if (Keyboard.current == null) return;

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            Debug.Log("Anahtar alındı!");
            Destroy(gameObject);
        }
        
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
       
        if (other.CompareTag("Player")) playerInRange = true;
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player")) playerInRange = false;
    }
}
