using Microsoft.SqlServer.Types;

namespace GeometryProcessor.Models;

public class AnglePoint
{
    public SqlGeometry Shape { get; set; } = SqlGeometry.Null;
    public string LineType { get; set; } = string.Empty;
    public int Seq { get; set; }
}