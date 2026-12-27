using UnityEngine;
using UnityEngine.UI; // Required to use Unity's UI Slider

public class EmergencyCombat : MonoBehaviour 
{     
    public bool isExorcist = false;     
    public int health = 3;     
    public int damage = 1;      

    private void OnTriggerEnter(Collider other)     
    {         
        EmergencyCombat enemy = other.GetComponent<EmergencyCombat>();         
        
        if (enemy != null && enemy.isExorcist != this.isExorcist)         
        {             
            // Log the initial collision contact
            Debug.Log($"[Combat Trigger] {gameObject.name} (Exorcist: {isExorcist}) collided with {other.gameObject.name} (Exorcist: {enemy.isExorcist})");

            // Cache damage variables to prevent crashes if an object is destroyed mid-execution
            int myDamageToDeal = this.damage;
            int enemyDamageToReceive = enemy.damage;

            enemy.TakeDamage(myDamageToDeal);             
            this.TakeDamage(enemyDamageToReceive);         
        }     
    }      

    public void TakeDamage(int amount)     
    {         
        health -= amount;         
        Debug.Log($"[Damage] {gameObject.name} took {amount} damage. Current Health: {health}");

        if (health <= 0)         
        {             
            Debug.Log($"[Death] {gameObject.name} has died.");

            if (isExorcist)             
            {                 
                Debug.Log($"[Death] {gameObject.name} was an Exorcist. Attempting to reduce global slider count...");

                // 1. Try to find a GameObject named "SliderExcorsists" in the Hierarchy
                GameObject sliderObj = GameObject.Find("SliderExcorsists");
                
                // 2. If not found, try the correct spelling variant
                if (sliderObj == null)
                {
                    sliderObj = GameObject.Find("SliderExorcists");
                }

                // 3. If the object exists, safely subtract 1 from its UI Slider value
                if (sliderObj != null)
                {
                    Slider uiSlider = sliderObj.GetComponent<Slider>();
                    if (uiSlider != null)
                    {
                        float oldValues = uiSlider.value;
                        uiSlider.value = Mathf.Max(uiSlider.minValue, uiSlider.value - 1);
                        Debug.Log($"[Slider Success] Found slider '{sliderObj.name}'. Updated value from {oldValues} to {uiSlider.value}");
                    }
                    else
                    {
                        Debug.LogError($"[Slider Error] Found GameObject '{sliderObj.name}', but it is missing a 'Slider' component!");
                    }
                }
                else
                {
                    Debug.LogError("[Slider Error] Could not find any GameObject named 'SliderExcorsists' or 'SliderExorcists' in the scene hierarchy!");
                }
            }              

            Destroy(gameObject);         
        }     
    } 
}
