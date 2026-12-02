using System;
using UnityEngine;

namespace Kairos.Pruebas
{
    /// <summary>
    /// Lluvia de tormenta nocturna en altamar: una cortina densa de gotas finas que cae inclinada por el viento,
    /// con ráfagas, y que salpica justo donde choca (cubierta, techos, la lancha o el mar).
    /// Los techos tapan la lluvia de verdad: desde una puerta se ve llover fuera.
    /// (Christopher Veliz - Arte 3D y VFX; forma de la lluvia revisada el 2026-12-02.)
    /// </summary>
    public class MaritimeRainParticlesController : MonoBehaviour
    {
        /// Gotas por segundo con la intensidad al máximo. Con ~0,5 s de caída quedan unas 2.500 en el aire.
        const float DropsPerSecond = 5200f;
        /// Altura de la nube de emisión sobre la cámara y cuánto se adelanta: lo que ves es lo que llueve.
        const float EmitHeight = 14f, AheadOfCamera = 9f, WindFromYaw = 60f;

        [Header("Parámetros de Lluvia Marina")]
        [Range(0f, 1f)] public float rainIntensity = 0.85f;
        [Range(0f, 60f)] public float windAngleDegrees = 22f;
        public float fallSpeed = 28f;

        [Header("Salpicaduras")]
        public bool enableDeckSplashes = true;
        public Color rainColor = new Color(0.75f, 0.88f, 1.0f, 0.65f);

        [Header("Audio Acústico de Tormenta")]
        public bool enableRainSound = true;
        [Range(0f, 1f)] public float rainAudioVolume = 0.6f;
        public AudioSource rainAudioSource;

        private ParticleSystem rainParticleSystem;
        private ParticleSystem splashParticleSystem;
        private AudioClip generatedRainClip;
        private Material rainMat;
        private Material splashMat;
        private bool isUnderCover, belowDeck;
        private float gustSeed;

        public bool IsInitialized { get; private set; }
        public ParticleSystem RainEmitter => rainParticleSystem;
        public ParticleSystem SplashEmitter => splashParticleSystem;

        private void Awake()
        {
            if (Application.isPlaying) RainFx.External = true;
            gustSeed = UnityEngine.Random.value * 100f;
            InitializeRainVfx();
        }

        private void Start()
        {
            if (!Application.isPlaying) return;
            if (rainAudioSource != null && rainAudioSource.outputAudioMixerGroup == null)
                rainAudioSource.outputAudioMixerGroup = SubmarineAudioSuite.AmbienceGroup ?? SubmarineAudioSuite.MasterGroup;
            if (Game.S != null && Game.C != null)
                ApplySectorWeather(Game.C.sector, Ocean.Douglas);
        }

        /// Ráfaga entre 0 y 1: el viento no sopla parejo, y con él cambian la inclinación y la densidad.
        private float Gust => Mathf.PerlinNoise(Time.time * 0.23f, gustSeed);

        private void Update()
        {
            if (!Application.isPlaying || !IsInitialized) return;

            var inf = InfiltrationController.I;
            bool hasPlayer = inf != null && inf.player != null && inf.player.gameObject.activeInHierarchy;
            // Bajo un techo suena apagada; bajo la cubierta principal ni se emite (no se vería y cuesta).
            bool underCover = hasPlayer && !inf.OnWetDeck(inf.player.transform.position);
            bool below = hasPlayer && inf.player.transform.position.y < 5.5f;

            var cam = Camera.main;
            if (cam != null && rainParticleSystem != null) FollowCamera(cam.transform);

            if (below != belowDeck)
            {
                belowDeck = below;
                var em = rainParticleSystem.emission;
                em.enabled = !belowDeck;
            }
            isUnderCover = underCover;

            if (rainAudioSource != null)
            {
                float targetVol = (isUnderCover ? 0.1f : 0.85f + 0.3f * Gust) * rainAudioVolume * rainIntensity;
                rainAudioSource.volume = Mathf.MoveTowards(rainAudioSource.volume, targetVol, Time.deltaTime * 1.8f);
            }
        }

        /// La nube va por delante de la cámara y a barlovento: con la inclinación, las gotas llegan justo a lo que miras.
        private void FollowCamera(Transform cam)
        {
            float gust = Gust;
            float tilt = Mathf.Clamp(windAngleDegrees + (gust - 0.5f) * 14f, 0f, 60f);
            // El viento entra cruzado por la amura (no de proa): así la lluvia se ve inclinada desde cubierta.
            float yaw = WindFromYaw + (Mathf.PerlinNoise(gustSeed, Time.time * 0.05f) - 0.5f) * 30f;
            // La nube queda horizontal (todas nacen a la misma altura) y el viento empuja de lado:
            // si se inclinara la caja, unas gotas nacerían a media altura delante de la cámara.
            var windDir = Quaternion.Euler(0, yaw, 0) * Vector3.back;
            float drift = Mathf.Tan(tilt * Mathf.Deg2Rad);     // metros de deriva por metro de caída
            var vel = rainParticleSystem.velocityOverLifetime;
            vel.x = windDir.x * drift * fallSpeed;
            vel.z = windDir.z * drift * fallSpeed;

            var t = rainParticleSystem.transform;
            var ahead = cam.forward; ahead.y = 0;
            ahead = ahead.sqrMagnitude > 0.01f ? ahead.normalized * AheadOfCamera : Vector3.zero;
            var cp = cam.position;
            t.position = new Vector3(cp.x, cp.y + EmitHeight, cp.z) + ahead - windDir * drift * EmitHeight;

            // Viven hasta hundirse un poco en el mar; lo que choca antes con el barco muere ahí y salpica.
            var main = rainParticleSystem.main;
            float drop = t.position.y - Ocean.Height(cp.x, cp.z);
            main.startLifetime = Mathf.Clamp(drop / fallSpeed * 1.1f, 0.3f, 2.5f);

            var em = rainParticleSystem.emission;
            em.rateOverTime = DropsPerSecond * rainIntensity * (0.75f + 0.5f * gust);
        }

        /// <summary>
        /// Adapta densidad de lluvia y ángulo de ráfaga al sector oceánico activo y la escala Douglas.
        /// </summary>
        public void ApplySectorWeather(int sector, float douglas)
        {
            float d = Mathf.Clamp(douglas, 0f, 9f);
            float intensity;
            float wind;
            if (sector == 1)
            {
                // Golfo de Guinea: chubasco tropical cálido moderado
                intensity = Mathf.Clamp01(0.45f + (d - 3f) * 0.07f);
                wind = Mathf.Clamp(14f + d * 2.0f, 6f, 40f);
            }
            else if (sector >= 2)
            {
                // Océano Índico: tormenta monzónica intensa
                intensity = Mathf.Clamp01(0.82f + (d - 3f) * 0.06f);
                wind = Mathf.Clamp(28f + d * 3.0f, 15f, 55f);
            }
            else
            {
                // Atlántico Sur (Milla 201): llovizna austral y viento constante
                intensity = Mathf.Clamp01(0.60f + (d - 3f) * 0.08f);
                wind = Mathf.Clamp(18f + d * 2.4f, 8f, 46f);
            }

            SetRainIntensity(intensity);
            SetWindAngle(wind);
        }

        public void InitializeRainVfx()
        {
            if (IsInitialized) return;

            SetupRainEmitters();
            SetupAudioLoop();

            IsInitialized = true;
        }

        private static Material CreateUrpRainMaterial(Color tint, bool roundSplash)
        {
            var glowTemplate = Resources.Load<Material>("KGlow");
            if (glowTemplate != null)
            {
                var mat = new Material(glowTemplate) { hideFlags = HideFlags.DontSave };
                mat.SetColor("_Color", tint);
                mat.SetFloat("_Src", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetFloat("_Dst", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZT", (float)UnityEngine.Rendering.CompareFunction.LessEqual);
                mat.SetFloat("_ZW", 0f);
                mat.SetFloat("_Round", roundSplash ? 1f : 0f);
                mat.renderQueue = 3000;
                return mat;
            }

            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                ?? Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Sprites/Default");
            if (sh == null) return null;

            var fallback = new Material(sh) { hideFlags = HideFlags.DontSave };
            if (fallback.HasProperty("_BaseColor")) fallback.SetColor("_BaseColor", tint);
            if (fallback.HasProperty("_Color")) fallback.SetColor("_Color", tint);
            return fallback;
        }

        private void SetupRainEmitters()
        {
            GameObject rainObj = new GameObject("Maritime_Rain_Emitter");
            rainObj.transform.SetParent(transform, false);
            rainObj.transform.localPosition = new Vector3(0, EmitHeight, 0);

            rainParticleSystem = rainObj.AddComponent<ParticleSystem>();
            rainParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = rainParticleSystem.main;
            main.maxParticles = 9000;
            main.startLifetime = 0.6f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(fallSpeed * 0.92f, fallSpeed * 1.08f);
            // Gotas finas de grosor distinto: unas pocas gruesas cerca dan escala, la mayoría es casi un hilo.
            main.startSize = new ParticleSystem.MinMaxCurve(0.008f, 0.02f);
            var c = rainColor;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(c.r, c.g, c.b, 0.22f), new Color(0.9f, 0.95f, 1f, 0.55f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = rainParticleSystem.emission;
            emission.rateOverTime = DropsPerSecond * rainIntensity;

            var vel = rainParticleSystem.velocityOverLifetime; // el viento; lo ajusta FollowCamera con cada ráfaga
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = 0f; vel.y = 0f; vel.z = -fallSpeed * Mathf.Tan(windAngleDegrees * Mathf.Deg2Rad);

            var shape = rainParticleSystem.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            // La caja emite por su eje Z: girada 90° en X dispara hacia abajo (sin esto la lluvia volaba en horizontal).
            shape.rotation = new Vector3(90f, 0f, 0f);
            shape.scale = new Vector3(46f, 46f, 1f);

            // Chocan con lo sólido del barco y mueren ahí: los techos tapan la lluvia y cada golpe deja salpicadura.
            var col = rainParticleSystem.collision;
            col.enabled = true;
            col.type = ParticleSystemCollisionType.World;
            col.mode = ParticleSystemCollisionMode.Collision3D;
            col.quality = ParticleSystemCollisionQuality.Medium;
            col.collidesWith = Layers.SolidMask;
            col.lifetimeLoss = 1f;
            col.bounce = 0f;
            col.radiusScale = 0.1f;
            col.maxCollisionShapes = 128;

            var rainRenderer = rainObj.GetComponent<ParticleSystemRenderer>();
            if (rainRenderer != null)
            {
                // Puntas difuminadas (_Round) y largo de un trazo de cámara: una gota a 28 m/s deja ~0,4 m, no un palo.
                rainMat = CreateUrpRainMaterial(Color.white, true);
                if (rainMat != null) rainRenderer.sharedMaterial = rainMat;
                rainRenderer.renderMode = ParticleSystemRenderMode.Stretch;
                rainRenderer.velocityScale = 0.016f;
                rainRenderer.lengthScale = 2f;
                rainRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rainRenderer.receiveShadows = false;
            }

            if (enableDeckSplashes) SetupSplashes(rainObj.transform);
            rainParticleSystem.Play();
        }

        /// Cada gota que choca con el barco o la lancha suelta una corona de gotitas que saltan y caen.
        private void SetupSplashes(Transform parent)
        {
            GameObject splashObj = new GameObject("Maritime_Splash_Emitter");
            splashObj.transform.SetParent(parent, false);

            splashParticleSystem = splashObj.AddComponent<ParticleSystem>();
            splashParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var sMain = splashParticleSystem.main;
            sMain.maxParticles = 5000;
            sMain.startLifetime = new ParticleSystem.MinMaxCurve(0.12f, 0.26f);
            sMain.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.7f);
            sMain.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.03f);
            sMain.startColor = new Color(0.85f, 0.93f, 1f, 0.5f);
            sMain.gravityModifier = 1.3f;
            sMain.simulationSpace = ParticleSystemSimulationSpace.World;

            var sEmission = splashParticleSystem.emission;
            sEmission.rateOverTime = 0f;

            var sShape = splashParticleSystem.shape;
            sShape.shapeType = ParticleSystemShapeType.Hemisphere;
            sShape.radius = 0.03f;

            var sizeOverLife = splashParticleSystem.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0.3f));

            var splashRenderer = splashObj.GetComponent<ParticleSystemRenderer>();
            if (splashRenderer != null)
            {
                splashMat = CreateUrpRainMaterial(Color.white, true);
                if (splashMat != null) splashRenderer.sharedMaterial = splashMat;
                splashRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                splashRenderer.receiveShadows = false;
            }

            var subs = rainParticleSystem.subEmitters;
            subs.enabled = true;
            subs.AddSubEmitter(splashParticleSystem, ParticleSystemSubEmitterType.Collision, ParticleSystemSubEmitterProperties.InheritNothing, 0.6f);
            var burst = splashParticleSystem.emission;
            burst.SetBursts(new[] { new ParticleSystem.Burst(0f, 2, 4) });
        }

        private void SetupAudioLoop()
        {
            if (!enableRainSound) return;

            // La grabación de lluvia del juego (Resources/Sfx/rain) suena a lluvia de verdad; la síntesis queda de reserva.
            var recorded = Application.isPlaying ? Sfx.Rain : null;
            if (recorded == null) generatedRainClip = GenerateProceduralRainNoise(2.0f);
            var clip = recorded != null ? recorded : generatedRainClip;

            if (rainAudioSource == null)
            {
                var audioChild = new GameObject("Rain_Ambience_Audio");
                audioChild.SetActive(false);
                audioChild.transform.SetParent(transform, false);
                rainAudioSource = audioChild.AddComponent<AudioSource>();
                rainAudioSource.playOnAwake = false;
                rainAudioSource.clip = clip;
                audioChild.SetActive(true);
            }
            else
            {
                rainAudioSource.playOnAwake = false;
                rainAudioSource.clip = clip;
            }

            rainAudioSource.loop = true;
            rainAudioSource.volume = rainAudioVolume * rainIntensity;
            rainAudioSource.spatialBlend = 0f; // envuelve: la lluvia cae alrededor, no en un punto

            if (Application.isPlaying)
            {
                rainAudioSource.Play();
            }
        }

        public void SetRainIntensity(float intensity)
        {
            rainIntensity = Mathf.Clamp01(intensity);

            if (rainParticleSystem != null)
            {
                var em = rainParticleSystem.emission;
                em.rateOverTime = DropsPerSecond * rainIntensity;
            }

            if (rainAudioSource != null)
            {
                rainAudioSource.volume = rainAudioVolume * rainIntensity;
            }
        }

        public void SetWindAngle(float angle)
        {
            windAngleDegrees = Mathf.Clamp(angle, 0f, 60f); // la inclinación la aplica FollowCamera como empuje del viento
        }

        /// <summary>
        /// Síntesis de ruido blanco filtrado simulando la caída densa de lluvia sobre metal y agua marina.
        /// </summary>
        public static AudioClip GenerateProceduralRainNoise(float durationSeconds)
        {
            int sampleRate = 44100;
            int totalSamples = Mathf.CeilToInt(sampleRate * durationSeconds);
            float[] data = new float[totalSamples];

            System.Random rand = new System.Random(7721);
            float lastSample = 0f;

            for (int i = 0; i < totalSamples; i++)
            {
                // Ruido blanco atenuado con filtro paso bajo simple (brownian/pink noise blend)
                float white = (float)(rand.NextDouble() * 2.0 - 1.0);
                lastSample = Mathf.Lerp(lastSample, white, 0.15f);

                // Modulación de ráfagas suaves de viento (0.8 Hz)
                float windMod = 0.7f + 0.3f * Mathf.Sin((float)i / sampleRate * Mathf.PI * 1.6f);
                data[i] = lastSample * windMod * 0.45f;
            }

            AudioClip clip = AudioClip.Create("Procedural_Maritime_Rain", totalSamples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void OnDestroy()
        {
            if (Application.isPlaying)
            {
                RainFx.External = false;
                if (generatedRainClip != null) Destroy(generatedRainClip);
                if (rainMat != null) Destroy(rainMat);
                if (splashMat != null) Destroy(splashMat);
            }
            else
            {
                if (generatedRainClip != null) DestroyImmediate(generatedRainClip);
                if (rainMat != null) DestroyImmediate(rainMat);
                if (splashMat != null) DestroyImmediate(splashMat);
            }
        }
    }
}
