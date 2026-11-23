using UnityEngine;
using UnityEngine.InputSystem;

public class DoorController : MonoBehaviour
{
    private bool playerInRange;
    private PlayerInventory playerInventory;


    private void Update()
    {
        if (!playerInRange) return;

        if (Keyboard.current == null) return;

        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (playerInventory.TryUseKey())
            {
                Debug.Log("Kapı Açıldı | anahtar sayısı: " + playerInventory.KeyCount);
                gameObject.SetActive(false);
              
            }
            else
            {
                Debug.Log("Anahtar Gerekli");
            }
            
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerInRange = true;
            playerInventory = collision.GetComponent<PlayerInventory>();
            
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            playerInRange = false;
            playerInventory = null;
        }
    }


}
