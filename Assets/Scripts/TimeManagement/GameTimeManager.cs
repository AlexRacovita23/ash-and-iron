using UnityEngine;
using System;
using System.Collections.Generic;

public class GameTimeManager : MonoBehaviour
{
    // Singleton instance
    public static GameTimeManager Instance { get; private set; }

    // Time settings
    [Header("Time Configuration")]
    [SerializeField] private int startingYear = 1066;
    [SerializeField] private int startingMonth = 1;
    [SerializeField] private int startingDay = 1;
    [SerializeField] private int startingHour = 6;
    [SerializeField] private int startingMinute = 0;

    // Speed settings (in real seconds per 15 game minutes)
    [Header("Speed Settings")]
    [SerializeField] private float speed1x = 2f;    // 1x: 2 real seconds = 15 game minutes
    [SerializeField] private float speed2x = 1f;    // 2x: 1 real second = 15 game minutes
    [SerializeField] private float speed3x = 0.5f;  // 3x: 0.5 real seconds = 15 game minutes
    [SerializeField] private float speed4x = 0.25f; // 4x: 0.25 real seconds = 15 game minutes

    [SerializeField] private int currentSpeedLevel = 1; // 1, 2, 3, or 4

    // Battle state
    private bool isInPlayerBattle = false;

    // Current time
    private DateTime currentGameTime;
    private float timeAccumulator = 0f;
    private bool isPaused = true;

    // Events
    public event Action<DateTime> OnTimeChanged;
    public event Action<DateTime> OnDayChanged;
    public event Action<DateTime> OnMonthChanged;
    public event Action<DateTime> OnYearChanged;
    public event Action<bool> OnPauseStateChanged;
    public event Action<int> OnSpeedChanged; // New event for speed changes

    // Properties
    public DateTime CurrentGameTime => currentGameTime;
    public bool IsPaused => isPaused;
    public float CurrentSpeed => GetSpeedValue(currentSpeedLevel);
    public int CurrentSpeedLevel => currentSpeedLevel;
    public int CurrentYear => currentGameTime.Year;
    public int CurrentMonth => currentGameTime.Month;
    public int CurrentDay => currentGameTime.Day;
    public int CurrentHour => currentGameTime.Hour;
    public int CurrentMinute => currentGameTime.Minute;
    public bool IsInPlayerBattle => isInPlayerBattle;

    // Time-dependent systems registry
    private List<ITimeDependent> timeDependentSystems = new List<ITimeDependent>();

    void Awake()
    {
        // Singleton setup
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Initialize time
        currentGameTime = new DateTime(startingYear, startingMonth, startingDay, startingHour, startingMinute, 0);
    }

    void Update()
    {
        if (!isPaused)
        {
            UpdateTime();
        }
    }

    private void UpdateTime()
    {
        // Accumulate real time
        timeAccumulator += Time.deltaTime;

        // Calculate how many 15-minute intervals have passed
        float currentSpeedSetting = GetSpeedValue(currentSpeedLevel);

        while (timeAccumulator >= currentSpeedSetting)
        {
            timeAccumulator -= currentSpeedSetting;

            // Store previous time for comparison
            DateTime previousTime = currentGameTime;

            // Advance game time by 15 minutes
            currentGameTime = currentGameTime.AddMinutes(15);

            // Notify time-dependent systems
            foreach (var system in timeDependentSystems)
            {
                system.OnTimeUpdate(currentGameTime);
            }

            // Fire events
            OnTimeChanged?.Invoke(currentGameTime);

            // Check for hour/day/month/year changes
            if (currentGameTime.Hour != previousTime.Hour)
            {
                // Notify systems of hour change
                foreach (var system in timeDependentSystems)
                {
                    system.OnHourUpdate(currentGameTime);
                }
            }
            if (currentGameTime.Day != previousTime.Day)
            {
                foreach (var system in timeDependentSystems)
                {
                    system.OnDayUpdate(currentGameTime);
                }
                OnDayChanged?.Invoke(currentGameTime);
            }
            if (currentGameTime.Month != previousTime.Month)
            {
                OnMonthChanged?.Invoke(currentGameTime);
            }
            if (currentGameTime.Year != previousTime.Year)
            {
                OnYearChanged?.Invoke(currentGameTime);
            }
        }
    }

    private float GetSpeedValue(int speedLevel)
    {
        switch (speedLevel)
        {
            case 1: return speed1x;
            case 2: return speed2x;
            case 3: return speed3x;
            case 4: return speed4x;
            default: return speed1x;
        }
    }

    // Time control methods
    public void Pause()
    {
        if (!isPaused)
        {
            isPaused = true;
            OnPauseStateChanged?.Invoke(true);

            // Notify all time-dependent systems
            foreach (var system in timeDependentSystems)
            {
                system.OnPause();
            }
        }
    }

    public void Resume()
    {
        if (isPaused)
        {
            isPaused = false;
            OnPauseStateChanged?.Invoke(false);

            // Notify all time-dependent systems
            foreach (var system in timeDependentSystems)
            {
                system.OnResume();
            }
        }
    }

    public void TogglePause()
    {
        if (isInPlayerBattle)
        {
            Debug.Log("Cannot manually pause/unpause during battle!");
            return;
        }
        if (isPaused)
            Resume();
        else
            Pause();
    }

    public void SetSpeedLevel(int speedLevel)
    {
        int newLevel = Mathf.Clamp(speedLevel, 1, 4);
        if (newLevel != currentSpeedLevel)
        {
            currentSpeedLevel = newLevel;
            OnSpeedChanged?.Invoke(currentSpeedLevel);
        }
    }

    public void NextSpeed()
    {
        SetSpeedLevel(currentSpeedLevel + 1);
    }

    public void PreviousSpeed()
    {
        SetSpeedLevel(currentSpeedLevel - 1);
    }

    public void ToggleSpeed()
    {
        // Cycle through speeds 1x -> 2x -> 3x -> 4x -> 1x
        SetSpeedLevel(currentSpeedLevel >= 4 ? 1 : currentSpeedLevel + 1);
    }

    // Registration for time-dependent systems
    public void RegisterTimeDependent(ITimeDependent system)
    {
        if (!timeDependentSystems.Contains(system))
        {
            timeDependentSystems.Add(system);
        }
    }

    public void UnregisterTimeDependent(ITimeDependent system)
    {
        timeDependentSystems.Remove(system);
    }

    // Time query methods
    public float GetGameHoursPassed(DateTime startTime)
    {
        TimeSpan span = currentGameTime - startTime;
        return (float)span.TotalHours;
    }

    public float GetGameDaysPassed(DateTime startTime)
    {
        TimeSpan span = currentGameTime - startTime;
        return (float)span.TotalDays;
    }

    // Format time for display
    public string GetFormattedTime()
    {
        return $"{currentGameTime:dd MMMM yyyy} - {currentGameTime:HH:mm}";
    }

    public string GetFormattedDate()
    {
        return $"{currentGameTime:dd MMMM yyyy}";
    }

    public string GetFormattedTimeOnly()
    {
        return $"{currentGameTime:HH:mm}";
    }

    // Get speed display string
    public string GetSpeedDisplayString()
    {
        if (isPaused)
            return "PAUSED";
        else
            return $"{currentSpeedLevel}x";
    }
    public void SetPlayerBattleState(bool inBattle)
    {
        isInPlayerBattle = inBattle;
    }
}

// Interface for systems that depend on game time
public interface ITimeDependent
{
    void OnTimeUpdate(DateTime newTime);
    void OnHourUpdate(DateTime newTime);
    void OnDayUpdate(DateTime newTime);
    void OnPause();
    void OnResume();
}