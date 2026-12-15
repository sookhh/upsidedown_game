using UnityEngine;
using UnityEngine.SceneManagement;

public class StartButton : MonoBehaviour
{
    public string sceneName = "SampleScene";   // 넘어갈 씬 이름

    public void OnStartClick()
    {
        SceneManager.LoadScene(sceneName);
    }
}