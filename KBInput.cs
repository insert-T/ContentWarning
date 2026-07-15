using UnityEngine;

namespace ContentWarning
{
    /// <summary>
    /// Компонент для обработки ввода клавиатуры в NoClip режиме
    /// Полностью скопирован из вашего старого кода
    /// </summary>
    public class KBInput : MonoBehaviour
    {
        public Vector3 movement = Vector3.zero;
        public Vector3 lookDirection = Vector3.forward;
        public Vector3 lookDirectionRight = Vector3.right;
        public Vector3 lookDirectionUp = Vector3.up;
        public float movementSpeed = 10f;

        public void Configure(Vector3 forward, Vector3 right, Vector3 up)
        {
            lookDirection = forward;
            lookDirectionRight = right;
            lookDirectionUp = up;
        }

        private void Update()
        {
            // Получаем ввод с клавиатуры
            float horizontal = Input.GetAxis("Horizontal");
            float vertical = Input.GetAxis("Vertical");
            float upDown = 0f;

            // Вверх/вниз (Пробел и Shift)
            if (Input.GetKey(KeyCode.Space)) upDown = 1f;
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) upDown = -1f;

            // Вычисляем движение в мировых координатах
            Vector3 moveDirection = (lookDirection * vertical + lookDirectionRight * horizontal + lookDirectionUp * upDown);
            
            if (moveDirection.magnitude > 1f)
                moveDirection.Normalize();

            movement = moveDirection * movementSpeed;
        }
    }
}