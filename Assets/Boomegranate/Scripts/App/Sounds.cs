using UnityEngine;

namespace Boomegranate
{
    /// <summary>One looping source for the clock and one for everything else.</summary>
    public sealed class Sounds : MonoBehaviour
    {
        AudioSource clock, effects;
        AudioClip boom, die, card, tap, fuse, win;

        void Awake()
        {
            clock = gameObject.AddComponent<AudioSource>();
            clock.playOnAwake = false;
            clock.loop = true;
            clock.clip = Load("tick");
            effects = gameObject.AddComponent<AudioSource>();
            effects.playOnAwake = false;
            boom = Load("boom"); die = Load("die"); card = Load("card"); tap = Load("tap"); fuse = Load("light"); win = Load("win");
        }

        static AudioClip Load(string name) { return Resources.Load<AudioClip>("Boomegranate/Audio/" + name); }

        public void Boom() { effects.PlayOneShot(boom); }
        public void Die() { effects.PlayOneShot(die); }
        public void Card() { effects.PlayOneShot(card); }
        public void Tap() { effects.PlayOneShot(tap); }
        public void Light() { effects.PlayOneShot(fuse); }
        public void Win() { effects.PlayOneShot(win); }

        /// <summary>The clip holds one second: a tick at 0.0 and a tock at 0.5.</summary>
        public void StartClock() { clock.Play(); }
        public void PauseClock() { clock.Pause(); }
        public void ResumeClock() { clock.UnPause(); }
        public void StopClock() { clock.Stop(); }

        /// <summary>0 at each tick or tock, rising to 1 just before the next one. Drives the pulse on screen.</summary>
        public float Beat { get { return clock.isPlaying ? Mathf.Repeat(clock.time * 2, 1) : 1; } }

        /// <summary>True in the second half of every second, after the tock.</summary>
        public bool Tock { get { return Mathf.Repeat(clock.time, 1) >= .5f; } }
    }
}
