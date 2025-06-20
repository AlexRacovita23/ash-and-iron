using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Globalization;
using System.Threading;

public class TimeUIController : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI timeDisplayText;
    [SerializeField] private TextMeshProUGUI dateDisplayText;
    [SerializeField] private TextMeshProUGUI speedDisplayText;

    [Header("Speed Control Buttons (Optional)")]
    [SerializeField] private Button pauseButton;
    [SerializeField] private Button speed1xButton;
    [SerializeField] private Button speed2xButton;
    [SerializeField] private Button speed3xButton;
    [SerializeField] private Button speed4xButton;
    [SerializeField] private Button nextSpeedButton;
    [SerializeField] private Button prevSpeedButton;

    private void Awake()
    {
        CultureInfo englishCulture = new CultureInfo("en-GB");
        Thread.CurrentThread.CurrentCulture = englishCulture;
        Thread.CurrentThread.CurrentUICulture = englishCulture;

        // Optional: Ensure number formatting uses periods for decimals
        CultureInfo.DefaultThreadCurrentCulture = englishCulture;
        CultureInfo.DefaultThreadCurrentUICulture = englishCulture;
    }
    void Start()
    {
        // Subscribe to time events
        if (GameTimeManager.Instance != null)
        {
            GameTimeManager.Instance.OnTimeChanged += UpdateTimeDisplay;
            GameTimeManager.Instance.OnPauseStateChanged += OnPauseStateChanged;
            GameTimeManager.Instance.OnSpeedChanged += OnSpeedChanged;

            // Initial update
            UpdateTimeDisplay(GameTimeManager.Instance.CurrentGameTime);
            UpdateSpeedDisplay();
        }
        else
        {
            Debug.LogError("GameTimeManager not found! Make sure it exists in the scene.");
        }

        // Setup button events
        SetupButtons();
    }

    void OnDestroy()
    {
        // Unsubscribe from events
        if (GameTimeManager.Instance != null)
        {
            GameTimeManager.Instance.OnTimeChanged -= UpdateTimeDisplay;
            GameTimeManager.Instance.OnPauseStateChanged -= OnPauseStateChanged;
            GameTimeManager.Instance.OnSpeedChanged -= OnSpeedChanged;
        }
    }

    void SetupButtons()
    {
        if (pauseButton)
            pauseButton.onClick.AddListener(() => GameTimeManager.Instance?.TogglePause());

        if (speed1xButton)
            speed1xButton.onClick.AddListener(() => GameTimeManager.Instance?.SetSpeedLevel(1));

        if (speed2xButton)
            speed2xButton.onClick.AddListener(() => GameTimeManager.Instance?.SetSpeedLevel(2));

        if (speed3xButton)
            speed3xButton.onClick.AddListener(() => GameTimeManager.Instance?.SetSpeedLevel(3));

        if (speed4xButton)
            speed4xButton.onClick.AddListener(() => GameTimeManager.Instance?.SetSpeedLevel(4));

        if (nextSpeedButton)
            nextSpeedButton.onClick.AddListener(() => GameTimeManager.Instance?.NextSpeed());

        if (prevSpeedButton)
            prevSpeedButton.onClick.AddListener(() => GameTimeManager.Instance?.PreviousSpeed());
    }

    void Update()
    {
        // Handle keyboard shortcuts
        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (GameTimeManager.Instance != null && !GameTimeManager.Instance.IsInPlayerBattle)
            {
                GameTimeManager.Instance.TogglePause();
            }
        }

        // Speed control shortcuts
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            GameTimeManager.Instance?.SetSpeedLevel(1);
        }

        if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            GameTimeManager.Instance?.SetSpeedLevel(2);
        }

        if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            GameTimeManager.Instance?.SetSpeedLevel(3);
        }

        if (Input.GetKeyDown(KeyCode.Alpha4))
        {
            GameTimeManager.Instance?.SetSpeedLevel(4);
        }

        // Plus/Minus keys to cycle through speeds
        if (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.Plus) || Input.GetKeyDown(KeyCode.KeypadPlus))
        {
            GameTimeManager.Instance?.NextSpeed();
        }

        if (Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus))
        {
            GameTimeManager.Instance?.PreviousSpeed();
        }

        // Tab to cycle through speeds
        if (Input.GetKeyDown(KeyCode.BackQuote))
        {
            GameTimeManager.Instance?.ToggleSpeed();
        }
    }

    private void UpdateTimeDisplay(DateTime gameTime)
    {
        if (timeDisplayText)
        {
            timeDisplayText.text = $"Time: {gameTime:HH:mm}";
        }

        if (dateDisplayText)
        {
            dateDisplayText.text = $"Date: {gameTime:dd MMMM yyyy}";
        }
    }

    private void UpdateSpeedDisplay()
    {
        if (speedDisplayText && GameTimeManager.Instance != null)
        {
            speedDisplayText.text = $"Speed: {GameTimeManager.Instance.GetSpeedDisplayString()}";

            // Optional: Color coding for different speeds
            if (!GameTimeManager.Instance.IsPaused)
            {
                switch (GameTimeManager.Instance.CurrentSpeedLevel)
                {
                    case 1:
                        speedDisplayText.color = Color.white;
                        break;
                    case 2:
                        speedDisplayText.color = Color.yellow;
                        break;
                    case 3:
                        speedDisplayText.color = Color.cyan;
                        break;
                    case 4:
                        speedDisplayText.color = Color.red;
                        break;
                }
            }
            else
            {
                speedDisplayText.color = Color.gray;
            }
        }

        // Update button states
        UpdateButtonStates();
    }

    private void UpdateButtonStates()
    {
        if (GameTimeManager.Instance == null) return;

        int currentSpeed = GameTimeManager.Instance.CurrentSpeedLevel;
        bool isPaused = GameTimeManager.Instance.IsPaused;

        // Update speed buttons to show current selection
        if (speed1xButton) UpdateButtonAppearance(speed1xButton, currentSpeed == 1 && !isPaused);
        if (speed2xButton) UpdateButtonAppearance(speed2xButton, currentSpeed == 2 && !isPaused);
        if (speed3xButton) UpdateButtonAppearance(speed3xButton, currentSpeed == 3 && !isPaused);
        if (speed4xButton) UpdateButtonAppearance(speed4xButton, currentSpeed == 4 && !isPaused);

        // Update pause button
        if (pauseButton) UpdateButtonAppearance(pauseButton, isPaused);
    }

    private void UpdateButtonAppearance(Button button, bool isActive)
    {
        if (button == null) return;

        ColorBlock colors = button.colors;
        if (isActive)
        {
            colors.normalColor = Color.green;
            colors.selectedColor = Color.green;
        }
        else
        {
            colors.normalColor = Color.white;
            colors.selectedColor = Color.white;
        }
        button.colors = colors;
    }

    private void OnPauseStateChanged(bool isPaused)
    {
        UpdateSpeedDisplay();
    }

    private void OnSpeedChanged(int newSpeedLevel)
    {
        UpdateSpeedDisplay();

        // Optional: Show a brief notification
        Debug.Log($"Speed changed to {newSpeedLevel}x");

        // You could add a popup notification here if desired
        ShowSpeedChangeNotification(newSpeedLevel);
    }

    private void ShowSpeedChangeNotification(int speedLevel)
    {
        // Optional: Create a brief UI notification when speed changes
        // This is just a simple example - you could make this more sophisticated
        if (speedDisplayText)
        {
            // Brief flash effect
            StartCoroutine(FlashSpeedDisplay());
        }
    }

    private System.Collections.IEnumerator FlashSpeedDisplay()
    {
        if (speedDisplayText == null) yield break;

        Color originalColor = speedDisplayText.color;
        speedDisplayText.color = Color.cyan;
        yield return new WaitForSeconds(0.2f);
        speedDisplayText.color = originalColor;
    }
}