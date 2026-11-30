using UnityEngine;
using UnityEngine.AI;

namespace Survival
{
    /// <summary>
    /// A zombie. It wanders, comes to check noises, chases what it sees, breaks closed doors
    /// it saw you go through, and gives up if you hide long enough. Faster at night.
    /// </summary>
    public class Zombie : MonoBehaviour
    {
        enum State { Idle, Wander, Investigate, Chase, Search, BashDoor, Dead }

        NavMeshAgent agent;
        State state = State.Wander;
        float health = GameConfig.ZombieHealth;
        Vector3 lastKnown;
        float stateTimer, thinkTimer, attackTimer, lungeTimer, lostSight, stuckTimer, offMeshTimer, deadTimer;
        bool pendingHit, runner, sees;
        Door door;
        Transform model, armL, armR, legL, legR;
        float anim, fall;
        System.Random rnd;

        public bool IsDead => state == State.Dead;
        public bool IsChasing => state == State.Chase || state == State.BashDoor;

        static readonly Mat[] Shirts = { Mat.ClothRed, Mat.ClothBlue, Mat.ClothGreen, Mat.ClothGray, Mat.ClothBrown, Mat.White, Mat.Black };

        public static Zombie Create(Transform parent, Vector3 pos, System.Random r, bool night)
        {
            var go = new GameObject("Zombie");
            go.layer = Layers.Zombie;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, (float)r.NextDouble() * 360f, 0);

            var capsule = go.AddComponent<CapsuleCollider>();
            capsule.height = 1.8f; capsule.radius = 0.3f; capsule.center = new Vector3(0, 0.9f, 0);
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            var z = go.AddComponent<Zombie>();
            z.rnd = r;
            z.runner = r.NextDouble() < (night ? 0.18 : 0.05);
            z.BuildModel(r);

            var a = go.AddComponent<NavMeshAgent>();
            a.radius = NavMeshManager.AgentRadius;
            a.height = NavMeshManager.AgentHeight;
            a.speed = GameConfig.ZombieWalkSpeed;
            a.angularSpeed = 420f;
            a.acceleration = 14f;
            a.stoppingDistance = 1.1f;
            a.autoBraking = true;
            a.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            a.avoidancePriority = 30 + r.Next(40);
            z.agent = a;
            z.stateTimer = 1f + (float)r.NextDouble() * 3f;
            NoiseSystem.Register(z);
            return z;
        }

        void BuildModel(System.Random r)
        {
            model = new GameObject("Model").transform;
            model.SetParent(transform, false);
            Mat skin = r.NextDouble() < 0.5 ? Mat.ZombieSkin : Mat.ZombieSkinPale;
            Mat shirt = Shirts[r.Next(Shirts.Length)];
            float s = 0.92f + (float)r.NextDouble() * 0.16f;
            model.localScale = Vector3.one * s;

            legL = Limb("LegL", new Vector3(-0.11f, 0.84f, 0), new Vector3(0.18f, 0.84f, 0.2f), Mat.Pants, false);
            legR = Limb("LegR", new Vector3(0.11f, 0.84f, 0), new Vector3(0.18f, 0.84f, 0.2f), Mat.Pants, false);
            Part("Torso", new Vector3(0, 1.17f, 0), new Vector3(0.46f, 0.66f, 0.26f), shirt, true);
            Part("Head", new Vector3(0, 1.64f, 0.02f), new Vector3(0.26f, 0.28f, 0.26f), skin, true);
            armL = Limb("ArmL", new Vector3(-0.3f, 1.44f, 0), new Vector3(0.13f, 0.62f, 0.13f), skin, false);
            armR = Limb("ArmR", new Vector3(0.3f, 1.44f, 0), new Vector3(0.13f, 0.62f, 0.13f), shirt == Mat.Black ? skin : shirt, false);
        }

        void Part(string n, Vector3 pos, Vector3 size, Mat m, bool shadows)
        {
            var go = new GameObject(n);
            go.transform.SetParent(model, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            go.AddComponent<MeshFilter>().sharedMesh = PrimitiveMeshes.Cube;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = MaterialLibrary.Get(m);
            mr.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        Transform Limb(string n, Vector3 pivot, Vector3 size, Mat m, bool shadows)
        {
            var p = new GameObject(n + "Pivot").transform;
            p.SetParent(model, false);
            p.localPosition = pivot;
            var go = new GameObject(n);
            go.transform.SetParent(p, false);
            go.transform.localPosition = new Vector3(0, -size.y * 0.5f, 0);
            go.transform.localScale = size;
            go.AddComponent<MeshFilter>().sharedMesh = PrimitiveMeshes.Cube;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = MaterialLibrary.Get(m);
            mr.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return p;
        }

        // ------------------------------------------------------------------ senses
        public void HearNoise(Vector3 pos)
        {
            if (state == State.Dead || state == State.Chase || state == State.BashDoor) return;
            lastKnown = pos;
            SetState(State.Investigate);
        }

        bool CanSee(PlayerController p, bool night, bool flashlight)
        {
            Vector3 eye = transform.position + Vector3.up * 1.6f;
            Vector3 target = p.EyePosition - Vector3.up * 0.35f;
            Vector3 to = target - eye;
            float d = to.magnitude;
            float range = night ? GameConfig.ZombieSightNight : GameConfig.ZombieSightDay;
            if (p.IsCrouching) range *= 0.55f;
            if (p.IsSprinting) range *= 1.2f;
            if (night && flashlight) range = Mathf.Max(range, 24f);
            if (d > range) return false;
            if (d > 2.2f && Vector3.Angle(transform.forward, to) > GameConfig.ZombieFov * 0.5f) return false;
            if (Physics.Raycast(eye, to / d, out var hit, d, Layers.SightBlockers | (1 << Layers.Player), QueryTriggerInteraction.Ignore))
                return hit.collider.gameObject.layer == Layers.Player;
            return true;
        }

        // ------------------------------------------------------------------ loop
        void Update()
        {
            float dt = Time.deltaTime;
            if (state == State.Dead) { DeadUpdate(dt); return; }
            var gm = GameManager.Instance;
            bool active = gm != null && (gm.State == GameState.Playing || gm.State == GameState.Inventory) && gm.Player != null;
            if (!agent.isOnNavMesh)
            {
                offMeshTimer += dt;
                if (offMeshTimer > 4f) Destroy(gameObject);
                return;
            }
            offMeshTimer = 0f;
            agent.isStopped = !active;
            if (!active) return;

            var p = gm.Player;
            bool night = gm.DayNight.IsNight;
            thinkTimer -= dt;
            if (thinkTimer <= 0f)
            {
                thinkTimer = 0.2f;
                Think(p, night, gm.Interaction != null && gm.Interaction.FlashlightOn);
            }

            // attack
            attackTimer -= dt;
            Vector3 toP = p.transform.position - transform.position;
            float flat = new Vector2(toP.x, toP.z).magnitude;
            if (state == State.Chase && flat < 2.2f)
            {
                var look = new Vector3(toP.x, 0, toP.z);
                if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(look), 540f * dt);
            }
            if (state == State.Chase && flat < GameConfig.ZombieAttackRange && Mathf.Abs(toP.y) < 1.5f && attackTimer <= 0f && sees)
            {
                attackTimer = GameConfig.ZombieAttackCooldown;
                lungeTimer = 0.35f;
                pendingHit = true;
            }
            if (pendingHit)
            {
                lungeTimer -= dt;
                if (lungeTimer <= 0f)
                {
                    pendingHit = false;
                    if (flat < GameConfig.ZombieAttackRange + 0.5f && Mathf.Abs(toP.y) < 1.5f)
                        gm.Stats.Damage(night ? GameConfig.ZombieDamageNight : GameConfig.ZombieDamageDay, "좀비");
                }
            }
            Animate(dt);
        }

        void Think(PlayerController p, bool night, bool flashlight)
        {
            sees = CanSee(p, night, flashlight);
            if (sees)
            {
                lastKnown = p.transform.position;
                lostSight = 0f;
                if (state != State.Chase)
                {
                    if (state != State.BashDoor) NoiseSystem.Emit(transform.position, 7f); // groan alerts others
                    SetState(State.Chase);
                }
            }
            float chase = (night ? GameConfig.ZombieChaseNight : GameConfig.ZombieChaseDay) * (runner ? 1.25f : 1f);

            switch (state)
            {
                case State.Idle:
                    agent.speed = 0f;
                    stateTimer -= 0.2f;
                    if (stateTimer <= 0f) SetState(State.Wander);
                    break;
                case State.Wander:
                    agent.speed = GameConfig.ZombieWalkSpeed;
                    stateTimer -= 0.2f;
                    if (!agent.hasPath || agent.remainingDistance < 1f || stateTimer <= 0f)
                    {
                        if (rnd.NextDouble() < 0.35) SetState(State.Idle);
                        else { GoRandom(transform.position, 12f); stateTimer = 8f; }
                    }
                    break;
                case State.Investigate:
                    agent.speed = GameConfig.ZombieInvestigateSpeed * (night ? 1.3f : 1f);
                    agent.SetDestination(lastKnown);
                    if (CheckStuck()) break;
                    if (!agent.pathPending && agent.remainingDistance < 1.6f) SetState(State.Search);
                    break;
                case State.Chase:
                    agent.speed = chase;
                    agent.SetDestination(lastKnown);
                    if (!sees)
                    {
                        lostSight += 0.2f;
                        if (CheckStuck()) break;
                        if ((!agent.pathPending && agent.remainingDistance < 1.6f) || lostSight > 10f) SetState(State.Search);
                    }
                    break;
                case State.Search:
                    agent.speed = GameConfig.ZombieInvestigateSpeed;
                    stateTimer -= 0.2f;
                    if (!agent.hasPath || agent.remainingDistance < 1f) GoRandom(lastKnown, 6f);
                    if (stateTimer <= 0f) SetState(State.Wander);
                    break;
                case State.BashDoor:
                    agent.speed = 0f;
                    if (door == null || door.IsOpen)
                    {
                        door = null;
                        SetState(sees ? State.Chase : State.Investigate);
                        break;
                    }
                    var to = door.PanelCenter - transform.position; to.y = 0;
                    if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(to);
                    stateTimer -= 0.2f;
                    if (stateTimer <= 0f)
                    {
                        stateTimer = 1.2f;
                        lungeTimer = 0.35f;
                        door.Damage(GameConfig.ZombieDoorDamage);
                    }
                    break;
            }
        }

        /// <summary>Stuck behind something? Break the door if there is one, otherwise give up.</summary>
        bool CheckStuck()
        {
            bool blocked = agent.pathStatus != NavMeshPathStatus.PathComplete || (agent.velocity.sqrMagnitude < 0.05f && agent.remainingDistance > 1.6f);
            stuckTimer = blocked ? stuckTimer + 0.2f : 0f;
            if (stuckTimer > 0.8f)
            {
                var d = FindClosedDoor();
                if (d != null)
                {
                    door = d;
                    stuckTimer = 0f;
                    SetState(State.BashDoor);
                    return true;
                }
                if (stuckTimer > 5f)
                {
                    stuckTimer = 0f;
                    SetState(State.Search);
                    return true;
                }
            }
            return false;
        }

        Door FindClosedDoor()
        {
            var hits = Physics.OverlapSphere(transform.position + Vector3.up, 2.4f, 1 << Layers.Door, QueryTriggerInteraction.Ignore);
            Door best = null; float bd = float.MaxValue;
            foreach (var h in hits)
            {
                var d = h.GetComponentInParent<Door>();
                if (d == null || d.IsOpen) continue;
                float dd = (d.PanelCenter - transform.position).sqrMagnitude;
                if (dd < bd) { bd = dd; best = d; }
            }
            return best;
        }

        void GoRandom(Vector3 around, float radius)
        {
            var r = new Vector3(((float)rnd.NextDouble() * 2f - 1f) * radius, 0, ((float)rnd.NextDouble() * 2f - 1f) * radius);
            if (NavMesh.SamplePosition(around + r, out var hit, 3f, NavMesh.AllAreas)) agent.SetDestination(hit.position);
        }

        void SetState(State s)
        {
            state = s;
            stuckTimer = 0f;
            switch (s)
            {
                case State.Idle: stateTimer = 2f + (float)rnd.NextDouble() * 4f; agent.ResetPath(); break;
                case State.Wander: stateTimer = 0f; break;
                case State.Search: stateTimer = 7f; break;
                case State.BashDoor: stateTimer = 0.4f; agent.ResetPath(); break;
            }
        }

        // ------------------------------------------------------------------ damage
        public void TakeDamage(float amount, Vector3 dir)
        {
            if (state == State.Dead) return;
            health -= amount;
            var gm = GameManager.Instance;
            if (gm != null && gm.Player != null)
            {
                lastKnown = gm.Player.transform.position;
                if (state != State.Chase) SetState(State.Chase);
            }
            // knockback
            if (agent.isOnNavMesh) agent.Move(new Vector3(dir.x, 0, dir.z).normalized * 0.45f);
            if (health <= 0f) Die();
        }

        void Die()
        {
            state = State.Dead;
            NoiseSystem.Unregister(this);
            if (agent != null) agent.enabled = false;
            var col = GetComponent<Collider>();
            if (col != null) col.enabled = false;
            var gm = GameManager.Instance;
            if (gm != null)
            {
                gm.AddKill();
                if (rnd.NextDouble() < 0.2)
                {
                    var item = LootTables.RollSingle("floor_outdoor", rnd);
                    ItemPickup.Create(gm.WorldRoot, transform.position + Vector3.up * 0.2f, false, item.id, item.count, -1, null);
                }
            }
        }

        void DeadUpdate(float dt)
        {
            deadTimer += dt;
            fall = Mathf.Min(1f, fall + dt * 2.5f);
            model.localRotation = Quaternion.Euler(-88f * fall * fall, 0, 0);
            model.localPosition = new Vector3(0, -0.1f * fall, 0);
            if (deadTimer > 15f) Destroy(gameObject);
        }

        void Animate(float dt)
        {
            float speed = agent.velocity.magnitude;
            anim += dt * (2f + speed * 3.2f);
            float swing = Mathf.Sin(anim) * Mathf.Clamp01(speed / 2f) * 32f;
            legL.localRotation = Quaternion.Euler(swing, 0, 0);
            legR.localRotation = Quaternion.Euler(-swing, 0, 0);
            float lunge = lungeTimer > 0f ? Mathf.Sin((1f - lungeTimer / 0.35f) * Mathf.PI) * 45f : 0f;
            float armBase = state == State.Chase || state == State.BashDoor ? -82f : -65f;
            armL.localRotation = Quaternion.Euler(armBase + Mathf.Sin(anim * 0.5f) * 6f + lunge, 0, 4f);
            armR.localRotation = Quaternion.Euler(armBase - Mathf.Sin(anim * 0.5f) * 6f + lunge, 0, -4f);
            model.localRotation = Quaternion.Euler(6f + Mathf.Sin(anim * 0.5f) * 2f, 0, Mathf.Sin(anim * 0.5f) * 4f);
        }

        void OnDestroy() => NoiseSystem.Unregister(this);
    }
}
