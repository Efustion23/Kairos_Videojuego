using UnityEngine;

namespace Kairos
{
    /// Música entre escenas: cada pista entra con un fundido sobre la anterior. Las pistas viven en Resources/Music.
    public class Music : MonoBehaviour
    {
        const float FadePerSecond = .5f;
        static Music instance;

        [SerializeField] AudioSource[] sources = new AudioSource[2]; // serializado: sobrevive a recompilar en Play
        int active;
        string current;
        // Cada pista sigue donde iba: alternar sigilo y alarma no reinicia la intro de una pista larga.
        readonly System.Collections.Generic.Dictionary<string, float> resume = new();

        static Music Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = new GameObject("Musica").AddComponent<Music>();
                    DontDestroyOnLoad(instance.gameObject);
                    for (int i = 0; i < 2; i++)
                    {
                        var a = instance.gameObject.AddComponent<AudioSource>();
                        a.loop = true; a.playOnAwake = false; a.ignoreListenerPause = true;
                        instance.sources[i] = a;
                    }
                }
                return instance;
            }
        }

        public static void Play(string track)
        {
            var m = Instance;
            if (m.current == track) return;
            var old = m.sources[m.active];
            if (m.current != null && old.isPlaying) m.resume[m.current] = old.time;
            m.current = track;
            m.active = 1 - m.active;
            var a = m.sources[m.active];
            a.clip = Resources.Load<AudioClip>("Music/" + track);
            a.volume = 0;
            a.Play();
            if (a.clip != null && m.resume.TryGetValue(track, out var t)) a.time = t % a.clip.length;
        }

        void Update()
        {
            float step = FadePerSecond * Time.unscaledDeltaTime;
            for (int i = 0; i < 2; i++)
            {
                float target = i == active ? Game.S.musicVolume : 0;
                sources[i].volume = Mathf.MoveTowards(sources[i].volume, target, step);
                if (i != active && sources[i].isPlaying && sources[i].volume <= 0) sources[i].Stop();
            }
        }
    }
}
