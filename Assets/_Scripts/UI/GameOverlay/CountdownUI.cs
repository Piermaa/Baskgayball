using TMPro;
using UnityEngine;

public class CountdownUI : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI text;
    [SerializeField] private string goText = "GO!";
    [SerializeField] private Color numberColor = Color.white;
    [SerializeField] private Color goColor = new Color(1f, 0.88f, 0.25f, 1f);

    [Header("Animation")]
    [SerializeField, Min(0.05f)] private float popInDuration = 0.22f;
    [SerializeField] private float popOvershootScale = 1.25f;
    [SerializeField, Min(0.1f)] private float goDisplayDuration = 0.55f;
    [SerializeField, Min(0.05f)] private float goFadeOutDuration = 0.2f;

    private enum EAnimMode
    {
        None,
        Tick,
        Go
    }

    private EAnimMode _animMode = EAnimMode.None;
    private float _elapsed;
    private Color _activeBaseColor = Color.white;

    private void Awake()
    {
        if (text != null)
        {
            text.raycastTarget = false;
            if (_animMode == EAnimMode.None)
            {
                text.gameObject.SetActive(false);
            }
        }
    }

    private void OnEnable()
    {
        GlobalEvents.OnCountdownTick += HandleCountdownTick;
        GlobalEvents.OnCountdownFinished += HandleCountdownFinished;
        GlobalEvents.OnFinishRound += HideImmediate;
        GlobalEvents.OnFinishMatch += HideImmediate;
    }

    private void OnDisable()
    {
        GlobalEvents.OnCountdownTick -= HandleCountdownTick;
        GlobalEvents.OnCountdownFinished -= HandleCountdownFinished;
        GlobalEvents.OnFinishRound -= HideImmediate;
        GlobalEvents.OnFinishMatch -= HideImmediate;
    }

    private void Update()
    {
        if (_animMode == EAnimMode.None || text == null)
        {
            return;
        }

        _elapsed += Time.deltaTime;
        float scale = EvaluatePopScale(_elapsed);

        if (_animMode == EAnimMode.Go)
        {
            float fadeStart = Mathf.Max(0f, goDisplayDuration - goFadeOutDuration);
            if (_elapsed >= goDisplayDuration)
            {
                HideImmediate();
                return;
            }

            float alpha = 1f;
            if (_elapsed > fadeStart && goFadeOutDuration > 0.001f)
            {
                float fadeT = Mathf.Clamp01((_elapsed - fadeStart) / goFadeOutDuration);
                alpha = 1f - fadeT;
                scale *= Mathf.Lerp(1f, 0.75f, fadeT);
            }

            SetTextAlpha(alpha);
        }

        text.rectTransform.localScale = new Vector3(scale, scale, 1f);
    }

    private float EvaluatePopScale(float time)
    {
        if (popInDuration <= 0.001f || time >= popInDuration)
        {
            return 1f;
        }

        float riseEnd = popInDuration * 0.65f;
        if (time < riseEnd)
        {
            float t = Mathf.Clamp01(time / riseEnd);
            float eased = 1f - (1f - t) * (1f - t);
            return Mathf.Lerp(0f, popOvershootScale, eased);
        }

        float settleDuration = popInDuration - riseEnd;
        float settleT = settleDuration > 0.001f ? Mathf.Clamp01((time - riseEnd) / settleDuration) : 1f;
        return Mathf.Lerp(popOvershootScale, 1f, settleT);
    }

    private void HandleCountdownTick(int remainingSeconds)
    {
        if (text == null) return;

        _animMode = EAnimMode.Tick;
        _elapsed = 0f;
        _activeBaseColor = numberColor;

        text.text = remainingSeconds.ToString();
        text.color = _activeBaseColor;
        text.rectTransform.localScale = new Vector3(0f, 0f, 1f);
        text.gameObject.SetActive(true);
    }

    private void HandleCountdownFinished()
    {
        if (text == null) return;

        if (string.IsNullOrEmpty(goText) || goDisplayDuration <= 0f)
        {
            HideImmediate();
            return;
        }

        _animMode = EAnimMode.Go;
        _elapsed = 0f;
        _activeBaseColor = goColor;

        text.text = goText;
        text.color = _activeBaseColor;
        text.rectTransform.localScale = new Vector3(0f, 0f, 1f);
        text.gameObject.SetActive(true);
    }

    private void SetTextAlpha(float alpha)
    {
        Color c = _activeBaseColor;
        c.a = _activeBaseColor.a * alpha;
        text.color = c;
    }

    private void HideImmediate()
    {
        _animMode = EAnimMode.None;
        _elapsed = 0f;

        if (text != null)
        {
            text.rectTransform.localScale = Vector3.one;
            text.gameObject.SetActive(false);
        }
    }
}
