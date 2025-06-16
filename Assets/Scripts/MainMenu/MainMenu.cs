using UnityEngine;
using UnityEngine.SceneManagement;
public class MainMenu : MonoBehaviour
{
    [Header("UI Canvases")]
    public Canvas mainMenuCanvas;
    public Canvas objectivesCanvas;

    void Start()
    {
        if (mainMenuCanvas) mainMenuCanvas.gameObject.SetActive(true);
        if (objectivesCanvas) objectivesCanvas.gameObject.SetActive(false);
    }

    public void Play()
    {
        if (mainMenuCanvas) mainMenuCanvas.gameObject.SetActive(false);
        if (objectivesCanvas) objectivesCanvas.gameObject.SetActive(true);
    }

    public void StartGame()
    {
        // This will be called from the objectives canvas
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
    }

    public void BackToMainMenu()
    {
        // Return from objectives to main menu
        if (mainMenuCanvas) mainMenuCanvas.gameObject.SetActive(true);
        if (objectivesCanvas) objectivesCanvas.gameObject.SetActive(false);
    }

    public void Quit()
    {
        Application.Quit();
        Debug.Log("Game is quitting");
    }
}
