using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace Kairos
{
    /// Persona retenida: tiene nombre, voz y decisión propia.
    /// Cuando le dices que se vaya, corre sola hasta la lancha: se esconde si un guardia la puede ver,
    /// retoma la carrera cuando pasa y, si la ruta está cerrada, te sigue hasta que haya paso.
    public class PersonNpc : Interactable
    {
        public string personId;
        /// Solo con modelo animado; la figura simple no tiene.
        public HumanoidMotion motion;
        NavMeshAgent agent;
        public PersonState State => Game.Person(personId);
        public PersonDef Def => CaseData.PersonDefOf(personId);

        public override string Prompt => $"[E] Hablar con {Def.name}";
        public override void Use() => InfiltrationController.I.OpenDialog(this);

        /// Sitios en la lancha (coordenadas de la lancha): en la cabina abierta, tras la consola, dos por banda.
        /// El piso de la cabina está a ~0,1 m; delante (z > 0) va la consola y detrás (z < -2) el motor.
        /// A la altura del banco (0,32 m): sentados en el piso quedaban tapados por la borda.
        static readonly Vector3[] BoatSeats = { new Vector3(-.55f, .32f, -.55f), new Vector3(.55f, .32f, -.55f), new Vector3(-.55f, .32f, -1.4f), new Vector3(.55f, .32f, -1.4f) };
        const float RunSpeed = 4.3f, SneakSpeed = 1.7f, SprintSpeed = 5.4f;
        Vector3 home; // donde estaba retenido: si lo atrapan, lo devuelven aquí

        void Start()
        {
            agent = GetComponent<NavMeshAgent>();
            home = transform.position;
            ApplySectorLook();
            if (State != null && State.inBoat) { SitInBoat(InfiltrationController.I, instant: true); return; }
            agent.enabled = true;
            // Quien sigue encerrado empieza ya sentado en el suelo, sin animación de arrodillarse al cargar.
            if (motion != null && Captive) { motion.downedQuick = true; motion.downed = true; }
        }

        /// Encerrado y sin salir todavía: espera sentado en el suelo de su celda.
        bool Captive => State != null && !State.freed && !State.following && !State.rescued && !State.escaping;

        void ApplySectorLook()
        {
            int sector = Game.S?.c?.sector ?? 0;
            Color tint = CaseData.CrewOutfitTintFor(sector, personId);
            if (tint == Color.white) return;

            var block = new MaterialPropertyBlock();
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                var mat = r.sharedMaterial;
                if (mat == null || mat.name.Contains($"_S{sector + 1}_")) continue;
                Color baseCol = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.white;
                r.GetPropertyBlock(block);
                block.SetColor("_BaseColor", baseCol * tint);
                block.SetColor("_Color", baseCol * tint);
                r.SetPropertyBlock(block);
            }
        }

        int trailIdx = -1; // por qué punto de tu rastro va
        Vector3 lastDest = Vector3.positiveInfinity;
        public void ShiftTrail(int n) { if (trailIdx >= 0) trailIdx = Mathf.Max(0, trailIdx - n); }
        public void ResetTrail() => trailIdx = -1;

        // Huida
        bool boarding, routeOk = true, warnedBlocked;
        float thinkT, routeT, calmT, stuckT, routeLen = 99f;
        int lastStep;
        GuardAI threat;
        Vector3? cover;
        NavMeshPath route;

        void Update()
        {
            var I = InfiltrationController.I;
            bool talking = I != null && I.mode == InfiltrationController.Mode.Dialog && I.DialogWith == this;
            if (motion != null)
            {
                motion.talking = talking;
                // Si sigue encerrado, al hablar se pone de pie y luego vuelve a sentarse. En la lancha va sentado.
                motion.downed = (Captive || State.inBoat) && !talking;
                motion.lookTarget = talking && I != null ? Head(I.player.transform, I.player.Crouching) : (Vector3?)null;
                Footsteps(I);
            }
            if (talking && I.player.motion != null) I.player.motion.lookTarget = Head(transform, motion != null && motion.downed);
            if (boarding || I == null || agent == null || !agent.enabled || !agent.isOnNavMesh) return;

            if (State.escaping && !State.inBoat) { Escape(I); return; }
            if (State.following)
            {
                var player = I.player;
                // Se agachan contigo, o por su cuenta si hay un guardia en alerta cerca.
                bool hide = player.Crouching || GuardAlertNear(10f);
                if (motion != null) motion.stealthCrouch = hide;
                agent.speed = hide ? 1.6f : Game.Has(2, 3) ? 4.4f : 3.1f;
                FollowTrail(I, player);
            }
            else
            {
                trailIdx = -1;
                if (motion != null) motion.stealthCrouch = false;
                if (agent.hasPath) agent.ResetPath();
            }
        }

        /// Pisadas suaves (van descalzos o con chanclas): solo se oyen de cerca y no alertan a nadie.
        void Footsteps(InfiltrationController I)
        {
            if (motion.Steps == lastStep) return;
            lastStep = motion.Steps;
            if (I == null || boarding) return;
            bool running = agent != null && agent.enabled && agent.velocity.sqrMagnitude > 6f;
            Sfx.PlayAt(Sfx.Footstep(I.OnWetDeck(transform.position)), transform.position, running ? .16f : .06f, 9f, Random.Range(1.08f, 1.22f));
        }

        // ---------- Huida a la lancha ----------

        /// Le dices que se vaya: se prepara para correr (más ágil y sin frenar en cada esquina).
        public void StartEscape()
        {
            var st = State;
            st.escaping = true; st.following = false;
            InfiltrationController.I.Followers.Remove(this);
            int order = System.Array.IndexOf(InfiltrationController.I.people, this);
            agent.autoBraking = false;
            agent.acceleration = 16f;
            agent.angularSpeed = 600f;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            agent.avoidancePriority = 30 + Mathf.Max(0, order) * 7; // no se empujan entre ellos en los pasillos
            thinkT = Random.Range(.3f, .7f); // un instante para mirar antes de salir
            routeT = 0; calmT = 1f;
        }

        void Escape(InfiltrationController I)
        {
            float dt = Time.deltaTime;
            var dock = I.BoatDock;

            // Mira alrededor cinco veces por segundo: ¿algún guardia me vería ahora?
            thinkT -= dt;
            if (thinkT <= 0) { thinkT = .2f; threat = Threat(I); }

            // ¿Hay camino hasta popa? Con una puerta cerrada, te sigue hasta que la abras.
            routeT -= dt;
            if (routeT <= 0)
            {
                routeT = 1f;
                route ??= new NavMeshPath();
                routeOk = NavMesh.CalculatePath(transform.position, dock, NavMesh.AllAreas, route) && route.status == NavMeshPathStatus.PathComplete;
                routeLen = 0;
                for (int i = 1; i < route.corners.Length; i++) routeLen += Vector3.Distance(route.corners[i - 1], route.corners[i]);
                if (!routeOk && !warnedBlocked) { warnedBlocked = true; I.Toast($"{Def.name} no encuentra paso hasta popa: te sigue hasta que lo haya.", Pal.DeckLight, 4); }
            }
            bool followYou = !routeOk;
            if (State.following != followYou)
            {
                State.following = followYou;
                if (followYou && !I.Followers.Contains(this)) I.Followers.Add(this);
                if (!followYou) { I.Followers.Remove(this); trailIdx = -1; lastDest = Vector3.positiveInfinity; }
            }

            // Si el guardia ya me ve y la lancha me queda más cerca a mí que a él, esconderse no sirve: sprint a popa.
            bool bolt = threat != null && !followYou && routeLen < 14f && routeLen + 2f < Vector3.Distance(threat.transform.position, dock)
                        && threat.Spots(transform.position + Vector3.up * 1.1f);
            Sneaking = threat != null && !followYou && !bolt;
            if (Sneaking)
            {
                // A cubierto y agachado: lo más cerca posible, fuera de la vista del guardia.
                calmT = 0;
                if (motion != null) motion.stealthCrouch = true;
                cover ??= FindCover(threat);
                agent.speed = SneakSpeed;
                if (cover.HasValue) { Go(cover.Value, 0); return; }
                // Sin cobertura y el guardia viene hacia mí: vuelve sobre sus pasos hacia la celda en vez de quedarse plantado.
                var away = home - transform.position; away.y = 0;
                var toGuard = threat.transform.position - transform.position; toGuard.y = 0;
                if (away.sqrMagnitude > 4f && toGuard.sqrMagnitude < 81f && Vector3.Dot(away, toGuard) < 0)
                {
                    if (motion != null) motion.stealthCrouch = false;
                    Sneaking = false; // va de pie y corriendo: se le ve como a cualquiera
                    agent.speed = RunSpeed;
                    Go(home, 0);
                    return;
                }
                if (agent.hasPath) agent.ResetPath(); lastDest = Vector3.positiveInfinity; FaceTowards(threat.transform.position);
                return;
            }

            // Sin peligro: un respiro a cubierto para que el guardia se aleje de verdad, y otra vez a correr.
            calmT += dt;
            if (cover.HasValue && calmT < .8f && !bolt) { Sneaking = true; return; } // sigue agachado tras la cobertura
            cover = null;

            if (followYou)
            {
                bool hide = I.player.Crouching || GuardAlertNear(10f);
                if (motion != null) motion.stealthCrouch = hide;
                agent.speed = hide ? 1.6f : Game.Has(2, 3) ? 4.4f : 3.1f;
                FollowTrail(I, I.player);
                return;
            }

            if (motion != null) motion.stealthCrouch = false;
            agent.speed = bolt ? SprintSpeed : Game.Has(2, 3) ? 4.8f : RunSpeed;
            var flat = dock - transform.position; flat.y = 0;
            if (flat.sqrMagnitude < 1.4f && Mathf.Abs(dock.y - transform.position.y) < 1f) { StartCoroutine(BoardBoat(I)); return; }
            Go(dock, 0);

            // Atascado contra algo (otra persona, una caja): recalcula la ruta.
            stuckT = agent.velocity.sqrMagnitude < .05f && agent.remainingDistance > 1f ? stuckT + dt : 0;
            if (stuckT > 1.5f) { stuckT = 0; lastDest = Vector3.positiveInfinity; agent.ResetPath(); }
        }

        /// Va corriendo hacia la lancha (no cuando ya baja por la escala): los guardias pueden verlo.
        public bool Fleeing => !boarding && State != null && State.escaping && !State.inBoat;
        /// Agachado buscando cobertura: cuesta más verlo.
        public bool Sneaking { get; private set; }

        /// Un guardia lo alcanza: lo devuelven a donde estaba retenido, el guardia queda buscando por la zona
        /// y hay que volver a hablarle para que lo intente de nuevo.
        public void Recapture(GuardAI g)
        {
            var I = InfiltrationController.I;
            var st = State;
            st.escaping = false; st.following = false; st.trust = Mathf.Max(40, st.trust - 15);
            I.Followers.Remove(this);
            cover = null; threat = null; Sneaking = false; trailIdx = -1; lastDest = Vector3.positiveInfinity;
            routeOk = true; warnedBlocked = false; routeLen = 99f;
            if (agent.isOnNavMesh) agent.ResetPath();
            agent.Warp(home);
            if (motion != null) motion.stealthCrouch = false;
            g.HearShout(g.transform.position + g.transform.forward * 2f); // se queda rastreando donde lo atrapó
            Sfx.PlayAt(Sfx.Shouts, g.transform.position + Vector3.up * 1.5f, .8f, 22f);
            I.Toast($"{g.displayName} atrapó a {Def.name} y lo devolvió a su sitio. Vuelve a hablarle.", Pal.Danger, 4.5f);
            Game.Write();
        }

        /// El guardia que haría peligrar la huida: el que me vería ya, el que viene de frente por mi pasillo
        /// o el que anda buscando cerca. El capitán cuenta igual.
        GuardAI Threat(InfiltrationController I)
        {
            var chest = transform.position + Vector3.up * 1.1f;
            GuardAI Check(GuardAI g)
            {
                if (g == null || g.IsStunned) return null;
                var to = transform.position - g.transform.position;
                float d = to.magnitude;
                if (d > 16f) return null;
                if (g.Spots(chest)) return g;
                bool clearLine = !Physics.Linecast(chest, g.transform.position + Vector3.up * 1.6f, Layers.SolidMask);
                if (d < 7f && clearLine && Vector3.Dot(g.transform.forward, to / Mathf.Max(d, .01f)) > .3f) return g;
                if (d < 9f && clearLine && g.state >= GuardState.Busqueda) return g;
                return null;
            }
            foreach (var g in I.guards) { var t = Check(g); if (t != null) return t; }
            return System.Array.IndexOf(I.guards, I.captain) < 0 ? Check(I.captain) : null;
        }

        /// Un hueco cercano en la navmesh desde el que el guardia no vería a alguien agachado,
        /// mejor cerca de mí y lejos de él.
        Vector3? FindCover(GuardAI g)
        {
            var eye = g.transform.position + Vector3.up * 1.6f;
            Vector3? best = null; float bestScore = float.MaxValue;
            for (int i = 0; i < 16; i++)
            {
                var dir = Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward;
                var p = transform.position + dir * (1.2f + (i % 4) * 1.2f);
                if (!NavMesh.SamplePosition(p, out var hit, 1f, NavMesh.AllAreas)) continue;
                if (NavMesh.Raycast(transform.position, hit.position, out _, NavMesh.AllAreas)) continue; // sin línea directa: dar la vuelta llevaría demasiado
                if (!Physics.Linecast(eye, hit.position + Vector3.up * .7f, Layers.SolidMask)) continue; // desde ahí me vería
                float score = Vector3.Distance(hit.position, transform.position) - Vector3.Distance(hit.position, g.transform.position) * .5f;
                if (score < bestScore) { bestScore = score; best = hit.position; }
            }
            return best;
        }

        /// Pasa la borda de popa, baja por la escala del casco y se sienta en la lancha.
        IEnumerator BoardBoat(InfiltrationController I)
        {
            boarding = true;
            agent.enabled = false;
            SetInteractable(false);
            if (motion != null) motion.stealthCrouch = false;

            var start = transform.position;
            var outside = I.SternEdge + Vector3.back * .6f; // por fuera de la borda, pegado al espejo de popa
            yield return MoveTo(start, outside, Vector3.Distance(start, outside) / 2.2f, 0f, Vector3.back);

            // Por la escala: de cara al casco, bajando hasta la altura de la lancha abarloada.
            var boat = I.boat;
            var low = new Vector3(outside.x, boat.position.y + 1.25f, outside.z);
            yield return MoveTo(outside, low, Mathf.Max(.8f, (outside.y - low.y) / 2.8f), 0f, Vector3.forward);

            // Un paso hacia abajo hasta su sitio; ya va con la lancha, que sube y baja con la ola.
            int seat = I.TakeBoatSeat();
            transform.SetParent(boat, true);
            var from = transform.localPosition;
            var to = BoatSeats[seat % BoatSeats.Length];
            for (float t = 0; t < 1f; )
            {
                t = Mathf.Min(1f, t + Time.deltaTime / .6f);
                transform.localPosition = Vector3.Lerp(from, to, t * t * (3 - 2 * t)) + Vector3.up * Mathf.Sin(t * Mathf.PI) * .4f;
                yield return null;
            }

            SitInBoat(I, instant: false, seat);
            Sfx.PlayAt(Sfx.Footstep(true), transform.position, .4f, 14f, 1.1f);
            I.Toast($"{Def.name} ya está en la lancha.", Pal.Sealed, 3.5f);
            Game.Write();
        }

        IEnumerator MoveTo(Vector3 from, Vector3 to, float seconds, float arc, Vector3 face)
        {
            transform.rotation = Quaternion.LookRotation(face);
            for (float t = 0; t < 1f; )
            {
                t = Mathf.Min(1f, t + Time.deltaTime / Mathf.Max(.05f, seconds));
                float e = t * t * (3 - 2 * t);
                transform.position = Vector3.Lerp(from, to, e) + Vector3.up * Mathf.Sin(t * Mathf.PI) * arc;
                yield return null;
            }
        }

        /// En la lancha: sentado, mirando a proa, moviéndose con ella. Ya no se habla con él a bordo del buque.
        /// (Con la lancha abarloada a popa, la cabina queda a uno o dos metros de la escala.)
        void SitInBoat(InfiltrationController I, bool instant, int seat = -1)
        {
            if (I == null || I.boat == null) return;
            if (seat < 0) seat = I.TakeBoatSeat();
            if (agent != null) agent.enabled = false;
            SetInteractable(false);
            transform.SetParent(I.boat, true);
            transform.localPosition = BoatSeats[seat % BoatSeats.Length];
            transform.localRotation = Quaternion.identity;
            var st = State;
            st.inBoat = true; st.escaping = false; st.following = false;
            I.Followers.Remove(this);
            if (motion != null) { motion.stealthCrouch = false; motion.downedQuick = instant; motion.downed = true; }
            boarding = true; // ya no anda: la lancha lo lleva
            CockpitLamp(I.boat);
        }

        /// Farol rojo tenue en la cabina (no ciega de noche): sin él, quien espera en la lancha no se ve.
        static void CockpitLamp(Transform boat)
        {
            if (boat.Find("FarolCabina") != null) return;
            var go = new GameObject("FarolCabina");
            go.transform.SetParent(boat, false);
            go.transform.localPosition = new Vector3(0, 1.5f, -1f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(1f, .42f, .32f); l.range = 3.8f; l.intensity = 2.3f; l.shadows = LightShadows.None;
        }

        void SetInteractable(bool on)
        {
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = on;
        }

        // ---------- Seguir al jugador ----------

        static Vector3 Head(Transform t, bool low) => t.position + Vector3.up * (low ? 1.05f : 1.62f);

        /// Va por tu rastro, punto a punto y en fila: cada uno se queda a su distancia detrás de ti.
        /// Si aún está lejos del rastro (recién liberado), primero se acerca por el camino más corto.
        void FollowTrail(InfiltrationController I, PlayerAgent player)
        {
            var trail = I.Trail;
            int idx = Mathf.Max(0, I.Followers.IndexOf(this));
            float keep = 1.8f + idx * 1.1f;
            agent.stoppingDistance = .3f;
            if (trail.Count == 0) { Go(player.transform.position, keep); return; }

            // Último punto del rastro que queda al menos 'keep' metros por detrás de ti.
            int limit = trail.Count - 1; float behind = Vector3.Distance(player.transform.position, trail[limit]);
            while (limit > 0 && behind < keep) { behind += Vector3.Distance(trail[limit], trail[limit - 1]); limit--; }

            if (trailIdx < 0)
            {
                // Engancharse al punto del rastro más cercano (de los recientes); si no hay ninguno cerca, ir directo.
                float best = 36f;
                for (int i = Mathf.Max(0, trail.Count - 150); i < trail.Count; i++)
                {
                    float d = (trail[i] - transform.position).sqrMagnitude;
                    if (d < best) { best = d; trailIdx = i; }
                }
                if (trailIdx < 0) { Go(player.transform.position, keep); return; }
            }
            while (trailIdx < limit && (trail[trailIdx] - transform.position).sqrMagnitude < 1.4f) trailIdx++;
            if (trailIdx > limit) trailIdx = limit;

            bool arrived = trailIdx == limit && (trail[limit] - transform.position).sqrMagnitude < .5f;
            if (arrived) { if (agent.hasPath) agent.ResetPath(); lastDest = Vector3.positiveInfinity; FaceTowards(player.transform.position); }
            else Go(trail[trailIdx], 0);
        }

        void Go(Vector3 dest, float stop)
        {
            if (stop > 0 && (dest - transform.position).sqrMagnitude < stop * stop)
            {
                if (agent.hasPath) agent.ResetPath();
                FaceTowards(dest);
                return;
            }
            if ((dest - lastDest).sqrMagnitude < .01f && agent.hasPath) return; // no recalcular la ruta cada frame
            lastDest = dest;
            agent.SetDestination(dest);
        }

        bool GuardAlertNear(float radius)
        {
            var I = InfiltrationController.I;
            foreach (var g in I.guards)
                if (g != null && !g.IsStunned && g.state >= GuardState.Busqueda && (g.transform.position - transform.position).sqrMagnitude < radius * radius)
                    return true;
            return false;
        }

        void FaceTowards(Vector3 p)
        {
            var d = p - transform.position; d.y = 0;
            if (d.sqrMagnitude < .01f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 120f * Time.deltaTime);
        }
    }
}
