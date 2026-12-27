using UnityEngine;
using UnityEngine.Video;
using UnityEngine.SceneManagement;

public class IntroVideoController : MonoBehaviour
{

    [SerializeField] private VideoPlayer videoPlayer;
    [SerializeField] private string MainMenu = "MainMenu";

    void OnEnable()
    {
        if (videoPlayer == null) 
        {
            videoPlayer = GetComponent<VideoPlayer>();
        }
        
        videoPlayer.loopPointReached += OnVideoFinished;
    }

    void OnDisable()
    {
        if (videoPlayer != null)
        {
            videoPlayer.loopPointReached -= OnVideoFinished;
        }
    }

    private void OnVideoFinished(VideoPlayer source)
    {
        SceneManager.LoadScene(MainMenu);
    }
}
