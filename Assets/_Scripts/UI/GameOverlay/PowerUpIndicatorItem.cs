using UnityEngine;
using UnityEngine.UI;

namespace BaskgayBall.PowerUps
{
    public class PowerUpIndicatorItem : MonoBehaviour
    {
        [SerializeField] private Image iconImage;
        [SerializeField] private Image radialFillImage;
        [SerializeField] private Color positiveColor = new Color(0f, 1f, 0f, 0.5f);
        [SerializeField] private Color negativeColor = new Color(1f, 0f, 0f, 0.5f);

        private ActivePowerUp _active;

        public void Bind(ActivePowerUp active)
        {
            _active = active;
            iconImage.sprite = active.Definition.Icon;
            iconImage.preserveAspect = true;

            EPowerUpPolarity polarity = active.Definition.Polarity;

            polarity = active.Definition.Target == EPowerUpTarget.Collector ?
                polarity : 
                (polarity == EPowerUpPolarity.Positive ? EPowerUpPolarity.Negative : EPowerUpPolarity.Positive);

            Color fillColor = polarity == EPowerUpPolarity.Positive
                ? positiveColor
                : negativeColor;

            radialFillImage.color = fillColor;

            radialFillImage.fillAmount = active.NormalizedRemaining;
            gameObject.SetActive(true);
        }

        public void Unbind()
        {
            _active = null;
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (_active == null)
            {
                return;
            }

            radialFillImage.fillAmount = _active.NormalizedRemaining;
        }
    }
}