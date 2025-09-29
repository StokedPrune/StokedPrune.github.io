using Microsoft.SqlServer.Types;

namespace GeometryProcessor.Models;

public class CrossingGeometry
{
    public SqlGeometry Shape { get; set; } = SqlGeometry.Null;
}