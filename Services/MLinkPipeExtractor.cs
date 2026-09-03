using System;
using System.Collections.Generic;
using System.Linq;

using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;


namespace JExporter
{
    /// <summary>
    /// Smart Marker 아키텍처 — PIPE_START 블록 + MLINK_NEW_PIPE 폴리라인 매핑으로 증설 배관 DTO 생성.
    /// </summary>
    public class MLinkPipeExtractor
    {
        /// <summary>증설 배관 시작점 마커 — Nozzle Info 블록 NO 속성값.</summary>
        public const string PipeStartMarkerNo = "PIPE_START";

        /// <summary>증설 배관 중심선 전용 레이어.</summary>
        public const string NewPipeLayerName = "MLINK_NEW_PIPE";

        private readonly struct PolylineCandidate
        {
            public PolylineCandidate(ObjectId id, Point3d startPoint, List<MLinkPointDTO> vertices)
            {
                Id = id;
                StartPoint = startPoint;
                Vertices = vertices;
            }

            public ObjectId Id { get; }
            public Point3d StartPoint { get; }
            public List<MLinkPointDTO> Vertices { get; }
        }

        /// <summary>
        /// PIPE_START 마커 블록과 MLINK_NEW_PIPE 폴리라인을 매핑하여 MLinkPipeDTO 목록을 생성한다.
        /// StandaloneNozzles 에서 PIPE_START 는 호출 전 제외되어 있어야 한다.
        /// </summary>
        public List<MLinkPipeDTO> Extract(
            Database database,
            IList<MLinkAutoDesignDTO> pipeStartBlocks,
            IList<MLinkAutoDesignDTO> standaloneNozzles)
        {
            var pipes = new List<MLinkPipeDTO>();
            if (database == null || pipeStartBlocks == null || pipeStartBlocks.Count == 0)
                return pipes;

            using (Transaction tr = database.TransactionManager.StartTransaction())
            {
                List<PolylineCandidate> polylines = CollectNewPipePolylines(tr, database);
                Logger.Info(
                    "[MLinkPipeExtractor] MLINK_NEW_PIPE 폴리라인 {Count} EA, PIPE_START 마커 {MarkerCount} EA",
                    polylines.Count,
                    pipeStartBlocks.Count);

                var usedPolylineIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (MLinkAutoDesignDTO marker in pipeStartBlocks)
                {
                    if (marker == null)
                        continue;

                    Point3d markerPoint = new Point3d(marker.PosX, marker.PosY, 0);

                    PolylineCandidate matched = FindNearestPolylineByStartPoint(markerPoint, polylines, usedPolylineIds);
                    if (!matched.Id.IsValid)
                    {
                        Logger.Warning(
                            "[MLinkPipeExtractor] PIPE_START 매핑 실패 — Lateral={Lateral}, Pos=({X:F2},{Y:F2})",
                            marker.LateralNumber,
                            marker.PosX,
                            marker.PosY);
                        continue;
                    }

                    usedPolylineIds.Add(matched.Id.Handle.ToString());

                    var pipe = new MLinkPipeDTO
                    {
                        LateralNumber = marker.LateralNumber,
                        Utility = marker.Utility,
                        Size = marker.Size,
                        Vertices = new List<MLinkPointDTO>(matched.Vertices)
                    };

                    pipe.ChildNozzles = FindChildNozzles(pipe, standaloneNozzles);
                    pipes.Add(pipe);

                    Logger.Info(
                        "[MLinkPipeExtractor] PIPE_START 매핑 OK — Lateral={Lateral}, Polyline={Handle}, Vertices={VCount}, ChildNozzles={NCount}, StartDist={Dist:F3}",
                        pipe.LateralNumber,
                        matched.Id.Handle,
                        pipe.Vertices.Count,
                        pipe.ChildNozzles.Count,
                        markerPoint.DistanceTo(matched.StartPoint));
                }

                tr.Commit();
            }

            return pipes;
        }

        /// <summary>
        /// 거리 매핑 원리:
        /// 1) 각 폴리라인의 StartPoint(첫 꼭짓점)를 구한다.
        /// 2) PIPE_START 블록 Insert 위치와 각 StartPoint 간 2D(XY) 유클리드 거리를 계산한다.
        /// 3) 아직 다른 마커에 할당되지 않은 폴리라인 중 거리가 최소인 것을 선택한다.
        ///    → 배관 시작 마커가 해당 폴리라인의 시작점과 1:1로 대응한다는 CAD 작업 규칙을 반영.
        /// </summary>
        private static PolylineCandidate FindNearestPolylineByStartPoint(
            Point3d markerPoint,
            IList<PolylineCandidate> candidates,
            ISet<string> usedPolylineHandles)
        {
            PolylineCandidate best = default;
            double bestDistance = double.MaxValue;
            bool found = false;

            foreach (PolylineCandidate candidate in candidates)
            {
                string handle = candidate.Id.Handle.ToString();
                if (usedPolylineHandles.Contains(handle))
                    continue;

                double distance = DistanceXY(markerPoint, candidate.StartPoint);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = candidate;
                    found = true;
                }
            }

            return found ? best : default;
        }

        private static double DistanceXY(Point3d a, Point3d b)
        {
            double dx = a.X - b.X;
            double dy = a.Y - b.Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        private static List<PolylineCandidate> CollectNewPipePolylines(Transaction tr, Database database)
        {
            var result = new List<PolylineCandidate>();

            BlockTable bt = (BlockTable)tr.GetObject(database.BlockTableId, OpenMode.ForRead);
            BlockTableRecord modelSpace = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);

            foreach (ObjectId objId in modelSpace)
            {
                Entity ent = tr.GetObject(objId, OpenMode.ForRead) as Entity;
                if (ent == null)
                    continue;

                if (!IsOnNewPipeLayer(ent))
                    continue;

                if (ent is Polyline pline)
                {
                    List<MLinkPointDTO> vertices = ExtractVertices(pline);
                    if (vertices.Count == 0)
                        continue;

                    Point3d start = pline.GetPoint3dAt(0);
                    result.Add(new PolylineCandidate(objId, start, vertices));
                    continue;
                }

                if (ent is Polyline2d pline2d)
                {
                    List<MLinkPointDTO> vertices = ExtractVertices(tr, pline2d);
                    if (vertices.Count == 0)
                        continue;

                    Point3d start = vertices[0].ToPoint3d();
                    result.Add(new PolylineCandidate(objId, start, vertices));
                }
            }

            return result;
        }

        private static bool IsOnNewPipeLayer(Entity ent)
        {
            if (ent?.Layer == null)
                return false;

            return string.Equals(ent.Layer, NewPipeLayerName, StringComparison.OrdinalIgnoreCase);
        }

        private static List<MLinkPointDTO> ExtractVertices(Polyline pline)
        {
            var vertices = new List<MLinkPointDTO>();
            if (pline == null || pline.NumberOfVertices == 0)
                return vertices;

            for (int i = 0; i < pline.NumberOfVertices; i++)
            {
                Point3d pt = pline.GetPoint3dAt(i);
                vertices.Add(new MLinkPointDTO
                {
                    X = MLinkParsingHelper.SafeCoordinate(pt.X),
                    Y = MLinkParsingHelper.SafeCoordinate(pt.Y)
                });
            }

            return vertices;
        }

        private static List<MLinkPointDTO> ExtractVertices(Transaction tr, Polyline2d pline2d)
        {
            var vertices = new List<MLinkPointDTO>();
            if (pline2d == null)
                return vertices;

            foreach (ObjectId vtxId in pline2d)
            {
                if (tr.GetObject(vtxId, OpenMode.ForRead) is Vertex2d vtx)
                {
                    vertices.Add(new MLinkPointDTO
                    {
                        X = MLinkParsingHelper.SafeCoordinate(vtx.Position.X),
                        Y = MLinkParsingHelper.SafeCoordinate(vtx.Position.Y)
                    });
                }
            }

            return vertices;
        }

        /// <summary>동일 Lateral 의 Standalone 노즐을 ChildNozzles 로 연결 (뼈대).</summary>
        private static List<MLinkAutoDesignDTO> FindChildNozzles(
            MLinkPipeDTO pipe,
            IList<MLinkAutoDesignDTO> standaloneNozzles)
        {
            if (pipe == null || standaloneNozzles == null || string.IsNullOrWhiteSpace(pipe.LateralNumber))
                return new List<MLinkAutoDesignDTO>();

            return standaloneNozzles
                .Where(n => n != null &&
                            string.Equals(n.LateralNumber, pipe.LateralNumber, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }
    }

    internal static class MLinkPointDtoExtensions
    {
        public static Point3d ToPoint3d(this MLinkPointDTO point)
        {
            if (point == null)
                return Point3d.Origin;
            return new Point3d(point.X, point.Y, 0);
        }
    }
}
