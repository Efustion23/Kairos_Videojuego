using UnityEngine;

namespace Kairos
{
    public partial class InfiltrationController
    {
        void SetOverlay(Mode m)
        {
            mode = m;
            PlaceToast(m == Mode.Dialog);
            UI.Clear(overlay);
            overlay.gameObject.SetActive(true);
            Time.timeScale = 0;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }

        void CloseOverlayKeep() { UI.Clear(overlay); }

        /// En un diálogo el panel ocupa la derecha: los avisos van a la mitad libre.
        void PlaceToast(bool aside)
        {
            var r = (RectTransform)toast.transform;
            r.anchorMin = new Vector2(aside ? .02f : .2f, .68f);
            r.anchorMax = new Vector2(aside ? .5f : .8f, .84f);
        }

        public void CloseOverlay()
        {
            if (player.motion != null) player.motion.lookTarget = null;
            PlaceToast(false);
            UI.Clear(overlay);
            overlay.gameObject.SetActive(false);
            Time.timeScale = 1;
            mode = Mode.Play;
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        }

        void OpenBriefcase()
        {
            SetOverlay(Mode.Menu);
            var p = UI.Panel(overlay, new Vector2(.14f, .06f), new Vector2(.86f, .94f));
            var s = UI.Scroll(p.transform, Vector2.zero, Vector2.one);

            // Cabecera de Maletín Forense Estanco (Alexander - S14-1)
            var evIds = C.evidence.ConvertAll(e => e.id);
            int oitIds = CaseData.CountIndicators(evIds);
            UI.Line(s, $"MALETÍN ESTANCO KAIROS · {C.evidence.Count}/{CaseData.MaxEvidence} RANURAS", 30, Pal.Sealed, true);
            UI.Line(s, $"Expediente: <b>{CaseData.CaseFileCodeFor(C.sector)}</b>  |  Buque: <b>{CaseData.TargetFor(C.sector).name}</b> ({CaseData.FormatGps(C.sector)})  |  Agente: {Game.Inspector}", 17, Pal.Dim);

            var evBar = UI.NewBar(s, Pal.Sealed, 8);
            evBar.Set((float)C.evidence.Count / CaseData.MaxEvidence);
            UI.Line(s, $"Índice de Carga Probatoria: <b>{(float)C.evidence.Count / CaseData.MaxEvidence * 100:0}%</b> · Cadena de Custodia: <color=#3FE0D0>SHA-256 VERIFICADA</color> · Indicadores OIT: <b>{oitIds}/11</b>", 16, Pal.Sonar);
            UI.Line(s, CaseData.BriefcaseReadinessSummary(evIds, C.sector), 16, Pal.Text);

            // Cuadrícula 5x3 de 15 ranuras estancas con sello criptográfico
            var gridGo = new GameObject("MaletinGrid", typeof(RectTransform), typeof(UnityEngine.UI.GridLayoutGroup), typeof(UnityEngine.UI.LayoutElement));
            gridGo.transform.SetParent(s, false);
            var glg = gridGo.GetComponent<UnityEngine.UI.GridLayoutGroup>();
            glg.constraint = UnityEngine.UI.GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 5;
            glg.cellSize = new Vector2(228, 92);
            glg.spacing = new Vector2(8, 8);
            glg.childAlignment = TextAnchor.UpperCenter;
            var gridLe = gridGo.GetComponent<UnityEngine.UI.LayoutElement>();
            gridLe.minHeight = 300;
            gridLe.preferredHeight = 300;

            for (int slot = 0; slot < CaseData.MaxEvidence; slot++)
            {
                bool filled = slot < C.evidence.Count;
                Color slotBg = filled ? new Color(.04f, .16f, .14f, .95f) : new Color(.04f, .07f, .10f, .72f);
                var cellGo = new GameObject($"Ranura_{slot + 1:00}", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                cellGo.transform.SetParent(gridGo.transform, false);
                cellGo.GetComponent<UnityEngine.UI.Image>().color = slotBg;
                var outline = cellGo.AddComponent<UnityEngine.UI.Outline>();
                outline.effectColor = filled ? Pal.Sealed : new Color(.22f, .30f, .36f, .6f);
                outline.effectDistance = new Vector2(1.5f, -1.5f);

                string cellText;
                if (filled)
                {
                    var ev = C.evidence[slot];
                    var d = CaseData.Evidence(ev.id);
                    string shaShort = string.IsNullOrEmpty(ev.sha) ? "N/A" : ev.sha.Substring(0, Mathf.Min(12, ev.sha.Length));
                    cellText = $"<size=12><color=#6CFF8A>#{slot + 1:00} · [{d.cat}] SELLADA</color></size>\n<b>{d.title}</b>\n<size=11><color=#3FE0D0>SHA-256: {shaShort}…</color></size>";
                }
                else
                {
                    cellText = $"<size=12><color=#5B6E78>#{slot + 1:00} · RANURA ESTANCA</color></size>\n<size=13><color=#4B5D66>Vacía</color></size>";
                }
                var txt = UI.Text(cellGo.transform, cellText, 14, filled ? Pal.Text : Pal.Dim, TMPro.TextAlignmentOptions.Center);
                txt.margin = new Vector4(6, 4, 6, 4);
            }

            if (C.evidence.Count == 0)
                UI.Line(s, "\nMaletín vacío. Explora el buque, acércate a documentos o bitácoras y mantén pulsado E para fotografiar y sellar digitalmente.", 19, Pal.Dim);
            else
            {
                UI.Line(s, "\n<b>Detalle Criptográfico de Pruebas Aseguradas:</b>", 20, Pal.Text);
                foreach (var ev in C.evidence)
                {
                    var d = CaseData.Evidence(ev.id);
                    string catTag = d.cat == 'A' ? "CLAVE" : d.cat == 'B' ? "CORROBORACIÓN" : "TESTIMONIO";
                    string shaDisplay = string.IsNullOrEmpty(ev.sha) ? "N/A" : ev.sha.Substring(0, Mathf.Min(20, ev.sha.Length));
                    UI.Line(s, $"<color=#3FE0D0>[{catTag}]</color> <b>{d.title}</b> — {(Game.S.omitSensitive ? d.descSafe : d.desc)}\n<size=14><color=#6CFF8A>[OK] SELLO SHA-256: {shaDisplay}…</color>  ·  <color=#8DA2AB>{ev.stamp}</color></size>", 17);
                }
            }

            UI.Line(s, "\nOpciones de Extracción y Salida", 22, Pal.DeckLight, true);
            UI.Line(s, "- Vía Popa: Regresar a la lancha semirrígida (sigilo total y cero sospecha).\n- Vía Puente: Neutralizar al capitán y tomar la consola de navegación para incautación completa.\n- Vía Patrullera: Extracción de emergencia en 60 s (alerta al buque).", 17, Pal.Dim);
            if (patrolT < 0)
                UI.Btn(s, "Llamar a la patrullera aliada de apoyo", () => { CloseOverlay(); CallPatrol(); }, Pal.DeckLight, 20, 44);
            UI.Btn(s, "Cerrar Maletín (Tab o Esc)", CloseOverlay, Pal.Dim, 18, 40);
        }

        void OpenPause()
        {
            SetOverlay(Mode.Menu);
            toast.Show(""); // el aviso que estaba en pantalla no se monta sobre el título
            var s = UI.FitPanel(overlay, new Vector2(.5f, .5f), new Vector2(.5f, .5f), 900, 30, 10);

            // Cabecera estilizada de Pausa (Alexander - S15-1)
            UI.Line(s, "KAIROS · OPERACIÓN EN PAUSA", 32, Pal.Sonar, true);
            UI.Line(s, $"{CaseData.TargetFor(C.sector).name}  ·  {CaseData.Sectors[C.sector].name}  ·  {Game.Inspector}", 18, Pal.Dim);

            // Resumen de estado de misión
            UI.Line(s, $"Pruebas selladas <color=#6CFF8A><b>{C.evidence.Count}/{CaseData.MaxEvidence}</b></color>   ·   Pruebas A <color=#6CFF8A><b>{Game.CountCategoryA()}</b></color>   ·   Mar <color=#3FE0D0><b>Douglas {Ocean.Douglas:0.0}</b></color>", 20, Pal.Text);

            // Guía de Controles y Usabilidad, en dos columnas
            UI.Line(s, "CONTROLES", 17, Pal.DeckLight, true);
            var cols = UI.HStack(s, 112, 24);
            UI.Line(cols, "<color=#3FE0D0>WASD</color>  moverse\n<color=#3FE0D0>C / Ctrl</color>  agacharse\n<color=#3FE0D0>Shift</color>  correr\n<color=#3FE0D0>Clic der.</color>  cámara forense", 18, Pal.Text);
            UI.Line(cols, "<color=#3FE0D0>E</color>  usar · cortar · fotografiar\n<color=#3FE0D0>F</color>  visor térmico-acústico\n<color=#3FE0D0>Q</color>  aturdir / bloqueador\n<color=#3FE0D0>Tab</color>  maletín forense", 18, Pal.Text);

            var btns = UI.HStack(s, 52, 12);
            UI.Btn(btns, "Reanudar misión", CloseOverlay, Pal.Sealed, 21, 52);
            UI.Btn(btns, "Volver a la base (se guarda)", Game.GoToMenu, Pal.Dim, 19, 52);
        }

        public void OpenExitMenu()
        {
            SetOverlay(Mode.Menu);
            var s = UI.FitPanel(overlay, new Vector2(.5f, .5f), new Vector2(.5f, .5f), 860, 28, 12);
            UI.Line(s, "Salida por popa", 34, Pal.Sonar, true);
            int here = 0;
            foreach (var n in people)
                if (!n.State.rescued && n.State.following && Vector3.Distance(n.transform.position, player.transform.position) < 14f) here++;
            int inBoat = InBoatCount();
            int running = 0;
            foreach (var n in people) if (n.State.escaping && !n.State.inBoat && !n.State.following) running++;
            UI.Line(s, $"En la lancha esperan {inBoat}. Te siguen {here}. Pruebas A selladas: {Game.CountCategoryA()}.", 22);
            if (running > 0)
                UI.Line(s, $"{running} {(running == 1 ? "persona sigue" : "personas siguen")} de camino a popa: si zarpas ahora, se quedan a bordo.", 19, Pal.DeckLight);
            if (here + inBoat > 0)
                UI.Btn(s, $"Bajar a la lancha y zarpar con {here + inBoat}", () => { Time.timeScale = 1; Finish(2); }, Pal.Sealed, 22, 52);
            else
                UI.Line(s, "Nadie va contigo. Habla con las personas retenidas y diles que corran a la lancha.", 20, Pal.Dim);
            if (inBoat == 0)
                UI.Btn(s, "Retirarme yo (conservo pruebas; las víctimas quedan pendientes)", () =>
                {
                    Time.timeScale = 1;
                    ShowResult(0, "Te retiras del buque. Conservas las pruebas selladas. Las víctimas quedan pendientes.");
                }, Pal.DeckLight, 21, 50);
            UI.Btn(s, "Seguir a bordo", CloseOverlay, Pal.Dim);
        }

        public void Finish(int exit)
        {
            if (mode == Mode.Result) return;
            C.exitUsed = exit;
            foreach (var n in people)
            {
                var st = n.State;
                st.escaping = false;
                if (st.rescued) continue;
                bool saved = st.inBoat || (exit == 2
                    ? st.following && Vector3.Distance(n.transform.position, player.transform.position) < 14f
                    : st.freed); // patrullera o puente asegurado; quien ya está en la lancha sale siempre contigo
                if (saved) { st.rescued = true; Game.AddReputation(5); }
            }
            string text = exit == 1 ? "La patrullera aliada aborda el buque. Quienes estaban libres salen con ella. El capitán ha tenido tiempo de deshacerse de lo que no sellaste."
                : exit == 2 ? "Bajas a la lancha, donde te esperan quienes decidieron salir, y zarpas en silencio. El buque no se entera hasta el amanecer."
                : "Con el capitán fuera de juego, tomas el puente y fuerzas la entrada a puerto. Es la mayor baza que puedes llevar al tribunal.";
            ShowResult(exit, text);
        }

        void ShowResult(int exit, string text)
        {
            SetOverlay(Mode.Result);
            Time.timeScale = 1;
            player.enabled = false;
            routeLine.positionCount = 0;
            C.boarded = false; C.hasCheckpoint = false; // la próxima incursión empieza por el abordaje
            int a = Game.CountCategoryA();
            // Tras la patrullera o el puente, el buque ya no está en alta mar: lo que queda es el tribunal.
            if (a >= 1 && (exit == 1 || exit == 3)) C.phase = 4;
            var p = UI.Panel(overlay, new Vector2(.22f, .1f), new Vector2(.78f, .9f));
            var s = UI.Scroll(p.transform, Vector2.zero, Vector2.one);
            UI.Line(s, exit == 0 ? "Fuera del buque" : "Salida: " + CaseData.ExitNames[exit], 34, Pal.Sonar, true);
            UI.Line(s, text, 22);
            UI.Line(s, $"Pruebas selladas: {C.evidence.Count}  ·  Categoría A: {a}  ·  Perdidas: {C.burned.Count}", 21, Pal.ThermHot);
            int reachable = CaseData.MaxIndicators(C.burned);
            if (reachable < CaseData.Indicators.Length)
                UI.Line(s, $"Con lo perdido, el máximo posible es {reachable} de {CaseData.Indicators.Length} indicadores: la Condena queda fuera de alcance.", 20, Pal.DeckLight);
            foreach (var n in people)
            {
                var st = n.State;
                UI.Line(s, $"{n.Def.name}: {(st.rescued ? "<color=#6CFF8A>a salvo</color>" : "<color=#F2A73B>pendiente, sigue a bordo</color>")}", 21);
            }
            bool someoneLeft = System.Array.Exists(people, n => !n.State.rescued);
            if (a >= 1)
            {
                UI.Line(s, "Qué sigue: en el tribunal usarás estas pruebas para conectar el buque con su dueño real.", 21, Pal.Dim);
                UI.Btn(s, "Llevar las pruebas al tribunal: Fase 4", () => Game.GoToPhase(4), Pal.Sealed, 24, 56);
            }
            else
                UI.Line(s, "Sin al menos una prueba de categoría A el caso no llega al tribunal: vuelve a abordar.", 21, Pal.Danger);
            if (a == 0 || (exit == 0 && someoneLeft))
                UI.Btn(s, a == 0 && exit == 1 ? "Volver al buque retenido a documentar (al menos 6 h después)" : "Volver a abordar (al menos 6 h después)", () => { C.hours += 6; Game.GoToPhase(3); }, Pal.DeckLight, 22, 50);
            UI.Btn(s, "Volver a la base", Game.GoToMenu, Pal.Dim, 20, 46);
            Game.Write();
        }
    }
}
