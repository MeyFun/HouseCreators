using UnityEngine;

namespace HouseCreators
{
    // Оживляет модель учёного в защитном костюме (Protective suit man) без анимационных клипов:
    // походка, лёгкое покачивание, наклон и жест рукой к кнопке пульта.
    // Кости ищутся через гуманоидный Avatar, позы задаются в осях root: модель смотрит вперёд (+Z), право — +X.
    public class ScientistActor : MonoBehaviour
    {
        Transform armL, armR, foreL, foreR, legL, legR, calfL, calfR, spine, head;
        Quaternion restArmL, restArmR, restForeL, restForeR, restLegL, restLegR, restCalfL, restCalfR, restSpine, restHead;
        Quaternion restForeLocalL, restForeLocalR;
        Vector3 foreAxisL, foreAxisR;
        bool hasBones;

        float walkWeight, walkClock = 5.2f, walkPhase;
        float reachWeight, leanDegrees;
        float breathTime;

        public bool HasBones => hasBones;

        void Awake()
        {
            var anim = GetComponent<Animator>();
            if (anim != null)
            {
                armL = anim.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                armR = anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
                foreL = anim.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                foreR = anim.GetBoneTransform(HumanBodyBones.RightLowerArm);
                legL = anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
                legR = anim.GetBoneTransform(HumanBodyBones.RightUpperLeg);
                calfL = anim.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
                calfR = anim.GetBoneTransform(HumanBodyBones.RightLowerLeg);
                spine = anim.GetBoneTransform(HumanBodyBones.Chest);
                head = anim.GetBoneTransform(HumanBodyBones.Head);
                anim.enabled = false;   // клипов у модели нет — костями управляет этот скрипт
            }
            hasBones = armL != null && armR != null && legL != null && legR != null;
            if (!hasBones) return;
            restArmL = LocalToRoot(armL);
            restArmR = LocalToRoot(armR);
            restForeL = LocalToRoot(foreL);
            restForeR = LocalToRoot(foreR);
            restLegL = LocalToRoot(legL);
            restLegR = LocalToRoot(legR);
            restCalfL = LocalToRoot(calfL);
            restCalfR = LocalToRoot(calfR);
            restSpine = LocalToRoot(spine);
            restHead = LocalToRoot(head);

            // Локтевой сустав: ось сгиба в локальных осях кости (в T-позе сгиб идёт вперёд, вокруг Y root)
            if (foreL != null) { restForeLocalL = foreL.localRotation; foreAxisL = Quaternion.Inverse(restForeL) * Vector3.up; }
            if (foreR != null) { restForeLocalR = foreR.localRotation; foreAxisR = Quaternion.Inverse(restForeR) * Vector3.up; }
        }

        Quaternion LocalToRoot(Transform bone) => bone != null ? Quaternion.Inverse(transform.rotation) * bone.rotation : Quaternion.identity;

        // --- Управление из CinematicDirector ---

        public void SetIdle()
        {
            walkWeight = 0f;
            reachWeight = 0f;
            leanDegrees = 0f;
        }

        public void SetWalk(float weight)
        {
            walkWeight = Mathf.Clamp01(weight);
        }

        public void SetReach(float weight)
        {
            reachWeight = Mathf.Clamp01(weight);
        }

        public void SetLean(float degrees)
        {
            leanDegrees = degrees;
        }

        public void ResetPose()
        {
            walkWeight = 0f;
            walkPhase = 0f;
            reachWeight = 0f;
            leanDegrees = 0f;
            Apply();
        }

        void LateUpdate()
        {
            if (!hasBones) return;
            breathTime += Time.deltaTime;
            walkPhase += Time.deltaTime * walkClock * Mathf.Max(0.35f, walkWeight);
            Apply();
        }

        void Apply()
        {
            if (!hasBones) return;

            Quaternion root = transform.rotation;
            float s = Mathf.Sin(walkPhase) * walkWeight;
            float breath = Mathf.Sin(breathTime * 1.35f) * 1.2f;

            // Модель в A-позе: руки уже опущены примерно на 50° от горизонтали, поэтому доводим их до
            // вертикали небольшим доворотом (30°), а не на 72° — иначе кисти уходят внутрь, к бёдрам.
            // При жесте правая рука поднимается вперёд к кнопке.
            float downL = 30f;
            float downR = Mathf.Lerp(-30f, -6f, reachWeight);
            float swingL = 16f * s;
            float swingR = -16f * s - 72f * reachWeight;

            Quaternion armDeltaL = Quaternion.AngleAxis(swingL, Vector3.right) * Quaternion.AngleAxis(downL, Vector3.forward);
            Quaternion armDeltaR = Quaternion.AngleAxis(swingR, Vector3.right) * Quaternion.AngleAxis(downR, Vector3.forward);
            if (armL != null) armL.rotation = root * (armDeltaL * restArmL);
            if (armR != null) armR.rotation = root * (armDeltaR * restArmR);
            // Предплечья — дети плеч: слегка сгибаем в локте вокруг его естественной оси, а не задаём им мировую позу
            if (foreL != null) foreL.localRotation = restForeLocalL * Quaternion.AngleAxis(10f + 22f * reachWeight, foreAxisL);
            if (foreR != null) foreR.localRotation = restForeLocalR * Quaternion.AngleAxis(-(10f + 28f * reachWeight), foreAxisR);

            // Ноги: шаг вперёд-назад, колено подгибается у задней ноги
            if (legL != null) legL.rotation = root * (Quaternion.AngleAxis(-28f * s, Vector3.right) * restLegL);
            if (legR != null) legR.rotation = root * (Quaternion.AngleAxis(28f * s, Vector3.right) * restLegR);
            if (calfL != null) calfL.rotation = root * (Quaternion.AngleAxis(26f * Mathf.Clamp01(-s), Vector3.right) * restCalfL);
            if (calfR != null) calfR.rotation = root * (Quaternion.AngleAxis(26f * Mathf.Clamp01(s), Vector3.right) * restCalfR);

            // Корпус: наклон вперёд + дыхание; при жесте тянется к пульту
            if (spine != null) spine.rotation = root * (Quaternion.AngleAxis(leanDegrees + breath + 9f * reachWeight, Vector3.right) * restSpine);
            if (head != null) head.rotation = root * (Quaternion.AngleAxis(-leanDegrees * 0.5f - breath * 0.5f + 5f * reachWeight, Vector3.right) * restHead);
        }
    }
}
