using UnityEngine;

namespace HouseCreators
{
    // Рычаг питания на пульте. Наклон влево — выключено, вправо — включено.
    // Включить можно, только когда в отсеке все батарейки и кнопкой выбран режим увеличения.
    public class ConsoleLever : Interactable
    {
        public CapsuleMachine machine;
        public GearMechanism mechanism;  // без всех шестерёнок рычаг заклинивает
        public Transform pivot;          // точка поворота у основания рычага
        public float offAngle = 25f;
        public float onAngle = -25f;
        public float turnSpeed = 200f;   // градусов в секунду

        public override string GetAction(PlayerInteractor player)
        {
            if (machine.IsBusy || !machine.HasEnergy || !machine.IsGrowMode) return "";
            return machine.IsPowered ? "Выключить" : "Включить";
        }

        public override string GetStatus(PlayerInteractor player)
        {
            if (machine.IsBusy) return "Капсула уже работает";
            if (!machine.HasEnergy) return "В машине нет энергии";
            return "Сначала включите режим увеличения кнопкой";
        }

        public override void Interact(PlayerInteractor player)
        {
            if (!machine.IsPowered && mechanism != null && !mechanism.Complete)
            {
                mechanism.Jam(player);
                return;
            }
            machine.SetPower(!machine.IsPowered);
            PlayStats.Log(machine.IsPowered ? "Включил питание машины рычагом" : "Выключил питание машины рычагом");
        }

        void Update()
        {
            // Рычаг сам доводится до положения, соответствующего питанию капсулы
            float target = machine.IsPowered || machine.IsBusy ? onAngle : offAngle;
            float current = Mathf.DeltaAngle(0f, pivot.localEulerAngles.z);
            pivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.MoveTowards(current, target, turnSpeed * Time.deltaTime));
        }
    }
}
