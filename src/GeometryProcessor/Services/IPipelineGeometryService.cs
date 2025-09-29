using Microsoft.SqlServer.Types;
using System.Data.SqlClient;
using GeometryProcessor.Models;

namespace GeometryProcessor.Services;

public interface IPipelineGeometryService
{
    Task<SqlGeometry> GetPipeGeometryAsync(SqlConnection connection, int pipeId);
    Task<IEnumerable<CrossingGeometry>> GetIntersectingCrossingsAsync(SqlConnection connection, SqlGeometry pipe);
    Task<IEnumerable<AnglePoint>> GetAnglePointsAsync(SqlConnection connection, int originalPipeLineId, int featureId, int jobId);
    Task<SqlGeometry> ReconstructPipeWithCurvesAsync(SqlConnection connection, SqlGeometry originalPipe, int originalPipeLineId, int featureId, int jobId);
}