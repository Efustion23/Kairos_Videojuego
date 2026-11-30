using UnityEngine;
using UnityEngine.AI;

namespace Kairos
{
    /// Cámara del barco. El bloqueador la ciega 45 s.
    public class SecurityCam : MonoBehaviour
    {
        public float yawA = -40, yawB = 40, range = 10f, angle = 55f, floorY = 0f;
        public string alarmName = "Cámara";
        float charge, t, shieldToastCd;
        Light spotLight;
        Transform lensTf;
        Mesh beamMesh;
        Material beamMat;
        Vector3[] coneVerts;
        float baseYaw;
        const int ConeSegs = 18;
        InfiltrationController I => InfiltrationController.I;

        void Start()
        {
            baseYaw = transform.eulerAngles.y;

            // Foco real desde la lente de la cámara hacia la cubierta (limitado al piso/paredes para no atravesar cubiertas)
            var lightGo = new GameObject("FocoCamara");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, -.04f, .34f);
            lightGo.transform.localRotation = Quaternion.Euler(24f, 0f, 0f);
            lensTf = lightGo.transform;
            spotLight = lightGo.AddComponent<Light>();
            spotLight.type = LightType.Spot;
            spotLight.spotAngle = Mathf.Clamp(angle * .9f, 30f, 64f);
            spotLight.innerSpotAngle = spotLight.spotAngle * .45f;
            spotLight.range = Mathf.Min(range * .75f, 7.5f);
            spotLight.intensity = 22f;
            spotLight.color = new Color(.35f, .82f, 1f);
            spotLight.shadows = LightShadows.Hard;
            spotLight.shadowBias = .03f;
            spotLight.shadowNearPlane = .2f;

            BuildVolumetricCone(lensTf);
            UpdateClippedCone();
        }

        /// Cono volumétrico 3D real recortado por Raycast contra paredes y suelo para que jamás traspase cubiertas.
        void BuildVolumetricCone(Transform lens)
        {
            var go = new GameObject("ConoVolumetrico", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(lens, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;

            coneVerts = new Vector3[(ConeSegs + 1) * 2];
            var cols = new Color[coneVerts.Length];
            for (int i = 0; i <= ConeSegs; i++)
            {
                cols[i] = new Color(1f, 1f, 1f, .24f);
                cols[ConeSegs + 1 + i] = new Color(1f, 1f, 1f, 0f);
            }
            var tris = new int[ConeSegs * 12];
            for (int i = 0; i < ConeSegs; i++)
            {
                int a = i, b = i + 1, c = ConeSegs + 1 + i, d = ConeSegs + 2 + i, k = i * 12;
                tris[k] = a; tris[k + 1] = c; tris[k + 2] = b;
                tris[k + 3] = b; tris[k + 4] = c; tris[k + 5] = d;
                tris[k + 6] = a; tris[k + 7] = b; tris[k + 8] = c;
                tris[k + 9] = b; tris[k + 10] = d; tris[k + 11] = c;
            }
            beamMesh = new Mesh { name = "CamVolumetricCone" };
            beamMesh.MarkDynamic();
            beamMesh.vertices = coneVerts; beamMesh.colors = cols; beamMesh.triangles = tris;
            beamMesh.RecalculateBounds();
            go.GetComponent<MeshFilter>().sharedMesh = beamMesh;
            beamMat = Mats.Glow(new Color(.35f, .82f, 1f, .42f), additive: true);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = beamMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void UpdateClippedCone()
        {
            if (lensTf == null || beamMesh == null) return;
            float maxLen = Mathf.Min(range * .75f, 7.5f);
            float halfAng = Mathf.Clamp(angle * .38f, 14f, 28f) * Mathf.Deg2Rad;
            float tanA = Mathf.Tan(halfAng);
            float rNear = .06f;
            float minY = floorY + .05f;
            Vector3 origin = lensTf.position;

            // Recorta cada rayo del borde del cono contra paredes, contenedores y el piso de su cubierta
            for (int i = 0; i <= ConeSegs; i++)
            {
                float a = i * Mathf.PI * 2f / ConeSegs;
                float cx = Mathf.Cos(a), sy = Mathf.Sin(a);
                coneVerts[i] = new Vector3(cx * rNear, sy * rNear, 0f);

                Vector3 localDir = new Vector3(cx * tanA, sy * tanA, 1f).normalized;
                Vector3 worldDir = lensTf.TransformDirection(localDir);
                float dist = maxLen;
                if (worldDir.y < -.001f && origin.y > minY)
                    dist = Mathf.Min(dist, (origin.y - minY) / -worldDir.y);
                if (Physics.Raycast(origin, worldDir, out var hit, dist, Layers.SolidMask))
                    dist = Mathf.Max(.2f, hit.distance - .04f);

                coneVerts[ConeSegs + 1 + i] = localDir * dist;
            }
            beamMesh.vertices = coneVerts;
            beamMesh.RecalculateBounds();

            // También acota el alcance del SpotLight al primer obstáculo o al suelo para que nunca ilumine la cubierta inferior
            if (spotLight != null)
            {
                float cDist = maxLen;
                Vector3 fwd = lensTf.forward;
                if (fwd.y < -.001f && origin.y > minY)
                    cDist = Mathf.Min(cDist, (origin.y - minY) / -fwd.y);
                if (Physics.Raycast(origin, fwd, out var cHit, cDist, Layers.SolidMask))
                    cDist = Mathf.Max(.5f, cHit.distance);
                spotLight.range = Mathf.Clamp(cDist + .35f, 1.5f, 7.2f);
            }
        }

        void SetVisualState(Color c, bool active)
        {
            if (spotLight != null)
            {
                spotLight.enabled = active;
                spotLight.color = c;
            }
            if (beamMat != null)
                beamMat.SetColor("_Color", active ? new Color(c.r, c.g, c.b, .38f) : new Color(0, 0, 0, 0));
        }

        void OnDestroy()
        {
            if (beamMesh != null) { if (Application.isPlaying) Destroy(beamMesh); else DestroyImmediate(beamMesh); }
            if (beamMat != null) { if (Application.isPlaying) Destroy(beamMat); else DestroyImmediate(beamMat); }
        }

        void Update()
        {
            if (I == null || !I.Running) return;
            t += Time.deltaTime;
            transform.rotation = Quaternion.Euler(0, baseYaw + Mathf.Lerp(yawA, yawB, Mathf.PingPong(t * .18f, 1f)), 0);
            UpdateClippedCone();
            if (I.JamActive) { SetVisualState(new Color(.2f, .2f, .2f), false); charge = 0; return; }
            SetVisualState(charge > 0 ? Pal.DeckLight : new Color(.45f, .82f, 1f), true);
            var p = I.player;
            var to = p.ChestPos - transform.position;
            var flat = new Vector3(to.x, 0, to.z);
            bool seen = to.magnitude < range + 2f && flat.magnitude < range && Vector3.Angle(transform.forward, flat) < angle * .5f && !Physics.Linecast(transform.position, p.ChestPos, Layers.SolidMask);

            // Módulo 03 (Rama 03 - Nivel 2): Apantallamiento térmico vuelve al inspector invisible ante cámaras CCTV térmicas
            if (seen && Game.Has(2, 2))
            {
                seen = false;
                SetVisualState(new Color(.15f, .4f, .5f, .4f), true); // Feedback visual: barrido térmico bloqueado
                if (Time.time > shieldToastCd) { shieldToastCd = Time.time + 12f; I.Toast("Apantallamiento térmico: cámara CCTV burlada.", Pal.Sonar, 2.5f); }
            }
            charge = Mathf.Clamp01(charge + (seen ? Time.deltaTime * .5f * p.Visibility : -Time.deltaTime * .3f));
            if (charge >= 1f)
            {
                charge = 0;
                I.Toast(alarmName + " te ha grabado: un guardia viene a mirar.", Pal.DeckLight);
                GuardAI nearest = null; float best = 1e9f;
                foreach (var g in I.guards)
                {
                    if (g.IsStunned) continue;
                    float d = Vector3.Distance(g.transform.position, p.transform.position);
                    if (d < best) { best = d; nearest = g; }
                }
                if (nearest != null) nearest.Lure(p.transform.position);
            }
        }
    }
}
