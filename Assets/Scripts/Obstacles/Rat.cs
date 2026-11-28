using System.Collections;
using UnityEngine;

namespace HouseCreators
{
    // Крыса на чердаке: обходит один и тот же замкнутый маршрут (мимо входа в светильник и крысиной дыры),
    // на некоторых точках останавливается и принюхивается. Высоту берёт лучом вниз — перелезает через балки.
    // Модель без скелета, поэтому «походка» сделана кодом: тело подпрыгивает и покачивается, наклоняется по полу.
    //
    // Заметила игрока (ближе sightRadius и видно — луч от глаз не перекрыт) — пищит и бежит к нему.
    // Потеряла (дальше loseRadius, долго не видно или не пройти) — возвращается к ближайшей точке маршрута,
    // до которой можно дойти, и продолжает обход. Через высокие преграды, обрывы (дыры в полу) и под низкие
    // перекрытия (вентиляционный короб, корпус светильника) крыса не идёт — там от неё можно укрыться.
    // Коснулась игрока — укус, игрок на старте (как с мышеловкой).
    public class Rat : MonoBehaviour
    {
        [System.Serializable]
        public struct Waypoint
        {
            public Vector3 position;   // высота не важна — крыса идёт по полу
            public float sniff;        // сколько секунд принюхиваться на этой точке
        }

        public Waypoint[] path;
        public Transform body;           // модель: её качаем, сам объект двигается по маршруту
        public float speed = 7f;
        public float turnSpeed = 220f;   // градусов в секунду
        public float length = 4f;        // длина туловища: точки под носом и под хвостом для наклона по полу
        public float height = 2.4f;      // столько места нужно над полом
        public float maxStep = 1.6f;     // выше — не залезет (балка 1.5 — можно), ниже — не спрыгнет
        public Vector3 biteHalfSize = new Vector3(0.9f, 1.2f, 2.6f);

        [Header("Погоня")]
        public float sightRadius = 15f;
        public float loseRadius = 24f;
        public float chaseSpeed = 8f;    // быстрее шага игрока (6), медленнее бега (10)
        public float forgetUnseen = 4f;  // столько секунд не видно — теряет
        public float giveUpBlocked = 3f; // столько секунд не приближается к игроку (упёрлась) — теряет
        public float ignoreAfterLose = 6f; // потеряв, столько секунд не замечает игрока (уходит на маршрут)

        [Header("Звук")]
        public AudioClip squeak;
        public AudioClip[] steps;
        public float stepInterval = 0.22f;

        int target;
        float sniffLeft, groundY, nextStep, gait;
        bool biting, chasing;
        float unseenTime, blockedTime, stuckTime, closest, ignoreUntil;
        Vector3 bodyRest;
        Transform player;
        AudioSource voice, feet;

        public bool Chasing => chasing;
        public bool Alive { get; private set; } = true;
        public Vector3 Nose => transform.position + transform.forward * length * 0.5f;

        // Попалась в мышеловку: замирает и ложится на бок
        public void Die()
        {
            if (!Alive) return;
            Alive = false;
            chasing = false;   // укус, если уже начался, доигрывает сам — иначе игрок остался бы обездвижен
            if (squeak != null) voice.PlayOneShot(squeak, GameAudio.Sfx);
            feet.Stop();
            LieDown();
        }

        // Загрузка сохранения: крыса уже поймана — лежит там, где её прихлопнуло
        public void RestoreDead(Vector3 position, Quaternion rotation)
        {
            Alive = false;
            transform.SetPositionAndRotation(position, rotation);
            groundY = position.y;
            LieDown();
        }

        void LieDown()
        {
            if (body == null) return;
            if (bodyRest == Vector3.zero) bodyRest = body.localPosition;
            body.localRotation = Quaternion.Euler(0f, 180f, 90f);   // на боку
            body.localPosition = bodyRest;
            // Опускаем/поднимаем так, чтобы бок лёг на пол, а не провалился в него
            var r = body.GetComponent<Renderer>();
            if (r != null) body.position += Vector3.up * (transform.position.y - r.bounds.min.y);
        }

        void Start()
        {
            bodyRest = body.localPosition;
            groundY = transform.position.y;
            voice = NewSource(1f, 60f);
            feet = NewSource(0.35f, 35f);
            feet.pitch = 1.8f;   // шаги игрока, только выше и тише — мелкие быстрые лапки
            var p = FindFirstObjectByType<TinyPlayerController>();
            if (p != null) player = p.transform;
        }

        AudioSource NewSource(float volume, float maxDistance)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.maxDistance = maxDistance;
            source.volume = volume;
            return source;
        }

        void Update()
        {
            if (!Alive || GamePause.IsPaused || path == null || path.Length < 2) return;
            float dt = Time.deltaTime;

            UpdateAwareness(dt);
            if (chasing && !biting) Move(player.position, chaseSpeed, dt);
            else if (sniffLeft > 0f) Sniff(dt);
            else if (Move(path[target].position, speed, dt))
            {
                sniffLeft = path[target].sniff;
                target = (target + 1) % path.Length;
            }

            FollowGround(dt);
            if (!biting) CheckBite();
        }

        // ---------- Заметила / потеряла ----------

        Vector3 Eye => transform.position + Vector3.up * height * 0.75f + transform.forward * length * 0.5f;
        Vector3 PlayerCenter => player.position + Vector3.up * 0.9f;

        bool SeesPlayer() =>
            !Physics.Linecast(Eye, PlayerCenter, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        void UpdateAwareness(float dt)
        {
            if (player == null || biting) return;
            float dist = Vector3.Distance(Eye, PlayerCenter);

            if (!chasing)
            {
                if (Time.time >= ignoreUntil && dist < sightRadius && SeesPlayer())
                {
                    chasing = true;
                    PlayStats.Log("Крыса заметила игрока и погналась");
                    sniffLeft = 0f;
                    unseenTime = blockedTime = stuckTime = 0f;
                    closest = dist;
                    if (squeak != null) voice.PlayOneShot(squeak, GameAudio.Sfx);
                }
                return;
            }

            // Упёрлась: если за giveUpBlocked секунд не подобралась к игроку хоть на полметра — сдаётся
            // (шаги вбок вдоль преграды не считаются)
            if (dist < closest - 0.5f) { closest = dist; stuckTime = 0f; }
            else stuckTime += dt;

            unseenTime = SeesPlayer() ? 0f : unseenTime + dt;
            if (dist > loseRadius || unseenTime > forgetUnseen || stuckTime > giveUpBlocked) LoseTrack();
        }

        // Возврат на маршрут: к ближайшей точке, до которой можно дойти по прямой (если таких нет — к ближайшей)
        void LoseTrack()
        {
            if (chasing && !biting) PlayStats.Log("Крыса потеряла игрока и вернулась на маршрут");
            chasing = false;
            blockedTime = unseenTime = stuckTime = 0f;
            ignoreUntil = Time.time + ignoreAfterLose;
            int best = -1, nearest = 0;
            float bestDist = float.MaxValue, nearestDist = float.MaxValue;
            for (int i = 0; i < path.Length; i++)
            {
                float d = Flat(path[i].position - transform.position).magnitude;
                if (d < nearestDist) { nearestDist = d; nearest = i; }
                if (d < bestDist && Reachable(transform.position, path[i].position)) { bestDist = d; best = i; }
            }
            target = best >= 0 ? best : nearest;
        }

        // ---------- Движение ----------

        // Шаг к цели. true — дошла. Если впереди не пройти (высоко, обрыв, низкий потолок) — стоит на месте.
        bool Move(Vector3 goal, float moveSpeed, float dt)
        {
            Vector3 to = Flat(goal - transform.position);
            if (to.magnitude < 0.4f) return true;

            // Поворачивает на ходу; на крутом повороте притормаживает
            var look = Quaternion.LookRotation(to);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0f, look.eulerAngles.y, 0f), turnSpeed * dt);
            Vector3 forward = Flat(transform.forward).normalized;
            float facing = Mathf.Clamp01(Vector3.Dot(forward, to.normalized));
            Vector3 step = Vector3.ClampMagnitude(forward * moveSpeed * Mathf.Lerp(0.3f, 1f, facing) * dt, to.magnitude);

            // Проверяем место под носом: туда встанет голова на следующем шаге
            if (!CanStand(transform.position + step + forward * length * 0.5f, groundY))
            {
                blockedTime += dt;
                Sniff(dt);
                return false;
            }
            blockedTime = 0f;
            transform.position += step;

            // Походка: быстрые подскоки тела и покачивание с боку на бок
            gait += dt * moveSpeed * 1.6f;
            body.localPosition = bodyRest + Vector3.up * Mathf.Abs(Mathf.Sin(gait)) * 0.12f;
            body.localRotation = Quaternion.Euler(0f, 180f + Mathf.Sin(gait * 0.5f) * 4f, Mathf.Sin(gait) * 3f);

            if (Time.time >= nextStep && steps != null && steps.Length > 0)
            {
                feet.PlayOneShot(steps[Random.Range(0, steps.Length)], GameAudio.Sfx);
                nextStep = Time.time + stepInterval / Mathf.Max(0.5f, moveSpeed / speed);
            }
            return false;
        }

        // Можно ли тут стоять: пол не выше/ниже maxStep от текущего и над ним хватает места
        bool CanStand(Vector3 at, float fromY)
        {
            if (!GroundAt(at, out float g) || Mathf.Abs(g - fromY) > maxStep) return false;
            return !Physics.Raycast(new Vector3(at.x, g + 0.1f, at.z), Vector3.up, height,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        // Путь по прямой: пробуем шагами по метру, как будто идём
        bool Reachable(Vector3 from, Vector3 to)
        {
            Vector3 d = Flat(to - from);
            int n = Mathf.CeilToInt(d.magnitude);
            float y = groundY;
            for (int i = 1; i <= n; i++)
            {
                var p = from + d * (i / (float)n);
                if (!CanStand(p, y)) return false;
                GroundAt(p, out y);
            }
            return true;
        }

        // Остановилась и принюхивается: нос вверх-вниз, голова вертится
        void Sniff(float dt)
        {
            if (!chasing) sniffLeft -= dt;
            float t = Time.time;
            body.localPosition = bodyRest;
            body.localRotation = Quaternion.Euler(Mathf.Sin(t * 9f) * 3f - 4f, 180f + Mathf.Sin(t * 1.7f) * 20f, 0f);
        }

        // Высота и наклон по полу: лучи вниз под серединой, носом и хвостом (через балки — вверх и вниз)
        void FollowGround(float dt)
        {
            float mid = GroundAt(transform.position, out float g) ? g : groundY;
            groundY = Mathf.MoveTowards(groundY, mid, 8f * dt);
            var p = transform.position;
            transform.position = new Vector3(p.x, groundY, p.z);

            float front = GroundAt(transform.position + transform.forward * length * 0.35f, out g) ? g : groundY;
            float back = GroundAt(transform.position - transform.forward * length * 0.35f, out g) ? g : groundY;
            float pitch = Mathf.Atan2(back - front, length * 0.7f) * Mathf.Rad2Deg;
            var e = transform.eulerAngles;
            transform.rotation = Quaternion.Euler(Mathf.LerpAngle(e.x, Mathf.Clamp(pitch, -35f, 35f), 10f * dt), e.y, 0f);
        }

        // Пол под точкой. Игрок — на слое Ignore Raycast, луч его не видит; триггеры (зоны) пропускаем.
        // Нет пола в пределах 6 вниз — значит, там дыра
        bool GroundAt(Vector3 at, out float y)
        {
            bool hit = Physics.Raycast(new Vector3(at.x, groundY + 4f, at.z), Vector3.down, out var h, 10f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            y = hit ? h.point.y : groundY;
            return hit;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        // ---------- Укус ----------

        // Касание: объём вокруг крысы; игрок на слое Ignore Raycast, поэтому маска — все слои
        void CheckBite()
        {
            var center = transform.position + transform.up * biteHalfSize.y;
            var hits = Physics.OverlapBox(center, biteHalfSize, transform.rotation, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
            {
                var p = h.GetComponent<TinyPlayerController>();
                if (p != null && !p.IsRiding) { StartCoroutine(Bite(p)); return; }
            }
        }

        IEnumerator Bite(TinyPlayerController victim)
        {
            biting = true;
            if (squeak != null) voice.PlayOneShot(squeak, GameAudio.Sfx);
            victim.movementLocked = true;
            var interactor = victim.GetComponent<PlayerInteractor>();
            if (interactor != null) interactor.ShowMessage("Крыса тебя поймала!", 2f);
            yield return new WaitForSeconds(0.5f);
            victim.Respawn("rat");
            victim.movementLocked = false;
            LoseTrack();   // игрок на старте — крыса возвращается на маршрут
            yield return new WaitForSeconds(1f);
            biting = false;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, sightRadius);
            if (path == null) return;
            Gizmos.color = new Color(1f, 0.4f, 0.3f);
            for (int i = 0; i < path.Length; i++)
                Gizmos.DrawLine(path[i].position, path[(i + 1) % path.Length].position);
        }
    }
}
