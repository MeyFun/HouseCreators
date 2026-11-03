using UnityEngine;

namespace HouseCreators
{
    // Рычаг питания на пульте. Наклон влево — выключено, вправо — включено.
    // Включить можно только после того, как кнопкой выбран режим увеличения.
    public class ConsoleLever : Interactable
    {
        public CapsuleMachine machine;
        public Transform pivot;          // точка поворота у основания рычага
        public float offAngle = 25f;
        public float onAngle = -25f;
        public float turnSpeed = 200f;   // градусов в секунду

        public override string ActionText
        {
            get
            {
                if (machine.IsBusy || !machine.IsGrowMode) return "";
                return machine.IsPowered ? "Выключить" : "Включить";
            }
        }

        public override string StatusText =>
            machine.IsBusy ? "Капсула уже работает" : "Сначала включите режим увеличения кнопкой";

        public override void Interact(PlayerInteractor player) => machine.SetPower(!machine.IsPowered);

        void Update()
        {
            // Рычаг сам доводится до положения, соответствующего питанию капсулы
            float target = machine.IsPowered || machine.IsBusy ? onAngle : offAngle;
            float current = Mathf.DeltaAngle(0f, pivot.localEulerAngles.z);
            pivot.localRotation = Quaternion.Euler(0f, 0f, Mathf.MoveTowards(current, target, turnSpeed * Time.deltaTime));
        }
    }
}
