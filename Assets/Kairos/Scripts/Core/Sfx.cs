using System;
using UnityEngine;

namespace Kairos
{
    /// Efectos de juego: grabaciones CC0 en Resources/Sfx cuando existen; si no, síntesis al vuelo. El sonar siempre es sintético.
    public static class Sfx
    {
        const int Rate = 44100;
        static System.Random rng = new System.Random(77);
        static float N() => (float)rng.NextDouble() * 2f - 1f;

        static AudioClip Make(string name, float seconds, Func<float, float, float> f, bool seamlessLoop = false)
        {
            int n = (int)(seconds * Rate);
            var d = new float[n];
            for (int i = 0; i < n; i++) { float t = i / (float)Rate; d[i] = Mathf.Clamp(f(t, t / seconds), -1, 1); }
            return Clip(name, d, seamlessLoop);
        }

        static AudioClip Clip(string name, float[] d, bool seamlessLoop)
        {
            int n = d.Length;
            if (seamlessLoop)
            {
                int fade = Rate / 4;
                for (int i = 0; i < fade; i++) { float a = i / (float)fade; d[i] = d[i] * a + d[n - fade + i] * (1 - a); }
                Array.Resize(ref d, n - fade);
                n -= fade;
            }
            var c = AudioClip.Create(name, n, 1, Rate, false);
            c.hideFlags = HideFlags.DontSave; // procedural: ni se guarda en la escena ni la destruye el cambio de escena
            c.SetData(d, 0);
            return c;
        }

        static float Sin(float hz, float t) => Mathf.Sin(2 * Mathf.PI * hz * t);

        /// Grabación CC0 (Kenney / OpenGameArt, ver LICENCIAS.txt) o null.
        static AudioClip Rec(string name) => Resources.Load<AudioClip>("Sfx/" + name);

        /// Variantes numeradas de una grabación (name_0, name_1...): cada golpe suena distinto.
        static AudioClip Pick(ref AudioClip[] cache, string name, int count, AudioClip fallback)
        {
            if (cache == null)
            {
                var found = new System.Collections.Generic.List<AudioClip>();
                for (int i = 0; i < count; i++) { var c = Rec($"{name}_{i}"); if (c != null) found.Add(c); }
                cache = found.ToArray();
            }
            return cache.Length > 0 ? cache[UnityEngine.Random.Range(0, cache.Length)] : fallback;
        }

        static AudioClip[] stepsMetal, stepsWet, waves, hurts;
        static AudioClip shouts;
        /// Bota sobre acero seco o sobre cubierta encharcada (Kenney, cinco tomas por superficie).
        public static AudioClip Footstep(bool wet) => wet ? Pick(ref stepsWet, "step_wet", 5, StepWet) : Pick(ref stepsMetal, "step_metal", 5, Step);
        /// Ola que rompe contra el casco o la lancha (transitking, OpenGameArt).
        public static AudioClip Wave => Pick(ref waves, "wave", 4, Slip);
        /// Quejido de un guardia al caer aturdido.
        public static AudioClip Hurt => Pick(ref hurts, "hurt", 6, Stun);
        /// Tripulación gritando: el bloqueo se oye en todo el barco.
        public static AudioClip Shouts => shouts ??= Rec("shouts") ?? Alarm;

        static AudioClip radio, stepWet;
        /// Chasquido y ruido de radio: el guardia cambia de ronda.
        public static AudioClip Radio => radio ??= Make("radio", .45f, (t, u) => (N() * .5f + Sin(1100, t) * .25f * (u > .25f && u < .75f ? Mathf.Sign(Sin(35, t)) : 0)) * (u < .06f || u > .9f ? 1f : .55f) * .55f);
        public static AudioClip StepWet => stepWet ??= Make("stepWet", .16f, (t, u) => (Sin(75, t) * .6f + N() * .55f) * Mathf.Exp(-u * 6) * .65f);

        static AudioClip click, shutter, step, creak, grapple, plasma, alarm, knock, slip, stun, pingDense, pingHollow, pingAcoustic, ecoMetallic, hum, wind, voices, breath, rain, engine, seal;

        public static AudioClip Click => click ??= Rec("click") ?? Make("click", .05f, (t, u) => Sin(1400, t) * (1 - u) * .5f);
        public static AudioClip Shutter => shutter ??= Rec("shutter") ?? Make("shutter", .14f, (t, u) => N() * Mathf.Exp(-u * 9) * (u < .4f || u > .6f ? 1 : .1f) * .6f);
        public static AudioClip Step => step ??= Rec("step") ?? Make("step", .12f, (t, u) => (Sin(90, t) + N() * .4f) * Mathf.Exp(-u * 8) * .7f);
        public static AudioClip Slip => slip ??= Rec("slip") ?? Make("slip", .4f, (t, u) => (Sin(70, t) + N() * .7f) * Mathf.Exp(-u * 5));
        public static AudioClip Creak => creak ??= Rec("creak") ?? Make("creak", 1.8f, (t, u) => Mathf.Sin(2 * Mathf.PI * (60 + 30 * Mathf.Sin(t * 5)) * t + 3 * Sin(23, t)) * Mathf.Sin(Mathf.PI * u) * .7f);
        public static AudioClip Grapple => grapple ??= Rec("grapple") ?? Make("grapple", .5f, (t, u) => (Sin(900 - 700 * u, t) + N() * .3f) * Mathf.Exp(-u * 5) * .7f);
        public static AudioClip Plasma => plasma ??= Rec("plasma") ?? Make("plasma", .6f, (t, u) => (N() * .6f + Sin(180, t) * .4f) * (.6f + .4f * Sin(47, t)) * .6f);
        public static AudioClip Alarm => alarm ??= Make("alarm", .9f, (t, u) => Sin(u < .5f ? 620 : 470, t) * .5f);
        public static AudioClip Seal => seal ??= Rec("seal") ?? Make("seal", .35f, (t, u) => (Sin(880, t) + Sin(1320, t)) * .3f * Mathf.Exp(-u * 4));
        public static AudioClip Knock => knock ??= Rec("knock") ?? Make("knock", .45f, (t, u) => (Sin(120, t) * .9f) * (Mathf.Exp(-((u * 3) % 1f) * 9)));
        public static AudioClip Stun => stun ??= Rec("stun") ?? Make("stun", .4f, (t, u) => N() * Sin(60, t) * Mathf.Exp(-u * 4));
        /// Tono grave: masa densa. Tono hueco: espacio vacío o habitable.
        public static AudioClip PingDense => pingDense ??= Make("pingDense", 1.1f, (t, u) => Sin(320, t) * Mathf.Exp(-u * 6) * .8f);
        public static AudioClip PingHollow => pingHollow ??= Make("pingHollow", 1.3f, (t, u) => (Sin(980, t) * .7f + Sin(1960, t) * .25f) * Mathf.Exp(-u * 3.5f) * .8f);

        /// Ping acústico submarino activo en cian (#3FE0D0): modulación chirp y reverberación en agua.
        public static AudioClip PingAcoustic => pingAcoustic ??= Make("pingAcoustic", 1.25f, (t, u) =>
        {
            float freq = Mathf.Lerp(1220f, 720f, Mathf.Pow(u, 0.42f));
            float carrier = Sin(freq, t);
            float subCarrier = Sin(freq * 0.5f, t) * 0.32f;
            float env = u < 0.02f ? (u / 0.02f) : Mathf.Exp(-u * 4.9f);
            float dispersion = 1f + 0.12f * Sin(36f, t);
            return (carrier + subCarrier) * env * dispersion * 0.85f;
        });

        /// Eco metálico: resonancia acústica multicapa de los mamparos de acero del buque pesquero.
        public static AudioClip EcoMetallic => ecoMetallic ??= Make("ecoMetallic", 1.75f, (t, u) =>
        {
            float m1 = Sin(440f, t) * 0.45f;
            float m2 = Sin(880f, t) * 0.35f;
            float m3 = Sin(1320f, t) * 0.22f;
            float m4 = Sin(2180f, t) * 0.14f;
            float flutter = Sin(16f, t) * 0.2f + 0.8f;
            float hullNoise = N() * 0.08f * Mathf.Exp(-u * 11f);
            float env = Mathf.Exp(-u * 3.3f);
            float bounce = u > 0.22f ? Mathf.Exp(-(u - 0.22f) * 4.6f) * 0.42f : 0f;
            return ((m1 + m2 + m3 + m4) * flutter + hullNoise) * (env + bounce) * 0.8f;
        });

        /// Sala de máquinas: generador grabado (YCbCr, OpenGameArt) o, sin él, zumbido sintético.
        public static AudioClip Hum => hum ??= Rec("engine_room") ?? Make("hum", 4f, (t, u) => (Sin(50, t) * .5f + Sin(100, t) * .3f + Sin(150, t) * .15f + N() * .05f), true);
        public static AudioClip Engine => engine ??= Make("engine", 3f, (t, u) => Sin(62, t) * .4f + Sin(124, t) * .2f + N() * .15f, true);
        public static AudioClip Wind
        {
            get
            {
                if (wind != null) return wind;
                if ((wind = Rec("wind")) != null) return wind;
                float lp = 0;
                return wind = Make("wind", 7f, (t, u) => { lp += (N() - lp) * (.03f + .02f * Mathf.Sin(t * 1.4f)); return lp * 3f; }, true);
            }
        }
        public static AudioClip Rain
        {
            get
            {
                if (rain != null) return rain;
                if ((rain = Rec("rain")) != null) return rain;
                float hp = 0;
                return rain = Make("rain", 4f, (t, u) => { float n = N(); float v = n - hp; hp = n * .7f; return v * .25f; }, true);
            }
        }
        /// Voces apagadas tras un mamparo: dos o tres personas hablando bajo, sin palabras entendibles.
        public static AudioClip Voices => voices ??= MakeVoices();

        /// Pulsos de glotis por dos formantes de vocal, sílabas agrupadas en frases con pausas y turnos
        /// entre hablantes; al final, el acero se come los agudos y deja un poco de eco de camarote.
        static AudioClip MakeVoices()
        {
            const float Len = 10f;
            var r = new System.Random(19);
            float R() => (float)r.NextDouble();
            float[,] vowel = { { 730, 1090 }, { 530, 1840 }, { 300, 2200 }, { 570, 840 }, { 320, 800 } }; // a e i o u
            float[] voiceF0 = { 108f, 134f, 172f };
            int n = (int)(Len * Rate);
            var d = new float[n];

            float phase = 0, f1 = 500, f2 = 1500, low1 = 0, band1 = 0, low2 = 0, band2 = 0;
            int i = 0;
            while (i < n)
            {
                int speaker = r.Next(voiceF0.Length);
                int syllables = 3 + r.Next(7);
                float baseF0 = voiceF0[speaker] * (.95f + R() * .1f), loud = .6f + R() * .4f;
                for (int s = 0; s < syllables && i < n; s++)
                {
                    int len = (int)((.11f + R() * .16f) * Rate), v = r.Next(5);
                    float burst = R() < .6f ? .02f + R() * .03f : 0; // consonante: un soplo de ruido al empezar
                    float fall = 1f - .18f * s / syllables; // la frase cae de tono hacia el final
                    for (int k = 0; k < len && i < n; k++, i++)
                    {
                        float u = k / (float)len, t = k / (float)Rate;
                        float f0 = baseF0 * fall * (1 + .06f * Mathf.Sin(Mathf.PI * u)) * (1 + .01f * N());
                        phase += f0 / Rate; if (phase >= 1) phase -= 1;
                        float glottal = 2 * phase - 1;
                        f1 += (vowel[v, 0] - f1) * .002f; f2 += (vowel[v, 1] - f2) * .002f;
                        float a1 = 2 * Mathf.Sin(Mathf.PI * f1 / Rate), a2 = 2 * Mathf.Sin(Mathf.PI * f2 / Rate);
                        float h1 = glottal - low1 - .18f * band1; band1 += a1 * h1; low1 += a1 * band1;
                        float h2 = glottal - low2 - .22f * band2; band2 += a2 * h2; low2 += a2 * band2;
                        float env = Mathf.Min(1, u * 14) * Mathf.Min(1, (1 - u) * 6);
                        float noise = t < burst ? N() * .5f * (1 - t / burst) : 0;
                        d[i] = (band1 * .12f + band2 * .05f) * env * loud + noise;
                    }
                    i += (int)(R() * .05f * Rate);
                }
                i += (int)((.3f + R() * .8f) * Rate); // pausa entre frases o cambio de turno
            }

            // Tras el mamparo: paso bajo y un eco corto de habitación metálica.
            float lp = 0, peak = 1e-4f;
            int echo = (int)(.037f * Rate);
            for (int k = 0; k < n; k++)
            {
                lp += (d[k] - lp) * .09f;
                d[k] = lp + (k >= echo ? d[k - echo] * .32f : 0);
                peak = Mathf.Max(peak, Mathf.Abs(d[k]));
            }
            for (int k = 0; k < n; k++) d[k] *= .55f / peak;
            return Clip("voices", d, true);
        }
        public static AudioClip Breath => breath ??= Make("breath", 2.4f, (t, u) => N() * Mathf.Pow(Mathf.Sin(Mathf.PI * ((u * 2) % 1f)), 2) * .25f);

        static AudioSource oneShot;
        static AudioSource Src
        {
            get
            {
                if (oneShot == null)
                {
                    var go = new GameObject("Sfx");
                    UnityEngine.Object.DontDestroyOnLoad(go);
                    oneShot = go.AddComponent<AudioSource>();
                    oneShot.playOnAwake = false;
                    oneShot.ignoreListenerPause = true;
                }
                return oneShot;
            }
        }

        public static void Play(AudioClip clip, float volume = 1f) => Src.PlayOneShot(clip, volume);

        public static void PlayAt(AudioClip clip, Vector3 pos, float volume = 1f, float maxDist = 30f, float pitch = 1f)
        {
            var go = new GameObject("sfx3d");
            go.transform.position = pos;
            var a = go.AddComponent<AudioSource>();
            a.clip = clip; a.volume = volume; a.spatialBlend = 1; a.maxDistance = maxDist; a.rolloffMode = AudioRolloffMode.Linear; a.pitch = pitch;
            a.Play();
            UnityEngine.Object.Destroy(go, clip.length / pitch + .1f);
        }

        public static AudioSource Loop(GameObject host, AudioClip clip, float volume, float spatial = 0, float maxDist = 25f)
        {
            var a = host.AddComponent<AudioSource>();
            a.clip = clip; a.loop = true; a.volume = volume; a.spatialBlend = spatial; a.maxDistance = maxDist;
            a.rolloffMode = AudioRolloffMode.Linear;
            a.Play();
            return a;
        }
    }
}
