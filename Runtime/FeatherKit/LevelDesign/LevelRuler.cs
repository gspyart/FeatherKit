using FeatherKit.Attributes;
using UnityEngine;

namespace FeatherKit.LevelDesign
{
    /// <summary>
    /// Линейка на уровне: два конца и расстояние между ними — мерить в редакторе щели, высоты, проёмы.
    /// Хранит концы относительно своего объекта: двигаешь объект — едет вся линейка.
    /// В игре ничего не делает; объект с тегом EditorOnly в сборку не попадает. Рисует и правит редактор.
    /// </summary>
    [FDescription("Линейка на уровне. Поставить — инструмент Ruler в Live Builder или GameObject → FeatherKit → Level Ruler. " +
                  "У выделенной линейки концы тянутся ручками; Delete — убрать.")]
    [AddComponentMenu("")]
    [DisallowMultipleComponent]
    public class LevelRuler : MonoBehaviour
    {
        [Tooltip("Начало линейки относительно объекта")]
        [SerializeField] private Vector3 localStartPoint = Vector3.left * 0.5f;

        [Tooltip("Конец линейки относительно объекта")]
        [SerializeField] private Vector3 localEndPoint = Vector3.right * 0.5f;


        // ── Концы в мире ─────────────────────────────────────────────────

        public Vector3 StartPoint
        {
            get => transform.TransformPoint(localStartPoint);
            set => localStartPoint = transform.InverseTransformPoint(value);
        }

        public Vector3 EndPoint
        {
            get => transform.TransformPoint(localEndPoint);
            set => localEndPoint = transform.InverseTransformPoint(value);
        }


        // ── Замер ────────────────────────────────────────────────────────

        public float Length => Vector3.Distance(StartPoint, EndPoint);

        public float HorizontalLength
        {
            get
            {
                var offset = EndPoint - StartPoint;
                return new Vector2(offset.x, offset.z).magnitude;
            }
        }

        // Плюс — конец выше начала, минус — ниже.
        public float HeightDifference => EndPoint.y - StartPoint.y;
    }
}
