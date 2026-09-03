namespace JExporter
{
    /// <summary>
    /// M-Link 좌표 보정용 도면 기준점(BasePoint). 단위는 Millimeter(mm).
    /// AutoCAD 타입(Point3d)에 의존하지 않도록 별도 값 타입으로 둔다.
    /// </summary>
    public struct MLinkBasePoint
    {
        public double X { get; }
        public double Y { get; }
        public double Z { get; }

        public MLinkBasePoint(double x, double y, double z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        /// <summary>보정이 필요 없는 경우 사용하는 원점(0,0,0).</summary>
        public static MLinkBasePoint Origin => new MLinkBasePoint(0, 0, 0);

        public bool IsOrigin => X == 0 && Y == 0 && Z == 0;

        public override string ToString() => $"({X}, {Y}, {Z})";
    }
}
