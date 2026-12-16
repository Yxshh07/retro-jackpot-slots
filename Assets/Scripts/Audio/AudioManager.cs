using UnityEngine;

namespace RetroJackpotSlots.Audio
{
    public class AudioManager : MonoBehaviour
    {
        [Header("Audio Sources")]
        [SerializeField] private AudioSource sfxSource;

        [Header("Clips")]
        [SerializeField] private AudioClip buttonClickClip;
        [SerializeField] private AudioClip leverPullClip;
        [SerializeField] private AudioClip reelTickClip;
        [SerializeField] private AudioClip reelStopClip;
        [SerializeField] private AudioClip winStandardClip;
        [SerializeField] private AudioClip winJackpotClip;
        [SerializeField] private AudioClip bonusWinClip;
        [SerializeField] private AudioClip bonusLoseClip;

        private const string MutePrefKey = "RetroJackpot_Muted";
        private float lastTickTime;

        public bool IsMuted { get; private set; }

        private void Awake()
        {
            IsMuted = PlayerPrefs.GetInt(MutePrefKey, 0) == 1;
            ApplyMuteState();
        }

        public void Configure(
            AudioSource source,
            AudioClip buttonClick,
            AudioClip leverPull,
            AudioClip reelTick,
            AudioClip reelStop,
            AudioClip winStandard,
            AudioClip winJackpot,
            AudioClip bonusWin,
            AudioClip bonusLose)
        {
            sfxSource = source;
            buttonClickClip = buttonClick;
            leverPullClip = leverPull;
            reelTickClip = reelTick;
            reelStopClip = reelStop;
            winStandardClip = winStandard;
            winJackpotClip = winJackpot;
            bonusWinClip = bonusWin;
            bonusLoseClip = bonusLose;
            ApplyMuteState();
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            PlayerPrefs.SetInt(MutePrefKey, IsMuted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyMuteState();
        }

        public void PlayButtonClick() => PlayOneShot(buttonClickClip, 0.7f);
        public void PlayLeverPull() => PlayOneShot(leverPullClip, 0.85f);
        public void PlayReelStop() => PlayOneShot(reelStopClip, 0.8f);
        public void PlayWin(bool isJackpot) => PlayOneShot(isJackpot ? winJackpotClip : winStandardClip, 0.95f);
        public void PlayBonusOutcome(bool won) => PlayOneShot(won ? bonusWinClip : bonusLoseClip, 0.9f);

        public void PlayReelTick()
        {
            // Throttle ticks across all three reels so overlapping steps don't clip WebGL audio.
            if (Time.unscaledTime - lastTickTime < 0.045f)
                return;

            lastTickTime = Time.unscaledTime;
            PlayOneShot(reelTickClip, 0.35f);
        }

        private void PlayOneShot(AudioClip clip, float volume)
        {
            if (IsMuted || sfxSource == null || clip == null)
                return;

            sfxSource.PlayOneShot(clip, volume);
        }

        private void ApplyMuteState()
        {
            if (sfxSource != null)
                sfxSource.mute = IsMuted;
        }
    }
}
