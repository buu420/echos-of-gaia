using System;
using System.Collections.Generic;

namespace Memoria.Accessibility.Navigation
{
    // Detached mode-2 inputs from WalkMesh.Collision, in native active-list order.
    // The other colliders affect the route only. They never produce observations.
    internal readonly struct FieldPushCollider
    {
        internal readonly int Uid;
        internal readonly NavigationPoint Position;
        internal readonly float Range, Body;

        internal FieldPushCollider(int uid, NavigationPoint position, float range, float body = 0)
        {
            Uid = uid;
            Position = position;
            Range = range;
            Body = body;
        }
    }

    internal sealed class FieldChestContact
    {
        private const float SelectionMargin = 1;
        private const float HeightLimit = 400;
        private const float AxisLimit = 2048;
        private readonly FieldPushCollider[] _colliders;
        private readonly int _target;

        internal FieldChestContact(int uid, FieldPushCollider[] colliders)
        {
            _colliders = (FieldPushCollider[])colliders.Clone();
            _target = Array.FindIndex(_colliders, actor => actor.Uid == uid);
        }

        internal bool HasCompetition => _target >= 0 && _colliders.Length > 1;

        internal bool Accepts(NavigationPoint point, FieldGeometrySnapshot geometry)
        {
            if (_target < 0 || !point.IsFinite) return false;
            var support = geometry.At(point);
            if (support == null) return false;
            float arrival = FieldAnalogMovement.ArrivalRadius(geometry.Radius, 1);
            HeightRange(support, geometry, point, arrival, out float low, out float high);
            var target = _colliders[_target];
            if (Score(target, point, arrival, low, high, true) >= -SelectionMargin) return false;
            float currentScore = PointScore(target, point);
            for (int index = 0; index < _colliders.Length; index++)
            {
                if (index == _target) continue;
                var other = _colliders[index];
                if (Score(other, point, arrival, low, high, false) >= -SelectionMargin) continue;
                // The difference of squared distances is linear in XZ.
                // Bound its minimum across the same arrival circle, so exact
                // ties stay tied instead of exaggerating change independently.
                float relative = PointScore(other, point) - currentScore -
                    2 * arrival * FieldGeometrySnapshot.Horizontal(target.Position, other.Position);
                if (index < _target ? relative <= SelectionMargin : relative < 0)
                    return false;
            }
            return true;
        }

        internal bool AvoidsBodies(RoutePlan route)
        {
            var from = route.Origin;
            foreach (var to in route.FieldSteeringWaypoints ?? route.Waypoints)
            {
                foreach (var collider in _colliders)
                {
                    if (collider.Body <= 0) continue;
                    var point = ClosestOnLeg(collider.Position, from, to);
                    if (Math.Abs(point.Y - collider.Position.Y) < HeightLimit &&
                        FieldGeometrySnapshot.Horizontal(point, collider.Position) < collider.Body)
                        return false;
                }
                from = to;
            }
            return true;
        }

        private static float PointScore(FieldPushCollider actor, NavigationPoint point)
        {
            float x = actor.Position.X - point.X;
            float z = actor.Position.Z - point.Z;
            return x * x + z * z - actor.Range * actor.Range;
        }

        private static float Score(FieldPushCollider actor, NavigationPoint point, float arrival,
            float low, float high, bool worst)
        {
            float x = Math.Abs(actor.Position.X - point.X);
            float z = Math.Abs(actor.Position.Z - point.Z);
            float y = actor.Position.Y;
            bool inRange = worst ? y - low < HeightLimit && high - y < HeightLimit && x + arrival < AxisLimit && z + arrival < AxisLimit :
                y - high < HeightLimit && low - y < HeightLimit && x - arrival < AxisLimit && z - arrival < AxisLimit;
            if (!inRange) return 0;
            float distance = (float)Math.Sqrt(x * x + z * z);
            distance = worst ? distance + arrival : Math.Max(0, distance - arrival);
            return distance * distance - actor.Range * actor.Range;
        }

        private static void HeightRange(FieldTriangle support, FieldGeometrySnapshot geometry, NavigationPoint point,
            float arrival, out float low, out float high)
        {
            low = high = point.Y;
            // A four-unit arrival circle can cross a triangle edge or a slope.
            // Bound the possible heights on that support and every nearby native
            // neighbor. Disconnected stacked floors never enter this search.
            var visited = new HashSet<int> { support.Id };
            var pending = new Queue<FieldTriangle>();
            pending.Enqueue(support);
            while (pending.Count != 0)
            {
                var triangle = pending.Dequeue();
                float center = triangle.Height(point);
                float dx = triangle.Height(new NavigationPoint(point.X + 1, point.Y, point.Z)) - center;
                float dz = triangle.Height(new NavigationPoint(point.X, point.Y, point.Z + 1)) - center;
                float variation = arrival * (float)Math.Sqrt(dx * dx + dz * dz);
                low = Math.Min(low, center - variation);
                high = Math.Max(high, center + variation);
                for (int edge = 0; edge < 3; edge++)
                {
                    var next = geometry.Find(triangle.Neighbors[edge]);
                    if (!geometry.Permitted(next) || visited.Contains(next.Id) ||
                        FieldGeometrySnapshot.Horizontal(point, ClosestOnLeg(point, triangle.Vertices[edge], triangle.Vertices[(edge + 1) % 3])) > arrival) continue;
                    visited.Add(next.Id);
                    pending.Enqueue(next);
                }
            }
        }

        private static NavigationPoint ClosestOnLeg(NavigationPoint p, NavigationPoint a, NavigationPoint b)
        {
            float x = b.X - a.X;
            float z = b.Z - a.Z;
            float length = x * x + z * z;
            float t = length == 0 ? 0 : Math.Max(0, Math.Min(1, ((p.X - a.X) * x + (p.Z - a.Z) * z) / length));
            return new NavigationPoint(a.X + t * x, a.Y + t * (b.Y - a.Y), a.Z + t * z);
        }
    }
}
