using System.Collections;
using UnityEngine;

namespace HouseCreators
{
    // Игрушечный пистолет с присоской на столе со шредером.
    //  E по пистолету — повернуть на 45°. E по курку (GunTrigger) — выстрел, но только если ствол смотрит на шкаф.
    //  Присоска прилипает к дверце, от ствола к ней тянется нитка. После выстрела E по пистолету — столкнуть со стола:
    //  падая, он натягивает нитку и чуть приоткрывает дверцу шкафа.
    public class SuctionGun : Interactable
    {
        public Transform model;           // поворачивается целиком (ствол — вдоль локальной +Z)
        public Transform muzzle;          // конец ствола
        public Transform dart;            // присоска
        public Transform target;          // точка на дверце шкафа, куда должна прилипнуть присоска
        public float aimTolerance = 20f;  // градусов: насколько точно надо навести
        public Transform doorPivot;       // петли правой дверцы
        public float doorOpenAngle = 15f;
        public Vector3 slideTo;           // за ближайшим краем стола, на высоте столешницы: досюда скользит
        public Vector3 fallTo;            // где пистолет окажется на полу
        public AudioClip shotClip;

        enum Stage { Aiming, Shot, Fallen }
        Stage stage;
        bool busy;
        LineRenderer thread;
        AudioSource source;

        Quaternion doorClosed;

        void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0.7f;
            if (doorPivot != null) doorClosed = doorPivot.localRotation;
        }

        public int StageIndex => (int)stage;   // для сохранения: 0 — целимся, 1 — выстрелили, 2 — упал

        // Загрузка сохранения: поворот пистолета, присоска на дверце, нитка, упавший пистолет и приоткрытая дверца
        public void Restore(int stageIndex, Quaternion modelRotation, Vector3 position, Quaternion rotation)
        {
            stage = (Stage)Mathf.Clamp(stageIndex, 0, 2);
            if (stage == Stage.Fallen) transform.SetPositionAndRotation(position, rotation);
            model.rotation = modelRotation;
            if (stage == Stage.Aiming) return;

            CreateThread();
            dart.SetParent(target, true);
            dart.SetPositionAndRotation(target.position, target.rotation);
            if (stage == Stage.Fallen) doorPivot.localRotation = doorClosed * Quaternion.Euler(0f, doorOpenAngle, 0f);
            UpdateThread();
        }

        void CreateThread()
        {
            thread = gameObject.AddComponent<LineRenderer>();
            thread.positionCount = 2;
            thread.widthMultiplier = 0.06f;
            thread.material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = new Color(0.9f, 0.9f, 0.85f) };
        }

        public bool AimedAtTarget
        {
            get
            {
                Vector3 to = target.position - muzzle.position;
                to.y = 0f;
                Vector3 fwd = model.forward;
                fwd.y = 0f;
                return Vector3.Angle(fwd, to) <= aimTolerance;
            }
        }

        public override string GetAction(PlayerInteractor player)
        {
            if (busy) return "";
            return stage == Stage.Aiming ? "Повернуть" : stage == Stage.Shot ? "Столкнуть со стола" : "";
        }

        public override string GetStatus(PlayerInteractor player) => stage == Stage.Fallen ? "Лежит на полу, нитка натянута" : "";

        public override void Interact(PlayerInteractor player)
        {
            if (busy) return;
            if (stage == Stage.Aiming) StartCoroutine(Turn());
            else if (stage == Stage.Shot) StartCoroutine(Fall(player));
        }

        // Вызывает курок
        public void Pull(PlayerInteractor player)
        {
            if (busy || stage != Stage.Aiming) return;
            if (!AimedAtTarget)
            {
                PlayStats.Log("Выстрелил из пистолета — мимо, ствол не на шкаф");
                player.ShowMessage("Щёлк. Присоска пролетит мимо — поверни пистолет к шкафу", 2.5f);
                return;
            }
            StartCoroutine(Shoot(player));
        }

        IEnumerator Turn()
        {
            busy = true;
            PlayStats.Log("Повернул пистолет с присоской на 45°");
            Quaternion from = model.rotation, to = from * Quaternion.Euler(0f, 45f, 0f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.25f)
            {
                model.rotation = Quaternion.Slerp(from, to, t);
                yield return null;
            }
            model.rotation = to;
            busy = false;
        }

        IEnumerator Shoot(PlayerInteractor player)
        {
            busy = true;
            if (shotClip != null) source.PlayOneShot(shotClip, GameAudio.Sfx);
            CreateThread();

            dart.SetParent(null, true);
            Vector3 from = dart.position;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f)
            {
                dart.position = Vector3.Lerp(from, target.position, t);
                UpdateThread();
                yield return null;
            }
            dart.position = target.position;
            dart.rotation = target.rotation;
            dart.SetParent(target, true);   // присоска едет вместе с дверцей
            UpdateThread();
            stage = Stage.Shot;
            busy = false;
            player.ShowMessage("Присоска прилипла к шкафу!", 2f);
            PlayStats.Log("Выстрелил из пистолета — присоска прилипла к дверце шкафа");
        }

        IEnumerator Fall(PlayerInteractor player)
        {
            busy = true;
            stage = Stage.Fallen;
            PlayStats.Log("Столкнул пистолет со стола — дверца шкафа приоткрылась");
            Vector3 start = transform.position;
            Quaternion startRot = transform.rotation;
            Quaternion endRot = Quaternion.Euler(0f, startRot.eulerAngles.y + 30f, 90f);   // ложится на бок
            Quaternion doorFrom = doorPivot.localRotation, doorTo = doorFrom * Quaternion.Euler(0f, doorOpenAngle, 0f);

            // 1) Скользит по столешнице к ближайшему краю — высота не меняется, сквозь стол не уходит
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f)
            {
                transform.position = Vector3.Lerp(start, slideTo, t * t);   // разгоняется от толчка
                UpdateThread();
                yield return null;
            }

            // 2) Падает за край (парабола вниз), на лету ложится на бок, нитка дёргает дверцу
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f)
            {
                Vector3 p = Vector3.Lerp(slideTo, fallTo, t);
                p.y = Mathf.Lerp(slideTo.y, fallTo.y, t * t);
                transform.SetPositionAndRotation(p, Quaternion.Slerp(startRot, endRot, t));
                doorPivot.localRotation = Quaternion.Slerp(doorFrom, doorTo, Mathf.SmoothStep(0f, 1f, t));
                UpdateThread();
                yield return null;
            }
            transform.SetPositionAndRotation(fallTo, endRot);
            LayOnFloor();
            doorPivot.localRotation = doorTo;
            UpdateThread();
            busy = false;
            player.ShowMessage("Дверца шкафа приоткрылась", 2.5f);
        }

        // Низ модели — ровно на пол (fallTo.y), чтобы пистолет не утопал в нём и не висел над ним
        void LayOnFloor()
        {
            Bounds? body = null;
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                if (r is LineRenderer) continue;   // нитка тянется до шкафа — не часть пистолета
                if (body == null) body = r.bounds;
                else { var b = body.Value; b.Encapsulate(r.bounds); body = b; }
            }
            if (body != null) transform.position += Vector3.up * (fallTo.y - body.Value.min.y);
        }

        void LateUpdate()
        {
            if (thread != null) UpdateThread();
        }

        void UpdateThread()
        {
            thread.SetPosition(0, muzzle.position);
            thread.SetPosition(1, dart.position);
        }
    }
}
