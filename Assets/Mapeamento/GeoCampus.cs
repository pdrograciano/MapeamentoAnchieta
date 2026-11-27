using System;
using UnityEngine;

[Serializable]
public sealed class GeoPoint
{
    public string name, osm;
    public double latitude, longitude;
}

[Serializable]
public sealed class GeoCampus
{
    public GeoPoint[] points;

    public static void Direction(double lat, double lon, GeoPoint point, out float distance, out float bearing)
    {
        const double rad = Math.PI / 180;
        double first = lat * rad;
        double second = point.latitude * rad;
        double delta = (point.longitude - lon) * rad;
        double halfLat = Math.Sin((second - first) / 2);
        double halfLon = Math.Sin(delta / 2);
        double h = halfLat * halfLat + Math.Cos(first) * Math.Cos(second) * halfLon * halfLon;
        distance = (float)(2 * 6371008.8 * Math.Asin(Math.Sqrt(Math.Clamp(h, 0, 1))));
        bearing = (float)((Math.Atan2(Math.Sin(delta) * Math.Cos(second),
            Math.Cos(first) * Math.Sin(second) - Math.Sin(first) * Math.Cos(second) * Math.Cos(delta))
            / rad + 360) % 360);
    }
}
