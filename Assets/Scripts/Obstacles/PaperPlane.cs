using UnityEngine;

namespace HouseCreators
{
    // Бумажный самолётик. E — сесть: летит сам по заданным точкам (плавная кривая Catmull-Rom),
    // игрок стоит на нём и может только оглядываться. Пробел — спрыгнуть на лету (падает по инерции).
    // Над столом самолётик замедляется — тут и надо спрыгнуть. Затем он перелетает шредер и падает в щель;
    // кто не спрыгнул — того затягивает вместе с ним, и игрок появляется на старте (как с мышеловкой).
    public class PaperPlane : Interactable
    {
        public Vector3[] path;               // мировые точки: старт на полке … над столом, над шредером, щель
        public float speed = 14f;
        public float slowDistance = 22f;     // последние N единиц пути — над столом — летит медленнее
        public float slowFactor = 0.5f;
        public float seatHeight = 0.2f;      // ноги игрока над осью самолётика
        public Shredder shredder;
        [HideInInspector] public PaperStack stack;

        bool flying;
        TinyPlayerController rider;
        PlayerInteractor riderInteractor;
        Vector3[] curve;                     // точки кривой с шагом по длине
        float[] distance;                    // пройденный путь до каждой точки кривой
        float travelled;

        public override string GetAction(PlayerInteractor player) => flying ? "" : "Сесть на самолётик";
        public override string GetStatus(PlayerInteractor player) => "Летит!";

        public override void Interact(PlayerInteractor player)
        {
            if (flying) return;
            rider = player.GetComponent<TinyPlayerController>();
            if (rider == null) return;
            riderInteractor = player;
            BuildCurve();
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            rider.StartRide();
            flying = true;
            GameEvents.Raise("plane_ride");
            player.ShowMessage("Пробел — спрыгнуть (над столом!)", 3f);
        }

        void Update()
        {
            if (!flying || GamePause.IsPaused) return;
            float left = distance[distance.Length - 1] - travelled;
            float current = left < slowDistance ? speed * slowFactor : speed;
            travelled += current * Time.deltaTime;
            Sample(travelled, out var pos, out var dir);
            transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir));

            // В щель шредера самолётик падает сверху, сминаясь
            left = distance[distance.Length - 1] - travelled;
            if (left < 3f) transform.localScale = Vector3.one * Mathf.Max(0.2f, left / 3f);

            if (rider != null)
            {
                rider.transform.position = pos + Vector3.up * seatHeight;
                if (GameInput.Pressed(GameAction.Jump)) Drop(dir * current * 0.5f + Vector3.up * 4f);
            }

            if (left <= 0f)
            {
                if (shredder != null) shredder.Shred();
                if (rider != null)
                {
                    // Не спрыгнул — затянуло в шредер: обратно на старт
                    rider.EndRide(Vector3.zero);
                    rider.Respawn("shredder");
                    if (riderInteractor != null) riderInteractor.ShowMessage("Затянуло в шредер! Спрыгивай над столом", 3f);
                    rider = null;
                }
                if (stack != null) stack.PlaneGone(this);
                Destroy(gameObject);
            }
        }

        void Drop(Vector3 carry)
        {
            PlayStats.Log("Спрыгнул с самолётика");
            rider.EndRide(carry);
            rider = null;
        }

        // Плотная выборка кривой, чтобы скорость была ровной по длине пути, а не по сегментам
        void BuildCurve()
        {
            const int perSegment = 24;
            int segments = path.Length - 1;
            curve = new Vector3[segments * perSegment + 1];
            distance = new float[curve.Length];
            for (int s = 0; s < segments; s++)
            {
                Vector3 p0 = path[Mathf.Max(s - 1, 0)], p1 = path[s], p2 = path[s + 1], p3 = path[Mathf.Min(s + 2, path.Length - 1)];
                for (int k = 0; k < perSegment; k++)
                    curve[s * perSegment + k] = CatmullRom(p0, p1, p2, p3, k / (float)perSegment);
            }
            curve[curve.Length - 1] = path[path.Length - 1];
            for (int i = 1; i < curve.Length; i++) distance[i] = distance[i - 1] + Vector3.Distance(curve[i - 1], curve[i]);
        }

        void Sample(float d, out Vector3 pos, out Vector3 dir)
        {
            int i = 1;
            while (i < distance.Length - 1 && distance[i] < d) i++;
            float t = Mathf.InverseLerp(distance[i - 1], distance[i], d);
            pos = Vector3.Lerp(curve[i - 1], curve[i], t);
            dir = (curve[i] - curve[i - 1]).normalized;
            if (dir == Vector3.zero) dir = transform.forward;
        }

        static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (3f * p1 - p0 - 3f * p2 + p3) * t3);
        }
    }
}
