using UnityEngine;
using UnityEngine.UI;

namespace KittyJam
{
    public sealed class Hud : MonoBehaviour
    {
        private const float BannerDuration = 0.3f;
        private const float BannerDrop = 200f;
        private const float DangerStrength = 0.7f;
        private const float DangerPause = 0.5f;
        private const float DropDelay = 1.3f;
        private const float DropDuration = 0.35f;
        private const float DropScale = 2.2f;
        private const float DropHeight = 150f;
        private const float DropFadeShare = 0.3f;

        [SerializeField] private RectTransform _limitLine;
        [SerializeField] private CanvasGroup _limitLineGroup;
        [SerializeField] private Image _danger;
        [SerializeField] private CanvasGroup _winGroup;
        [SerializeField] private RectTransform _winPad;
        [SerializeField] private Trumpet[] _confetti;
        [SerializeField] private float[] _confettiDelays;
        [SerializeField] private CanvasGroup _loseGroup;
        [SerializeField] private RectTransform _losePad;
        [SerializeField] private GameObject _tutorial;
        [SerializeField] private RectTransform _hand;
        [SerializeField] private GameObject _endCard;

        private float _dangerElapsed;
        private float _dropElapsed;
        private float _winElapsed = -1f;
        private float _loseElapsed = -1f;
        private int _confettiPlayed;
        private float _padY;

        public void Bind(RectTransform limitLine, CanvasGroup limitLineGroup, Image danger, CanvasGroup winGroup, RectTransform winPad,
            Trumpet[] confetti, float[] confettiDelays, CanvasGroup loseGroup, RectTransform losePad, GameObject tutorial, RectTransform hand, GameObject endCard)
        {
            _limitLine = limitLine;
            _limitLineGroup = limitLineGroup;
            _danger = danger;
            _winGroup = winGroup;
            _winPad = winPad;
            _confetti = confetti;
            _confettiDelays = confettiDelays;
            _loseGroup = loseGroup;
            _losePad = losePad;
            _tutorial = tutorial;
            _hand = hand;
            _endCard = endCard;
        }

        public void Begin()
        {
            _padY = _winPad.anchoredPosition.y;
            _winGroup.gameObject.SetActive(false);
            _loseGroup.gameObject.SetActive(false);
            _tutorial.SetActive(false);
            _endCard.SetActive(false);
            _limitLineGroup.alpha = 0f;
        }

        public void Tick(float deltaTime, bool endangered, float limitFraction, bool borderless)
        {
            TickLimitLine(deltaTime, limitFraction, borderless);
            TickDanger(deltaTime, endangered);
            TickWin(deltaTime);
            TickLose(deltaTime);
        }

        public void ShowTutorial(Camera view, Vector3 world, bool visible)
        {
            if (_tutorial.activeSelf != visible)
            {
                _tutorial.SetActive(visible);
            }

            if (visible)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)_hand.parent, view.WorldToScreenPoint(world), view, out var point);
                _hand.localPosition = point;
            }
        }

        public void ShowWin()
        {
            _winElapsed = 0f;
            _winGroup.gameObject.SetActive(true);
            TickWin(0f);
        }

        public void ShowLose()
        {
            _loseElapsed = 0f;
            _loseGroup.gameObject.SetActive(true);
            TickLose(0f);
        }

        public void ShowEndCard()
        {
            _endCard.SetActive(true);
        }

        private void TickLimitLine(float deltaTime, float limitFraction, bool borderless)
        {
            _dropElapsed += deltaTime;
            var drop = Mathf.Clamp01((_dropElapsed - DropDelay) / DropDuration);
            var height = 1f - Curves.LimitLineDrop.Evaluate(drop);
            _limitLine.anchorMin = new Vector2(_limitLine.anchorMin.x, limitFraction);
            _limitLine.anchorMax = new Vector2(_limitLine.anchorMax.x, limitFraction);
            _limitLine.anchoredPosition = new Vector2(_limitLine.anchoredPosition.x, DropHeight * height);
            _limitLine.localScale = Vector3.one * Mathf.LerpUnclamped(1f, DropScale, height);
            _limitLineGroup.alpha = borderless ? 0f : Mathf.Clamp01(drop / DropFadeShare);
        }

        private void TickDanger(float deltaTime, bool endangered)
        {
            _dangerElapsed = endangered || _dangerElapsed % (1f + DangerPause) > deltaTime ? _dangerElapsed + deltaTime : 0f;
            var phase = Mathf.Clamp01(_dangerElapsed % (1f + DangerPause));
            var color = _danger.color;
            color.a = Curves.DangerFlash.Evaluate(phase) * DangerStrength;
            _danger.color = color;
        }

        private void TickWin(float deltaTime)
        {
            if (_winElapsed < 0f)
            {
                return;
            }

            _winElapsed += deltaTime;
            var progress = Mathf.Clamp01(_winElapsed / BannerDuration);
            var eased = Curves.EaseOut.Evaluate(progress);
            _winGroup.alpha = eased;
            _winPad.anchoredPosition = new Vector2(_winPad.anchoredPosition.x, _padY + BannerDrop * (1f - eased));
            _winPad.localScale = new Vector3(1f, Curves.BannerStretch.Evaluate(progress), 1f);
            while (_confettiPlayed < _confetti.Length && _winElapsed >= _confettiDelays[_confettiPlayed])
            {
                _confetti[_confettiPlayed].Play();
                _confettiPlayed++;
            }
        }

        private void TickLose(float deltaTime)
        {
            if (_loseElapsed < 0f)
            {
                return;
            }

            _loseElapsed += deltaTime;
            _loseGroup.alpha = Curves.EaseOut.Evaluate(Mathf.Clamp01(_loseElapsed / 0.2f));
            _losePad.localScale = new Vector3(1f, Mathf.Lerp(0.4f, 1f, Curves.EaseOut.Evaluate(Mathf.Clamp01(_loseElapsed / BannerDuration))), 1f);
        }
    }
}
