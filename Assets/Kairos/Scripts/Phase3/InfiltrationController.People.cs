using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

namespace Kairos
{
    public partial class InfiltrationController
    {
        static string TrustWord(int t) => t < 40 ? "Desconfía" : t < 60 ? "Escucha" : t < 80 ? "Quiere hablar" : "Confía en ti";

        /// Con quién habla el jugador: esa persona usa la animación de hablar.
        public PersonNpc DialogWith { get; private set; }

        public void OpenDialog(PersonNpc npc)
        {
            DialogWith = npc;
            SetOverlay(Mode.Dialog);
            player.FaceTo(npc.transform.position, 20f); // el panel tapa la derecha
            var toPlayer = player.transform.position - npc.transform.position; toPlayer.y = 0;
            if (toPlayer.sqrMagnitude > .01f) npc.transform.rotation = Quaternion.LookRotation(toPlayer);
            var s = UI.FitPanel(overlay, new Vector2(.98f, .5f), new Vector2(1, .5f), 880, 26, 8); // a un lado: los personajes siguen a la vista
            var d = npc.Def; var st = npc.State;
            UI.Line(s, d.name, 34, Pal.Sonar, true);
            UI.Line(s, $"{d.origin}. {d.voice}", 20, Pal.Dim);

            // Módulo 03: Indicador de Traductor Neuronal (Alexander - S13-1)
            if (Game.Has(2, 4))
                UI.Line(s, "<color=#3FE0D0>[TRADUCTOR NEURONAL EN CASCO: ACTIVO]</color>", 16, Pal.Sonar, true);

            // Medidor interactivo de confianza y empatía (Alexander - S13-1)
            var trustColor = st.trust >= 60 ? Pal.Sealed : st.trust >= 40 ? Pal.ThermHot : Pal.Danger;
            UI.Line(s, $"Confianza: <b>{Mathf.Clamp(st.trust, 0, 100)}%</b> · {TrustWord(st.trust)}", 20, trustColor);
            var trustBar = UI.NewBar(s, trustColor, 8);
            trustBar.Set(Mathf.Clamp01(st.trust / 100f));
            UI.Line(s, "Hitos: 40% Acompañar · 60% Consentimiento · 80% Apoyo", 14, Pal.Dim);

            // Estado explícito de consentimiento informado del testigo (Alexander - S13-1)
            string consentText = st.testimony == 1
                ? "Consentimiento biométrico: <b>OTORGADO</b> · Testimonio sellado (SHA-256)"
                : st.testimony == 2
                    ? "Consentimiento: <b>DECLINADO</b> · Decisión del testigo respetada"
                    : st.trust >= 60
                        ? "Consentimiento: <b>LISTO PARA CONSULTAR</b> (opcional, sin presión)"
                        : $"Consentimiento: Pendiente (requiere confianza >= 60%, falta {Mathf.Max(0, 60 - st.trust)}%)";
            Color consentCol = st.testimony == 1 ? Pal.Sealed : st.testimony == 2 ? Pal.Dim : st.trust >= 60 ? Pal.Sonar : Pal.ThermHot;
            UI.Line(s, consentText, 16, consentCol);

            var said = UI.Line(s, st.talked ? "" : d.intro, 24);

            void Say(string line) { CloseOverlayKeep(); OpenDialog(npc); lastSaid.text = line; }
            lastSaid = said;

            if (!st.talked)
                UI.Btn(s, "«Soy inspector de KAIROS. No trabajo para esta empresa.»", () =>
                {
                    st.talked = true; st.trust += Game.Has(2, 4) ? 35 : 25;
                    Say(Game.Has(2, 4) ? "(El traductor del casco habla en su idioma.) " + d.intro : d.intro);
                });
            if (st.talked && !st.explained)
                UI.Btn(s, "Explicar el plan de salida y lo que puede pasar", () => { st.explained = true; st.trust += 20; Say("Te escucha sin interrumpir."); });
            if (st.freed && st.trust >= 40 && !st.escaping && !st.inBoat)
                UI.Btn(s, "«Nos vamos ya. Corre a la lancha, bajo la popa. Si ves a un guardia, escóndete.»", () =>
                {
                    npc.StartEscape();
                    Progressed();
                    Say("Asiente, mira el pasillo y sale corriendo hacia popa en cuanto cierras la conversación.");
                }, Pal.Sealed);
            if (st.trust >= 60 && st.testimony == 0)
                UI.Btn(s, "Preguntar si quiere dar testimonio (solo si quiere)", () =>
                {
                    if (!d.willTestify)
                    {
                        st.testimony = 2;
                        Game.AddReputation(2);
                        Say(d.plan + "\n<color=#7F9098>Respetas su decisión.</color>");
                        return;
                    }
                    Game.SealEvidence(d.testimonyEvidence, Gps());
                    st.testimony = 1;
                    Game.AddReputation(3);
                    Sfx.Play(Sfx.Seal, .9f);
                    Progressed();
                    Say((Game.S.omitSensitive ? d.testimonySafe : d.testimony) + "\n<color=#6CFF8A>Consiente el lector biométrico. Testimonio sellado.</color>");
                });
            if (st.trust >= 60 && st.explained && d.willTestify && !planHeard.Contains(st.id))
                UI.Btn(s, "«¿Hay algo que deba saber?»", () => { planHeard.Add(st.id); RevealPlan(st); Say(d.plan); });
            if (st.talked && !st.medkit && C.kits > 0)
                UI.Btn(s, $"Ofrecer botiquín de auxilio ({C.kits})", () => { st.medkit = true; C.kits--; st.trust += 25; player.motion.PlayKneel(); Toast("Atención médica brindada. Confianza +25.", Pal.Sealed, 4); Say("Acepta el auxilio. Por primera vez respira con calma."); });
            if (st.talked && !st.ration && C.rations > 0)
                UI.Btn(s, $"Ofrecer agua y raciones ({C.rations})", () => { st.ration = true; C.rations--; st.trust += 15; player.motion.PlayKneel(); Toast("Ración entregada. Confianza +15.", Pal.Sealed, 4); Say("Come y bebe despacio. Comparte la mitad con quien tiene al lado."); });
            if (st.trust >= 80 && !st.helped)
                UI.Btn(s, "«¿Quieres ayudarme?» (siempre puede decir que no)", () =>
                {
                    st.helped = true;
                    ActiveHelp(npc);
                    Say(d.help);
                });

            UI.Btn(s, "Cerrar (Esc)", CloseOverlay, Pal.Dim);
        }

        TextMeshProUGUI lastSaid;

        // ---------- La lancha ----------
        Vector3? boatDock, sternEdge;
        int boatSeats;

        /// Punto de la navmesh junto a la salida de popa: ahí van quienes huyen.
        public Vector3 BoatDock => boatDock ??= NavMesh.SamplePosition(exitZone.position, out var h, 4f, NavMesh.AllAreas) ? h.position : exitZone.position;

        /// Borde de popa por donde bajan a la lancha: el final de la navmesh, mirando hacia atrás desde la salida.
        public Vector3 SternEdge => sternEdge ??= NavMesh.Raycast(BoatDock, BoatDock + Vector3.back * 8f, out var h, NavMesh.AllAreas) ? h.position : BoatDock + Vector3.back * 1.5f;

        /// Un sitio libre en la lancha por persona que sube.
        public int TakeBoatSeat() => boatSeats++;

        public int InBoatCount() { int n = 0; foreach (var p in people) if (p.State.inBoat && !p.State.rescued) n++; return n; }

        readonly HashSet<string> planHeard = new HashSet<string>();

        void RevealPlan(PersonState st)
        {
            if (st.id == "rodel") { codeKnown = true; Toast("Clave de la escotilla de babor: 4-7-1-9. Ya no hace falta cortarla.", Pal.Sealed, 6); }
            if (st.id == "moussa") OpenDoorById("servicio");
        }

        void OpenDoorById(string id)
        {
            foreach (var d in doors) if (d.doorId == id && d.gameObject.activeSelf) { d.Open(true); return; }
        }

        void ActiveHelp(PersonNpc npc)
        {
            switch (npc.personId)
            {
                case "ari":
                    GuardAI nearest = null; float best = 1e9f;
                    foreach (var g in guards)
                    {
                        float dist = Vector3.Distance(g.transform.position, npc.transform.position);
                        if (!g.IsStunned && dist < best) { best = dist; nearest = g; }
                    }
                    if (nearest != null) nearest.Lure(npc.transform.position + Vector3.forward * 3);
                    Sfx.PlayAt(Sfx.Knock, npc.transform.position, 1f);
                    break;
                case "moussa": OpenDoorById("servicio"); break;
                case "rodel": distractT = Mathf.Max(distractT, 3f); nextHeel = Mathf.Min(nextHeel, 6f); break;
                case "thant": creakT = 8f; break;
            }
        }
    }
}
