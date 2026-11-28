using BaskgayBall.Audio;
using BaskgayBall.Core;
using BaskgayBall.Goal;
using BaskgayBall.Input;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using BaskgayBall.Stage;
public enum ERoundEndReason
{
    None,
    Goal,
    OOB,
    GameFinish
}

public class RoundManager : MonoBehaviour, IResettable
{
    public static RoundManager Instance { get; private set; }
    public GameObject Player1Hoop => player1Hoop;
    public GameObject Player2Hoop => player2Hoop;

    [Header("Ball")]
    [SerializeField] private GameObject[] ballPrefabs;
    [SerializeField] private Transform ballSpawnPosition;

    [Header("Hoops")]
    [SerializeField] private GameObject player1Hoop;
    [SerializeField] private GameObject player2Hoop;
    [Tooltip("Si está activo, la altura de los aros se aleatoriza en cada ronda.")]
    [SerializeField] private bool randomizeHoopHeight = true;
    [Tooltip("Si está activo, ambos aros comparten la misma altura aleatoria en la ronda.")]
    [SerializeField] private bool symmetricHoopHeight = true;
    [Tooltip("Rango de desplazamiento vertical respecto a la altura original del aro (X = mínimo, Y = máximo).")]
    [SerializeField] private Vector2 hoopHeightOffsetRange = new Vector2(-1.4f, 1.5f);

    public float Player1HoopHeightOffset { get; private set; }
    public float Player2HoopHeightOffset { get; private set; }

    [Header("Boundaries")]
    [SerializeField] private Transform leftBoundary;
    [SerializeField] private Transform rightBoundary;
    [SerializeField] private float yMinBoundary = -15f;

    [Header("Score")]
    [SerializeField] private int scoreToWin = 5;
    [SerializeField] private float onScoreTimeScale = 0.1f;
    [SerializeField] private float onScoreResolveDelay = 2;

    [Header("Coins")]
    [SerializeField] private int coinsToAddWhenMatchEnds = 50;
    public int player1Score = 0;
    public int player2Score = 0;

    [Header("Sound")]
    [SerializeField] private AudioSource goalSound;

    [Header("Stage")]
    [SerializeField] private SurfaceController surfaceController;
    public SurfaceProfile CurrentSurface => surfaceController != null ? surfaceController.Current : null;

    [Header("Countdown")]
    [SerializeField] private bool enableCountdown = true;
    [SerializeField, Min(1)] private int countdownSeconds = 3;
    [SerializeField, Min(0.1f)] private float countdownStepDuration = 1f;
    [SerializeField] private bool lockInputDuringCountdown = true;

    public bool IsCountingDown { get; private set; }
    public bool IsRoundActive { get; private set; }
    public bool IsPlayerInputLocked => IsCountingDown && lockInputDuringCountdown;

    private bool _isRoundEnding;
    private Coroutine _countdownCoroutine;
    private Goal _player1Goal;
    private Goal _player2Goal;
    private bool _cachedFallbackHoopPositions;
    private Vector3 _player1HoopInitialPos;
    private Vector3 _player2HoopInitialPos;
    private bool _hasRolledHoopHeight;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this.gameObject);
        }
        else
        {
            Instance = this;
        }
    }

    private void OnDisable()
    {
        StopCountdown();
        IsRoundActive = false;

        if (Instance == this)
        {
            Time.timeScale = 1f;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Time.timeScale = 1f;
            Instance = null;
        }
    }

    private void Start()
    {
        StartMatch();
    }

    private void StartRound()
    {
        StopCountdown();
        _isRoundEnding = false;
        IsRoundActive = false;

        if (surfaceController != null) surfaceController.Roll();
        RollHoopHeights();

        if (enableCountdown && countdownSeconds > 0)
        {
            _countdownCoroutine = StartCoroutine(CountdownAndSpawnBallRoutine());
        }
        else
        {
            BeginLiveRound();
        }
    }

    private IEnumerator CountdownAndSpawnBallRoutine()
    {
        IsCountingDown = true;

        for (int remaining = countdownSeconds; remaining >= 1; remaining--)
        {
            AudioManager.Instance?.PlayCountdownTick();
            GlobalEvents.DispatchCountdownTick(remaining);
            yield return new WaitForSeconds(countdownStepDuration);
        }

        IsCountingDown = false;
        _countdownCoroutine = null;

        AudioManager.Instance?.PlayCountdownStart();
        GlobalEvents.DispatchCountdownFinished();
        BeginLiveRound();
    }

    private void BeginLiveRound()
    {
        IsRoundActive = true;
        GlobalEvents.DispatchResetRound(true);

        if (ballPrefabs != null && ballPrefabs.Length > 0 && ballSpawnPosition != null)
        {
            Instantiate(BasketHelpers.GetRandomElement(ballPrefabs), ballSpawnPosition);
        }
    }

    private void StopCountdown()
    {
        if (_countdownCoroutine != null)
        {
            StopCoroutine(_countdownCoroutine);
            _countdownCoroutine = null;
        }

        IsCountingDown = false;
    }
    public bool AddScore(EPlayerSide playerSide, int scoreAmount = 1)
    {
        Handheld.Vibrate();
        switch (playerSide)
        {
            case EPlayerSide.Player1:
                player1Score += scoreAmount;
                break;
            case EPlayerSide.Player2:
                player2Score += scoreAmount;
                break;
            default:
                break;
        }

        if (goalSound != null)
        {
            goalSound.Play();
        }
        AudioManager.Instance?.PlayGoal();

        GlobalEvents.DispatchScoreChange(player1Score, player2Score, playerSide);

        bool player1Won = player1Score >= scoreToWin;
        bool player2Won = player2Score >= scoreToWin;
        return player1Won || player2Won;
    }

    public bool IsBallOutOfBounds(Transform ballTrans)
    {
        float ballX = ballTrans.position.x;
        float leftBoundaryX = leftBoundary.position.x;
        float rightBoundaryX = rightBoundary.position.x;
        bool isBelowYMin = ballTrans.position.y < yMinBoundary;

        return ballX < leftBoundaryX || ballX > rightBoundaryX || isBelowYMin;
    }

    public void EndRound(ERoundEndReason endReason, EPlayerSide playerSide, int amount = 1)
    {
        if (_isRoundEnding || endReason == ERoundEndReason.None)
        {
            return;
        }

        switch (endReason)
        {
            case ERoundEndReason.Goal:
                _isRoundEnding = true;
                bool isGameFinished = AddScore(playerSide, amount);
                StartCoroutine(ResolveScoreChange(isGameFinished));
                break;
            case ERoundEndReason.OOB:
                _isRoundEnding = true;
                ResetState();
                break;
        }
    }

    private IEnumerator ResolveScoreChange(bool gameFinished)
    {
        Time.timeScale = onScoreTimeScale;
        yield return new WaitForSecondsRealtime(onScoreResolveDelay);

        Time.timeScale = 1f;

        if (gameFinished)
        {
            FinishMatch();
        }
        else
        {
            ResetState();
        }
    }


    public void StartMatch()
    {
        player1Score = 0;
        player2Score = 0;
        _hasRolledHoopHeight = false;
        GlobalEvents.DispatchScoreChange(0, 0, EPlayerSide.None);
        GlobalEvents.DispatchStartMatch();
        StartRound();
    }

    private void RollHoopHeights()
    {
        ResolveHoopGoals();

        if (!randomizeHoopHeight)
        {
            ApplyHoopHeightOffset(player1Hoop, _player1Goal, _player1HoopInitialPos, 0f);
            ApplyHoopHeightOffset(player2Hoop, _player2Goal, _player2HoopInitialPos, 0f);
            Player1HoopHeightOffset = 0f;
            Player2HoopHeightOffset = 0f;
            _hasRolledHoopHeight = false;
            return;
        }

        float minOffset = Mathf.Min(hoopHeightOffsetRange.x, hoopHeightOffsetRange.y);
        float maxOffset = Mathf.Max(hoopHeightOffsetRange.x, hoopHeightOffsetRange.y);

        float p1Offset = RollNextOffset(minOffset, maxOffset, _hasRolledHoopHeight, Player1HoopHeightOffset);
        float p2Offset = symmetricHoopHeight
            ? p1Offset
            : RollNextOffset(minOffset, maxOffset, _hasRolledHoopHeight, Player2HoopHeightOffset);

        ApplyHoopHeightOffset(player1Hoop, _player1Goal, _player1HoopInitialPos, p1Offset);
        ApplyHoopHeightOffset(player2Hoop, _player2Goal, _player2HoopInitialPos, p2Offset);

        Player1HoopHeightOffset = _player1Goal != null ? _player1Goal.CurrentHeightOffset : p1Offset;
        Player2HoopHeightOffset = _player2Goal != null ? _player2Goal.CurrentHeightOffset : p2Offset;
        _hasRolledHoopHeight = true;
    }

    private void ResolveHoopGoals()
    {
        if (!_cachedFallbackHoopPositions)
        {
            if (player1Hoop != null) _player1HoopInitialPos = player1Hoop.transform.position;
            if (player2Hoop != null) _player2HoopInitialPos = player2Hoop.transform.position;
            _cachedFallbackHoopPositions = true;
        }

        if (_player1Goal == null && player1Hoop != null)
        {
            _player1Goal = player1Hoop.GetComponentInParent<Goal>();
            if (_player1Goal == null) _player1Goal = player1Hoop.GetComponentInChildren<Goal>();
        }

        if (_player2Goal == null && player2Hoop != null)
        {
            _player2Goal = player2Hoop.GetComponentInParent<Goal>();
            if (_player2Goal == null) _player2Goal = player2Hoop.GetComponentInChildren<Goal>();
        }
    }

    private static void ApplyHoopHeightOffset(GameObject hoopObject, Goal goal, Vector3 fallbackInitialPos, float offset)
    {
        if (goal != null)
        {
            goal.SetHeightOffset(offset);
        }
        else if (hoopObject != null)
        {
            hoopObject.transform.position = new Vector3(fallbackInitialPos.x, fallbackInitialPos.y + offset, fallbackInitialPos.z);
            Physics2D.SyncTransforms();
        }
    }

    private static float RollNextOffset(float minOffset, float maxOffset, bool avoidPrevious, float previousOffset)
    {
        if (Mathf.Approximately(minOffset, maxOffset))
        {
            return minOffset;
        }

        float minSeparation = (maxOffset - minOffset) * 0.15f;
        float candidate = Random.Range(minOffset, maxOffset);

        if (avoidPrevious && minSeparation > 0.01f)
        {
            for (int attempt = 0; attempt < 4; attempt++)
            {
                if (Mathf.Abs(candidate - previousOffset) >= minSeparation)
                {
                    break;
                }

                candidate = Random.Range(minOffset, maxOffset);
            }
        }

        return candidate;
    }

    public void ResetState()
    {
        ResetRound();
    }
    private void ResetRound()
    {
        StopCountdown();
        IsRoundActive = false;
        GlobalEvents.DispatchResetRound(false);
        StartRound();
    }

    private void FinishMatch()
    {
        StopCountdown();
        IsRoundActive = false;
        if (GameManager.Instance != null)
        {
            GameManager.Instance.CoinsMng.AddCoins(coinsToAddWhenMatchEnds);
            GameManager.Instance.SaveGame();
        }
        GlobalEvents.DispatchFinishMatch();
    }
}
