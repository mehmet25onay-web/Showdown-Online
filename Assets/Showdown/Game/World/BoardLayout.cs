using Showdown.Core;
using UnityEngine;

namespace Showdown.Game
{
    /// <summary>
    /// Tahtanın geometrisi. Kare 0 sol altta; 1-7 sağa, 8 köşe, sonra yukarı, sola ve aşağı döner.
    /// Yürürken sağ taraf hep tahtanın dışıdır; binalar orada durur.
    /// </summary>
    public static class BoardLayout
    {
        public const float Half = 15f, CornerSize = 4.5f, EdgeSize = 3f;
        /// <summary>Piyonların bastığı yükseklik.</summary>
        public const float Surface = 0.39f;
        public const float FeltY = 0.27f;
        /// <summary>Binaların tahta merkezine uzaklığı.</summary>
        public const float BuildingRing = 17.45f;
        public const float ShowdownRadius = 6.2f;

        public static readonly Vector3 DeckSpot = new Vector3(-6.2f, FeltY, 6.2f);
        public static readonly Vector3 BankSpot = new Vector3(6.2f, FeltY, -6.2f);
        public static readonly Vector3 PotSpot = new Vector3(0f, FeltY, 0f);
        public static readonly Vector3 JailCage = new Vector3(12.75f, 0f, -17.6f);

        static readonly Vector3[] Travel =
        {
            new Vector3(1, 0, 0), new Vector3(0, 0, 1), new Vector3(-1, 0, 0), new Vector3(0, 0, -1)
        };

        public static int SideOf(int cell) => cell / Board.SideLength;
        public static bool IsCorner(int cell) => cell % Board.SideLength == 0;
        public static Vector3 TravelOf(int side) => Travel[side % 4];

        /// <summary>Yürüyüş yönünün sağı, yani tahtanın dışı.</summary>
        public static Vector3 OutwardOf(int side)
        {
            Vector3 t = Travel[side % 4];
            return new Vector3(t.z, 0, -t.x);
        }

        public static float YawOf(Vector3 direction) => Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;

        /// <summary>Bir kareden çıkarken bakılan yön (köşede yeni kenarın yönü).</summary>
        public static float LeavingYaw(int cell) => YawOf(TravelOf(SideOf(cell)));

        /// <summary>Kareye gelirken bakılan yön; kare yüzleri de bu yöne göre okunur.</summary>
        public static float ArrivingYaw(int cell) => YawOf(TravelOf(IsCorner(cell) ? SideOf(cell) + 3 : SideOf(cell)));

        /// <summary>Dış kenardaki bir modelin tahtaya bakan yönü.</summary>
        public static float InwardYaw(int side) => YawOf(-OutwardOf(side));

        public static Vector3 Center(int cell)
        {
            int side = SideOf(cell), k = cell % Board.SideLength;
            float along = k == 0 ? -Half + CornerSize / 2 : -Half + CornerSize + EdgeSize * (k - 0.5f);
            return TravelOf(side) * along + OutwardOf(side) * (Half - CornerSize / 2) + Vector3.up * Surface;
        }

        public static Vector3 BuildingSpot(int cell)
        {
            Vector3 c = Center(cell);
            c.y = 0;
            return c + OutwardOf(SideOf(cell)) * (BuildingRing - (Half - CornerSize / 2));
        }

        /// <summary>Aynı karede duran piyonların yan yana dizilişi.</summary>
        public static Vector3 PawnSpot(int cell, int index, int count)
        {
            // Köşelerde gidiş yönüne göre dizilir; kamera da oradan bakar.
            Quaternion facing = Quaternion.Euler(0, LeavingYaw(cell), 0);
            return Center(cell) + facing * Slot(index, count, 1.45f, 1.4f);
        }

        public static Vector3 JailSpot(int index, int count)
        {
            return JailCage + new Vector3(0, 0.29f, 0) + Slot(index, count, 1.05f, 1.0f);
        }

        static Vector3 Slot(int index, int count, float across, float along)
        {
            if (count <= 1) return Vector3.zero;
            int perRow = count <= 3 ? count : 3;
            int rows = (count + perRow - 1) / perRow;
            int row = index / perRow;
            int inRow = row < rows - 1 ? perRow : count - perRow * (rows - 1);
            float x = (index % perRow - (inRow - 1) / 2f) * across;
            float z = ((rows - 1) / 2f - row) * along;
            return new Vector3(x, 0, z);
        }

        public static Vector3 ShowdownDirection(int index, int count)
        {
            float angle = (-90f + 360f * index / count) * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
        }

        public static Vector3 ShowdownSpot(int index, int count) =>
            ShowdownDirection(index, count) * ShowdownRadius + Vector3.up * FeltY;

        /// <summary>Tahta yüzeyindeki bir noktanın hangi kareye düştüğü; kare değilse -1.</summary>
        public static int CellAt(Vector3 point)
        {
            for (int cell = 0; cell < Board.Size; cell++)
            {
                Vector3 local = Quaternion.Euler(0, -ArrivingYaw(cell), 0) * (point - Center(cell));
                float halfAlong = (IsCorner(cell) ? CornerSize : EdgeSize) / 2;
                if (Mathf.Abs(local.x) <= CornerSize / 2 && Mathf.Abs(local.z) <= halfAlong) return cell;
            }
            return -1;
        }
    }
}
