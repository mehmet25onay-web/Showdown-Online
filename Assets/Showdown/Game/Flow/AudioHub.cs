using UnityEngine;

namespace Showdown.Game
{
    /// <summary>Müzik ve efekt sesleri.</summary>
    public sealed class AudioHub : MonoBehaviour
    {
        AudioSource _music, _effects;

        public static AudioHub Create(Transform parent)
        {
            var hub = new GameObject("Ses").AddComponent<AudioHub>();
            hub.transform.SetParent(parent, false);
            hub._music = hub.gameObject.AddComponent<AudioSource>();
            hub._music.loop = true;
            hub._music.playOnAwake = false;
            hub._music.clip = Art.Sound("music");
            hub._effects = hub.gameObject.AddComponent<AudioSource>();
            hub._effects.playOnAwake = false;
            hub.ApplyVolumes();
            hub._music.Play();
            return hub;
        }

        public void ApplyVolumes()
        {
            _music.volume = Settings.Music * 0.6f;
            _effects.volume = Settings.Effects;
        }

        public void Play(string sound, float volume = 1)
        {
            AudioClip clip = Art.Sound(sound);
            if (clip != null) _effects.PlayOneShot(clip, volume);
        }
    }
}
