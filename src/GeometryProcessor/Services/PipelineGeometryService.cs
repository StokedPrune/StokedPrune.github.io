using Dapper;
using Microsoft.SqlServer.Types;
using System.Data.SqlClient;
using System.Text;
using GeometryProcessor.Models;

namespace GeometryProcessor.Services;

public class PipelineGeometryService : IPipelineGeometryService
{
    public async Task<SqlGeometry> GetPipeGeometryAsync(SqlConnection connection, int pipeId)
    {
        const string sql = "SELECT geometry_column FROM pipe_table WHERE id = @PipeId";
        var result = await connection.QuerySingleOrDefaultAsync<byte[]>(sql, new { PipeId = pipeId });
        
        if (result == null)
            return SqlGeometry.Null;
            
        return SqlGeometry.STGeomFromWKB(new System.Data.SqlTypes.SqlBytes(result), 0);
    }

    public async Task<IEnumerable<CrossingGeometry>> GetIntersectingCrossingsAsync(SqlConnection connection, SqlGeometry pipe)
    {
        const string sql = @"
            SELECT shape.STAsBinary() as Shape 
            FROM crossing_ln 
            WHERE shape.STIntersects(@Pipe) = 1";
            
        var results = await connection.QueryAsync<byte[]>(sql, new { Pipe = pipe.STAsBinary().Value });
        
        return results.Select(bytes => new CrossingGeometry
        {
            Shape = SqlGeometry.STGeomFromWKB(new System.Data.SqlTypes.SqlBytes(bytes), 0)
        });
    }

    public async Task<IEnumerable<AnglePoint>> GetAnglePointsAsync(SqlConnection connection, int originalPipeLineId, int featureId, int jobId)
    {
        const string sql = @"
            SELECT shape.STAsBinary() as Shape, linetype as LineType, seq as Seq
            FROM wp_angle_pt 
            WHERE originalpipelinelnoid = @OriginalPipeLineId 
              AND featureid = @FeatureId 
              AND jobid = @JobId";
              
        var results = await connection.QueryAsync(sql, new 
        { 
            OriginalPipeLineId = originalPipeLineId,
            FeatureId = featureId,
            JobId = jobId
        });
        
        return results.Select(row => new AnglePoint
        {
            Shape = SqlGeometry.STGeomFromWKB(new System.Data.SqlTypes.SqlBytes((byte[])row.Shape), 0),
            LineType = (string)row.LineType,
            Seq = (int)row.Seq
        });
    }

    public async Task<SqlGeometry> ReconstructPipeWithCurvesAsync(SqlConnection connection, SqlGeometry originalPipe, int originalPipeLineId, int featureId, int jobId)
    {
        var anglePoints = await GetAnglePointsAsync(connection, originalPipeLineId, featureId, jobId);
        var anglePointsList = anglePoints.ToList();
        
        if (originalPipe.IsNull || originalPipe.STGeometryType().Value != "LINESTRING")
            return SqlGeometry.Null;

        var compoundCurveBuilder = new StringBuilder("COMPOUNDCURVE(");
        var segments = new List<string>();
        
        int numPoints = (int)originalPipe.STNumPoints().Value;
        var processedVertices = new HashSet<int>();
        
        for (int i = 1; i <= numPoints; i++)
        {
            if (processedVertices.Contains(i))
                continue;
                
            var currentPoint = originalPipe.STPointN(i);
            
            // Check if this point matches any start angle point
            var startAnglePoint = anglePointsList.FirstOrDefault(ap => 
                ap.LineType.Equals("start", StringComparison.OrdinalIgnoreCase) &&
                ap.Shape.STDistance(currentPoint).Value < 0.001); // Small tolerance for floating point comparison
            
            if (startAnglePoint != null)
            {
                // Found a curve start point - build circular string
                var circularString = await BuildCircularStringAsync(startAnglePoint, anglePointsList);
                if (!string.IsNullOrEmpty(circularString))
                {
                    segments.Add($"CIRCULARSTRING({circularString})");
                    
                    // Mark vertices as processed (simplified - in real implementation would need more sophisticated vertex tracking)
                    var curveEndPoint = GetCircularStringEndPoint(circularString);
                    for (int j = i; j <= numPoints; j++)
                    {
                        var vertex = originalPipe.STPointN(j);
                        if (vertex.STDistance(curveEndPoint).Value < 0.001)
                        {
                            for (int k = i; k <= j; k++)
                                processedVertices.Add(k);
                            break;
                        }
                    }
                    continue;
                }
            }
            
            // Regular line segment - collect consecutive non-curve vertices
            var lineStringPoints = new List<string>();
            for (int j = i; j <= numPoints && !processedVertices.Contains(j); j++)
            {
                var point = originalPipe.STPointN(j);
                var hasStartAnglePoint = anglePointsList.Any(ap => 
                    ap.LineType.Equals("start", StringComparison.OrdinalIgnoreCase) &&
                    ap.Shape.STDistance(point).Value < 0.001);
                
                if (hasStartAnglePoint && j > i)
                    break;
                    
                lineStringPoints.Add($"{point.STX.Value} {point.STY.Value}");
                processedVertices.Add(j);
            }
            
            if (lineStringPoints.Count > 1)
            {
                segments.Add($"({string.Join(", ", lineStringPoints)})");
            }
        }
        
        if (segments.Count == 0)
            return originalPipe; // Return original if no curves found
            
        compoundCurveBuilder.Append(string.Join(", ", segments));
        compoundCurveBuilder.Append(")");
        
        try
        {
            return SqlGeometry.STGeomFromText(new System.Data.SqlTypes.SqlChars(compoundCurveBuilder.ToString()), 0);
        }
        catch
        {
            // If compound curve construction fails, return original geometry
            return originalPipe;
        }
    }
    
    private Task<string> BuildCircularStringAsync(AnglePoint startPoint, List<AnglePoint> allAnglePoints)
    {
        var midPoint = allAnglePoints.FirstOrDefault(ap => 
            ap.Seq == startPoint.Seq && 
            ap.LineType.Equals("midpoint", StringComparison.OrdinalIgnoreCase));
            
        var endPoint = allAnglePoints.FirstOrDefault(ap => 
            ap.Seq == startPoint.Seq && 
            ap.LineType.Equals("end", StringComparison.OrdinalIgnoreCase));
        
        if (midPoint == null || endPoint == null)
            return Task.FromResult(string.Empty);
            
        var startCoord = $"{startPoint.Shape.STX.Value} {startPoint.Shape.STY.Value}";
        var midCoord = $"{midPoint.Shape.STX.Value} {midPoint.Shape.STY.Value}";
        var endCoord = $"{endPoint.Shape.STX.Value} {endPoint.Shape.STY.Value}";
        
        return Task.FromResult($"{startCoord}, {midCoord}, {endCoord}");
    }
    
    private SqlGeometry GetCircularStringEndPoint(string circularString)
    {
        // Extract the last coordinate from the circular string
        var coords = circularString.Split(',').Last().Trim();
        var parts = coords.Split(' ');
        if (parts.Length >= 2 && 
            double.TryParse(parts[0], out double x) && 
            double.TryParse(parts[1], out double y))
        {
            return SqlGeometry.Point(x, y, 0);
        }
        return SqlGeometry.Null;
    }
}