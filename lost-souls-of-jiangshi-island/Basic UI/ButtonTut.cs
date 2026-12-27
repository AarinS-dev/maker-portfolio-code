using UnityEngine;
using UnityEngine.UI;

public class ButtonTut : MonoBehaviour
{
    public Button test;

    void Start()
    {
        test = GetComponent<Button>();
        
    }
}