using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Kairos
{
    /// Fase 1: globo 3D con capas de satélite. Condición de paso: IR ≥ 60.
    public class RastreoController : MonoBehaviour
    {
        public Camera cam;

        Transform globe;
        Material cloudMat;
        Quaternion targetRot;
        float dist = 3.9f, targetDist = 3.9f;
        bool zoomed;
        ShipDef selected;
        Vector2 dragLast;
        bool wasDown;

        class Marker { public ShipDef ship; public GameObject go, halo, ring; public TextMeshProUGUI label; public LineRenderer track; }
        readonly List<Marker> markers = new List<Marker>();
        readonly List<(GameObject go, int sector, TextMeshProUGUI label)> pins = new List<(GameObject, int, TextMeshProUGUI)>();
        LineRenderer transshipLine;

        Canvas canvas;
        TextMeshProUGUI topBar, objective, dossier, irText;
        UI.Bar irBar;
        Button[] layerBtns;
        TextMeshProUGUI[] layerInfo;
        Button deploy;
        UI.Toasts toast;
        RectTransform rightPanel, labels, toastRect;
        GameObject objPanelObj, objMiniObj, rightPanelObj, rightMiniObj;
        bool objCollapsed, rightCollapsed;
        float camWidth = .68f;

        static CaseState C => Game.C;
        float Decay => Game.Has(3, 2) ? 2f : 5f;

        void Start()
        {
            if ((C.revealed & 1) == 0) C.revealed |= 1;
            BuildGlobe();
            BuildUI();
            Music.Play("sector");
            RebuildMarkers();
            for (int i = 0; i < CaseData.Sectors.Length; i++) AddPin(i);
            var q = FaceRotation(CaseData.Sectors[C.sector].lat, CaseData.Sectors[C.sector].lon + 25);
            globe.rotation = q; targetRot = q;
            Refresh();
        }

        void RebuildMarkers()
        {
            foreach (var m in markers)
            {
                if (m.go != null) Destroy(m.go);
                if (m.halo != null) Destroy(m.halo);
                if (m.ring != null) Destroy(m.ring);
                if (m.track != null) Destroy(m.track.gameObject);
                if (m.label != null) Destroy(m.label.gameObject);
            }
            markers.Clear();
            var ships = CaseData.ShipsFor(C.sector);
            foreach (var s in ships) AddMarker(s);
            if (transshipLine == null)
            {
                transshipLine = new GameObject("Transbordo").AddComponent<LineRenderer>();
                transshipLine.transform.SetParent(globe, false);
                transshipLine.useWorldSpace = false; transshipLine.widthMultiplier = .0009f;
                transshipLine.material = Mats.Glow(new Color(Pal.DeckLight.r, Pal.DeckLight.g, Pal.DeckLight.b, .85f));
                transshipLine.positionCount = 2;
            }
            if (ships.Length >= 2)
            {
                transshipLine.SetPosition(0, LatLon(ships[0].lat, ships[0].lon, 1.003f));
                transshipLine.SetPosition(1, LatLon(ships[1].lat, ships[1].lon, 1.003f));
            }
        }

        // ---------- Globo ----------
        static Vector3 LatLon(float lat, float lon, float r = 1f)
        {
            float la = lat * Mathf.Deg2Rad, lo = lon * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(la) * Mathf.Sin(lo), Mathf.Sin(la), -Mathf.Cos(la) * Mathf.Cos(lo)) * r;
        }

        /// Rotación que deja (lat, lon) mirando a la cámara con el norte arriba.
        static Quaternion FaceRotation(float lat, float lon)
        {
            var dir = LatLon(lat, lon);
            var east = Vector3.Cross(Vector3.up, dir).normalized;
            var north = Vector3.Cross(dir, east).normalized;
            return Quaternion.LookRotation(Vector3.back, Vector3.up) * Quaternion.Inverse(Quaternion.LookRotation(dir, north));
        }

        void BuildGlobe()
        {
            globe = new GameObject("Globo").transform;
            var earth = Sphere("Tierra", 1f, EarthMap.Build(), true);
            earth.SetParent(globe, false);
            var clouds = Sphere("Nubes", 1.012f, EarthMap.Clouds(), false);
            clouds.SetParent(globe, false);
            cloudMat = clouds.GetComponent<MeshRenderer>().material;
            var atm = Sphere("Atmósfera", 1.05f, null, false);
            atm.SetParent(globe, false);
            atm.GetComponent<MeshRenderer>().material = Mats.Glow(new Color(Pal.Sonar.r, Pal.Sonar.g, Pal.Sonar.b, .035f));
        }

        Transform Sphere(string name, float r, Texture tex, bool opaque)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.GetComponent<MeshFilter>().sharedMesh = UvSphere(r, 96, 192);
            go.GetComponent<MeshRenderer>().material = Mats.Glow(Color.white, false, false, false, tex, opaque);
            return go.transform;
        }

        static Mesh UvSphere(float r, int rows, int cols)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int y = 0; y <= rows; y++)
                for (int x = 0; x <= cols; x++)
                {
                    float lat = -90 + 180f * y / rows, lon = -180 + 360f * x / cols;
                    v.Add(LatLon(lat, lon, r));
                    uv.Add(new Vector2((float)x / cols, (float)y / rows));
                }
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < cols; x++)
                {
                    int a = y * (cols + 1) + x, b = a + 1, c = a + cols + 1, d = c + 1;
                    t.AddRange(new[] { a, c, b, b, c, d });
                }
            var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }

        GameObject Quad(string name, Color c, float size, bool round = true, bool collider = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            if (collider) go.AddComponent<SphereCollider>().radius = 2f; // más grande que el punto: fácil de acertar
            go.transform.SetParent(globe, false);
            go.transform.localScale = Vector3.one * size;
            go.GetComponent<MeshRenderer>().material = Mats.Glow(c, true, false, round);
            return go;
        }

        void AddMarker(ShipDef s)
        {
            var m = new Marker { ship = s };
            m.go = Quad(s.id, Pal.Sonar, .0048f, true, true);
            m.halo = Quad(s.id + "_viirs", new Color(Pal.DeckLight.r, Pal.DeckLight.g, Pal.DeckLight.b, .6f), .014f);
            m.ring = Quad(s.id + "_sar", new Color(1, 1, 1, .85f), .0026f, false);
            m.ring.transform.SetParent(m.go.transform.parent);
            var lr = new GameObject(s.id + "_track").AddComponent<LineRenderer>();
            lr.transform.SetParent(globe, false);
            lr.useWorldSpace = false; lr.widthMultiplier = .00045f;
            lr.material = Mats.Glow(new Color(Pal.Sonar.r, Pal.Sonar.g, Pal.Sonar.b, .55f));
            float endLat = s.ais ? s.lat : s.lastLat, endLon = s.ais ? s.lon : s.lastLon;
            lr.positionCount = 7;
            for (int i = 0; i < 7; i++)
            {
                float u = i / 6f;
                lr.SetPosition(i, LatLon(endLat - .9f * (1 - u) + .15f * Mathf.Sin(u * 6), endLon + 1.1f * (1 - u), 1.0015f));
            }
            m.track = lr;
            m.label = UI.Text(labels, s.name, 20, Pal.Text);
            m.label.rectTransform.anchorMin = m.label.rectTransform.anchorMax = Vector2.zero;
            m.label.rectTransform.sizeDelta = new Vector2(320, 30);
            m.label.rectTransform.pivot = new Vector2(0, .5f);
            m.go.AddComponent<MarkerTag>().ship = s;
            markers.Add(m);
        }

        void AddPin(int i)
        {
            var d = CaseData.Sectors[i];
            var go = Quad("sector" + i, Pal.Sonar, .06f, true, true);
            go.transform.localPosition = LatLon(d.lat, d.lon, 1.02f);
            go.AddComponent<SectorTag>().sector = i;
            string status = (Game.S.completedSectors != null && i < Game.S.completedSectors.Length && Game.S.completedSectors[i]) ? "  [COMPLETADO]" : "";
            var label = UI.Text(labels, d.name + status, 22, Pal.Sonar);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = Vector2.zero;
            label.rectTransform.sizeDelta = new Vector2(460, 30);
            label.rectTransform.pivot = new Vector2(0, .5f);
            pins.Add((go, i, label));
        }

        public class MarkerTag : MonoBehaviour { public ShipDef ship; }
        public class SectorTag : MonoBehaviour { public int sector; }

        // ---------- UI ----------
        void BuildUI()
        {
            canvas = UI.NewCanvas();
            labels = UI.Rect(canvas.transform, "Etiquetas", Vector2.zero, Vector2.one); // primero: quedan bajo los paneles
            var top = UI.Panel(canvas.transform, new Vector2(0, .94f), Vector2.one);
            topBar = UI.Text(top.transform, "", 20, Pal.Text, TextAlignmentOptions.MidlineLeft);
            topBar.margin = new Vector4(20, 0, 20, 0);
            topBar.enableAutoSizing = true; topBar.fontSizeMin = 13; topBar.fontSizeMax = 20;

            // Panel superior izquierdo (Objetivo guiado) con botón de minimizar
            var obj = UI.Panel(canvas.transform, new Vector2(.012f, .675f), new Vector2(.310f, .930f));
            objPanelObj = obj.gameObject;
            var objHead = UI.Rect(obj.transform, "Header", new Vector2(0, .82f), Vector2.one, new Vector2(14, 4), new Vector2(-12, -6));
            var objH = objHead.gameObject.AddComponent<HorizontalLayoutGroup>();
            objH.spacing = 8; objH.childControlHeight = true; objH.childControlWidth = true; objH.childForceExpandWidth = false;
            var objTitle = UI.Line(objHead, "OBJETIVO DE RASTREO", 15, Pal.Sonar, true, TextAlignmentOptions.MidlineLeft);
            objTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            var objMinBtn = UI.Btn(objHead, "–", () => SetObjCollapsed(true), Pal.Dim, 17, 28);
            var objMinLe = objMinBtn.gameObject.GetComponent<LayoutElement>();
            objMinLe.minWidth = 36; objMinLe.preferredWidth = 36;
            var objBody = UI.Rect(obj.transform, "Body", Vector2.zero, new Vector2(1, .815f));
            objective = UI.Text(objBody, "", 18);
            objective.margin = new Vector4(16, 6, 16, 10);
            objective.enableAutoSizing = true; objective.fontSizeMin = 13; objective.fontSizeMax = 18;

            // Pastilla minimizada limpia (sin doble marco ni botón aplastado)
            var objMini = UI.Panel(canvas.transform, new Vector2(.012f, .872f), new Vector2(.185f, .930f));
            objMiniObj = objMini.gameObject;
            var omRow = UI.Rect(objMini.transform, "Row", Vector2.zero, Vector2.one, new Vector2(12, 6), new Vector2(-10, -6));
            var omH = omRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            omH.spacing = 8; omH.childControlHeight = true; omH.childControlWidth = true; omH.childForceExpandWidth = false;
            var omLabel = UI.Line(omRow, "Objetivo", 15, Pal.Sonar, true, TextAlignmentOptions.MidlineLeft);
            omLabel.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            var omBtn = UI.Btn(omRow, "+", () => SetObjCollapsed(false), Pal.Sonar, 17, 30);
            var omBtnLe = omBtn.gameObject.GetComponent<LayoutElement>();
            omBtnLe.minWidth = 38; omBtnLe.preferredWidth = 38;
            objMiniObj.SetActive(false);

            // Panel derecho (Capas + Índice de Riesgo) con scroll interno, pie fijo y botón Minimizar / Tab
            var r = UI.Panel(canvas.transform, new Vector2(.676f, .016f), new Vector2(.988f, .930f));
            rightPanelObj = r.gameObject;

            var rHead = UI.Rect(r.transform, "Header", new Vector2(0, .926f), Vector2.one, new Vector2(16, 6), new Vector2(-14, -8));
            var rHeadH = rHead.gameObject.AddComponent<HorizontalLayoutGroup>();
            rHeadH.spacing = 10; rHeadH.childControlHeight = true; rHeadH.childControlWidth = true; rHeadH.childForceExpandWidth = false;
            var rTitle = UI.Line(rHead, "Capas de satélite", 21, Pal.Sonar, true, TextAlignmentOptions.MidlineLeft);
            rTitle.enableAutoSizing = true; rTitle.fontSizeMin = 15; rTitle.fontSizeMax = 21;
            rTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            var rMinBtn = UI.Btn(rHead, "Minimizar [Tab]", () => SetRightCollapsed(true), Pal.Dim, 14, 32);
            var rMinLe = rMinBtn.gameObject.GetComponent<LayoutElement>();
            rMinLe.minWidth = 140; rMinLe.preferredWidth = 144;

            rightPanel = UI.Scroll(r.transform, new Vector2(0, .168f), new Vector2(1, .922f), new Vector2(8, 0), new Vector2(-8, 0));
            var rpVlg = rightPanel.GetComponent<VerticalLayoutGroup>();
            if (rpVlg != null) { rpVlg.padding = new RectOffset(10, 14, 6, 10); rpVlg.spacing = 6; }
            layerBtns = new Button[CaseData.Layers.Length];
            layerInfo = new TextMeshProUGUI[CaseData.Layers.Length];
            for (int i = 0; i < CaseData.Layers.Length; i++)
            {
                int k = i;
                layerBtns[i] = UI.Btn(rightPanel, CaseData.Layers[i].name, () => BuyLayer(k), null, 18, 38);
                layerInfo[i] = UI.Line(rightPanel, "", 15.5f, Pal.Dim);
            }

            UI.Line(rightPanel, "Índice de Riesgo", 22, Pal.Sonar, true);
            irText = UI.Line(rightPanel, "Selecciona un buque en el mapa.", 19);
            irBar = UI.NewBar(rightPanel, Pal.DeckLight, 10);
            dossier = UI.Line(rightPanel, "", 16);

            // Pie fijo con respiro: los botones de despliegue y regreso nunca se cortan ni se aplastan
            var rFoot = UI.VStack(r.transform, 14, 8, Vector2.zero, new Vector2(1, .164f));
            deploy = UI.Btn(rFoot, "Desplegar lancha: Fase 2", () =>
            {
                C.ir = selected != null ? IR(selected) : 0;
                UI.Summary(canvas.transform, $"{selected.name}: IR {C.ir}", Pal.Sealed, new[]
                {
                    CaseData.DeploymentSummaryFor(C.sector, Game.FormatClock(Game.NextNight(C.hours))),
                }, "Qué sigue: te acercas en lancha y escaneas el casco para saber dónde están las personas.", "Salir en lancha", () => Game.GoToPhase(2));
            }, Pal.Sealed, 20, 46);
            UI.Btn(rFoot, "Volver a base", Game.GoToMenu, Pal.Dim, 17, 36);

            // Pastilla minimizada del panel derecho (permite girar el globo 3D a pantalla completa sin recortarse)
            var rMini = UI.Panel(canvas.transform, new Vector2(.745f, .872f), new Vector2(.988f, .930f));
            rightMiniObj = rMini.gameObject;
            var rmRow = UI.Rect(rMini.transform, "Row", Vector2.zero, Vector2.one, new Vector2(14, 6), new Vector2(-10, -6));
            var rmH = rmRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            rmH.spacing = 10; rmH.childControlHeight = true; rmH.childControlWidth = true; rmH.childForceExpandWidth = false;
            var rmLabel = UI.Line(rmRow, "Capas y Dossier", 15, Pal.Text, true, TextAlignmentOptions.MidlineLeft);
            rmLabel.enableAutoSizing = true; rmLabel.fontSizeMin = 12; rmLabel.fontSizeMax = 15;
            rmLabel.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            var rmBtn = UI.Btn(rmRow, "+ Abrir [Tab]", () => SetRightCollapsed(false), Pal.Sonar, 14, 30);
            var rmBtnLe = rmBtn.gameObject.GetComponent<LayoutElement>();
            rmBtnLe.minWidth = 124; rmBtnLe.preferredWidth = 130;
            rightMiniObj.SetActive(false);

            toast = UI.Toasts.Create(canvas.transform, new Vector2(.05f, .03f), new Vector2(.65f, .12f));
            toastRect = (RectTransform)toast.transform;
            UI.SceneIntro(canvas.transform, "FASE 1", "Rastreo satelital", CaseData.SectorIntroSubtitle(C.sector));
        }

        void SetObjCollapsed(bool collapsed)
        {
            objCollapsed = collapsed;
            if (objPanelObj != null) objPanelObj.SetActive(!collapsed);
            if (objMiniObj != null) objMiniObj.SetActive(collapsed);
        }

        void SetRightCollapsed(bool collapsed)
        {
            rightCollapsed = collapsed;
            if (rightPanelObj != null) rightPanelObj.SetActive(!collapsed);
            if (rightMiniObj != null) rightMiniObj.SetActive(collapsed);
            if (toastRect != null)
            {
                toastRect.anchorMin = new Vector2(collapsed ? .18f : .05f, .03f);
                toastRect.anchorMax = new Vector2(collapsed ? .82f : .65f, .12f);
            }
        }

        int IR(ShipDef s) => CaseData.ComputeIR(s, C.revealed, C.hours, C.sarDegraded, Decay);
        int LayerCost(int i) => i == CaseData.LayerSAR && Game.Has(3, 3) ? 8 : CaseData.Layers[i].cost;

        string LayerBlock(int i) => LayerBlockAt(i, C.hours, C.abLeft);

        string LayerBlockAt(int i, float h, int ab)
        {
            if ((C.revealed & (1 << i)) != 0) return null;
            if (ab < LayerCost(i)) return "Sin ancho de banda hasta mañana";
            if (i == CaseData.LayerVIIRS && !CaseData.Night(h)) return "Solo de noche";
            if ((i == CaseData.LayerVIIRS || i == CaseData.LayerOptical) && CaseData.Cloudy(h)) return "Bloqueada por nubes";
            if (i == CaseData.LayerSAR && !CaseData.SarNow(h)) return "Satélite fuera de pasada";
            return null;
        }

        /// Horas hasta que se pueda comprar la capa. Así nadie calcula horas ni se pierde una pasada.
        float HoursUntilOpen(int i)
        {
            int today = Mathf.FloorToInt(C.hours / 24f);
            for (float t = 0; t <= 96f; t += .5f)
            {
                float h = C.hours + t;
                if (LayerBlockAt(i, h, Mathf.FloorToInt(h / 24f) > today ? 60 : C.abLeft) == null) return t;
            }
            return 0;
        }

        void BuyLayer(int i)
        {
            float wait = HoursUntilOpen(i);
            if (wait > 0) Advance(wait);
            if (LayerBlock(i) != null) return;
            C.abLeft -= LayerCost(i);
            C.revealed |= 1 << i;
            if (i == CaseData.LayerSAR && CaseData.DouglasAt(C.hours) >= 6) { C.sarDegraded = true; toast.Show("Mar gruesa: la pasada SAR pierde precisión.", Pal.DeckLight); }
            Sfx.Play(Sfx.PingHollow, .25f);
            Game.Write();
            Refresh();
        }

        void Advance(float hours)
        {
            int before = Mathf.FloorToInt(C.hours / 24f);
            C.hours += hours;
            int after = Mathf.FloorToInt(C.hours / 24f);
            if (after > before)
            {
                C.abLeft = 60;
                toast.Show($"Nuevo día: 60 AB. El buque se aleja y el rastro pierde {Decay:0} puntos de IR.", Pal.DeckLight);
            }
            Refresh();
        }

        void Refresh()
        {
            float h = C.hours;
            string clouds = CaseData.Cloudy(h) ? "Nublado" : "Despejado";
            string night = CaseData.Night(h) ? "Noche" : "Día";
            topBar.text = $"<b>FASE 1 · RASTREO</b>     {Game.FormatClock(h)}     Ancho de banda <color=#3FE0D0>{C.abLeft} AB</color>     {night}, {clouds}     Douglas {CaseData.DouglasFor(C.sector, h)}     Próx. SAR: {(CaseData.SarNow(h) ? "AHORA" : (CaseData.NextSarPass(h) - h).ToString("0.#") + " h")}";

            for (int i = 0; i < layerBtns.Length; i++)
            {
                var d = CaseData.Layers[i];
                bool owned = (C.revealed & (1 << i)) != 0;
                string block = LayerBlock(i);
                float wait = owned ? 0 : HoursUntilOpen(i);
                layerBtns[i].interactable = !owned;
                UI.SetLabel(layerBtns[i], owned ? $"{d.name}: activa" : wait > 0 ? $"{d.name}: esperar {wait:0.#} h y usar ({LayerCost(i)} AB)" : $"{d.name}: {LayerCost(i)} AB");
                layerInfo[i].text = d.shows + (block != null ? $"  <color=#F2A73B>{block}</color>" : "");
            }

            var parts = new List<string>();
            int ir = selected != null ? IR(selected) : 0;
            if (selected == null)
            {
                irText.text = zoomed ? "Selecciona un buque en el mapa." : $"Abre el sector {CaseData.Sectors[C.sector].name} en el globo.";
                dossier.text = "";
            }
            else
            {
                irText.text = $"<b>{selected.name}</b>: IR <color={(ir >= CaseData.IrToScan ? "#6CFF8A" : "#F2A73B")}>{ir}</color> / {CaseData.IrToScan} para escanear";
                var sb = new System.Text.StringBuilder();
                sb.AppendLine($"{selected.type}. {selected.flag}.");
                foreach (var a in selected.anomalies)
                {
                    if (CaseData.LayerVisible(selected, a, C.revealed, h))
                        sb.AppendLine($"<color=#F2A73B>+{a.weight * a.conf * selected.mRoute:0}</color> {a.name}: {a.detail}");
                }
                if (sb.Length == 0 || selected.anomalies.Length == 0) sb.AppendLine("Sin anomalías detectadas.");
                if ((C.revealed & (1 << CaseData.LayerOptical)) != 0) sb.AppendLine("<color=#3FE0D0>Óptica:</color> " + selected.optical);
                sb.Append($"<color=#6F828A>IR = min(100, Σ w·c × M_ruta {selected.mRoute:0.0})</color>");
                dossier.text = sb.ToString();
            }
            irBar.Set(ir / 100f);
            deploy.interactable = selected != null && ir >= CaseData.IrToScan;

            // Objetivo guiado del sector activo.
            string targetName = CaseData.TargetFor(C.sector).name;
            string secName = CaseData.Sectors[C.sector].name;
            string o;
            if (!zoomed) o = $"<b>Lo que sabemos</b>\n{CaseData.CaseSummaryFor(C.sector)}\n\nHaz clic en cualquier <color=#3FE0D0>Sector</color> del globo.";
            else if (selected == null) o = $"<b>{secName}</b>\nUn buque ha apagado su señal. Haz clic en <color=#3FE0D0>{targetName} (última señal)</color>, o investiga otro.";
            else if (ir < CaseData.IrToScan && !selected.target) o = $"<b>{selected.name}</b>\nNo parece nuestro objetivo. Prueba con {targetName}.";
            else if (ir < CaseData.IrToScan) o = $"<b>Sube el IR a {CaseData.IrToScan}</b>\nUsa capas de satélite para confirmar sospechas. Prueba <color=#3FE0D0>{NextLayerTip()}</color>. Si hay que esperar, el botón lo hace por ti.";
            else o = "<b>Índice suficiente</b>\nPulsa <color=#6CFF8A>Desplegar lancha</color>.";
            o += "\n\n<size=15><color=#8DA2AB>Controles: Arrastrar = girar globo · Clic = seleccionar · Tab = minimizar · Esc = alejar</color></size>";
            objective.text = o;

            foreach (var m in markers) UpdateMarker(m);
            if (transshipLine != null)
            {
                bool showLink = zoomed && (Game.Has(3, 1) || (C.revealed & (1 << CaseData.LayerSAR)) != 0 || (C.revealed & (1 << CaseData.LayerOptical)) != 0);
                transshipLine.gameObject.SetActive(showLink);
            }
            cloudMat.SetColor("_Color", new Color(1, 1, 1, CaseData.Cloudy(h) ? .85f : .18f));
        }

        string NextLayerTip()
        {
            foreach (var i in new[] { CaseData.LayerSAR, CaseData.LayerVMS, CaseData.LayerVIIRS, CaseData.LayerOptical })
                if ((C.revealed & (1 << i)) == 0) return CaseData.Layers[i].name;
            return "esperar";
        }

        void UpdateMarker(Marker m)
        {
            var s = m.ship;
            bool sar = (C.revealed & (1 << CaseData.LayerSAR)) != 0;
            bool viirs = (C.revealed & (1 << CaseData.LayerVIIRS)) != 0;
            bool visible = s.ais || s.target || sar;
            float lat = (s.ais || sar) ? s.lat : s.lastLat, lon = (s.ais || sar) ? s.lon : s.lastLon;
            var pos = LatLon(lat, lon, 1.002f);
            m.go.transform.localPosition = pos; m.halo.transform.localPosition = pos * 1.0002f; m.ring.transform.localPosition = pos * 1.0004f;
            bool show = zoomed && visible;
            m.go.SetActive(show);
            m.track.gameObject.SetActive(show && (s.ais || s.target));
            m.halo.SetActive(show && viirs && (s.type.StartsWith("Potero")));
            m.ring.SetActive(show && sar);
            int ir = IR(s);
            Color c = ir >= CaseData.IrToScan ? Pal.Danger : ir >= 25 ? Pal.DeckLight : Pal.Sonar;
            if (!s.ais && !sar) c = Pal.Dim;
            m.go.GetComponent<MeshRenderer>().material.SetColor("_Color", c);
            m.label.text = !s.ais && !sar ? s.name + " (última señal)" : s.name;
            m.label.color = c;
            m.label.fontStyle = selected == s ? FontStyles.Bold | FontStyles.Underline : FontStyles.Normal;
        }

        // ---------- Bucle ----------
        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.tabKey.wasPressedThisFrame)
            {
                Sfx.Play(Sfx.Click, .35f);
                SetRightCollapsed(!rightCollapsed);
            }

            dist = Mathf.Lerp(dist, targetDist, Time.deltaTime * 2.5f);
            cam.transform.position = new Vector3(0, 0, -dist);
            cam.transform.rotation = Quaternion.identity;
            camWidth = Mathf.Lerp(camWidth, rightCollapsed ? 1f : .68f, Time.deltaTime * 8f);
            cam.rect = new Rect(0, 0, camWidth, .94f); // centra el globo en el hueco que dejan los paneles

            var mouse = Mouse.current;
            bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (mouse != null)
            {
                bool down = mouse.leftButton.isPressed, justDown = down && !wasDown;
                wasDown = down;
                if (!zoomed && !overUI && down && !justDown)
                {
                    var d = mouse.position.ReadValue() - dragLast;
                    targetRot = Quaternion.Euler(d.y * .15f, -d.x * .15f, 0) * targetRot;
                }
                dragLast = mouse.position.ReadValue();
                if (justDown && !overUI) Click(mouse.position.ReadValue());
            }
            globe.rotation = Quaternion.Slerp(globe.rotation, targetRot, Time.deltaTime * 4f);

            if (kb != null && kb.escapeKey.wasPressedThisFrame && zoomed) ZoomOut();
            UpdateLabels();
        }

        void Click(Vector2 screen)
        {
            var hits = Physics.RaycastAll(cam.ScreenPointToRay(screen), 10f);
            if (hits.Length == 0) return;
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            Vector3 toCam = (cam.transform.position - globe.position).normalized;
            foreach (var hit in hits)
            {
                // Ignora marcadores o pines que estén en la cara trasera del globo
                if (Vector3.Dot((hit.transform.position - globe.position).normalized, toCam) <= .05f) continue;
                var ms = hit.collider.GetComponent<MarkerTag>();
                if (ms != null) { selected = ms.ship; Sfx.Play(Sfx.Click, .5f); Refresh(); return; }
                var st = hit.collider.GetComponent<SectorTag>();
                if (st == null || zoomed) continue;
                if (st.sector != C.sector)
                {
                    Game.StartCase(st.sector);
                    C.revealed |= 1;
                    selected = null;
                    RebuildMarkers();
                }
                ZoomIn(st.sector);
                return;
            }
        }

        void ZoomIn(int sector)
        {
            zoomed = true; targetDist = 1.13f;
            targetRot = FaceRotation(CaseData.Sectors[sector].lat, CaseData.Sectors[sector].lon);
            foreach (var p in pins) { p.go.SetActive(false); p.label.gameObject.SetActive(false); }
            Refresh();
        }

        void ZoomOut()
        {
            zoomed = false; selected = null; targetDist = 3.9f;
            foreach (var p in pins) { p.go.SetActive(true); p.label.gameObject.SetActive(true); }
            Refresh();
        }

        void UpdateLabels()
        {
            float scale = canvas.scaleFactor;
            foreach (var p in pins)
            {
                if (!p.label.gameObject.activeSelf) continue;
                p.go.transform.rotation = cam.transform.rotation;
                bool front = Vector3.Dot(p.go.transform.position, Vector3.back) > .2f;
                p.go.GetComponent<MeshRenderer>().enabled = front;
                p.label.enabled = front;
                p.label.rectTransform.anchoredPosition = (Vector2)cam.WorldToScreenPoint(p.go.transform.position) / scale + new Vector2(24, 0);
            }
            foreach (var m in markers)
            {
                bool on = m.go.activeSelf;
                m.label.enabled = on;
                if (!on) continue;
                m.go.transform.rotation = cam.transform.rotation;
                m.halo.transform.rotation = cam.transform.rotation;
                m.ring.transform.rotation = cam.transform.rotation * Quaternion.Euler(0, 0, 45);
                m.label.rectTransform.anchoredPosition = (Vector2)cam.WorldToScreenPoint(m.go.transform.position) / scale + new Vector2(40, 0);
            }
        }
    }
}
