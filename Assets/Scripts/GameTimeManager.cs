using UnityEngine;

public class GameTimeManager : MonoBehaviour
{
    public static GameTimeManager Instance {  get; private set; }

    [Header("настройки времени")]
    [Tooltip("Сколько игровых минут проходит за 1 секунду реального времени")]
    private float _currentMultiplier = 5f;

    [Header("Время")]
    public int currentDay = 1;
    public float currentHour = 10f;
    public float currentMinute = 0f;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else 
            Destroy(gameObject);
    }

    private void Update()
    {
        currentMinute += Time.deltaTime * _currentMultiplier;

        if (currentMinute >= 60f)
        {
            currentMinute -= 60f;
            currentHour++;
        }

        if (currentHour >= 24f)
        {
            currentHour -= 24f;
            currentDay++;
        }
    }
    /* 
    буду менять время в зависимости от контекста: за пк не так быстро, чтоб игрок разобрался,
    на стройке побыстрее чтобы бытовуха кончилась
    */
    public void SetTimeSpeed(float newSpeed)
    {
        _currentMultiplier = newSpeed;
    }

    public void SkipTime(float hours)
    {
        currentHour += hours;

        if (currentHour >= 24f)
        {
            currentDay ++;
            currentHour -= 24f;
        }
    }
}
