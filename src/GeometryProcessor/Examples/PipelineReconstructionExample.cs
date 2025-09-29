using System.Data.SqlClient;
using GeometryProcessor.Services;
using Microsoft.SqlServer.Types;

namespace GeometryProcessor.Examples;

/// <summary>
/// Example demonstrating how to use the PipelineGeometryService to reconstruct pipe geometries with curves
/// </summary>
public class PipelineReconstructionExample
{
    private readonly IPipelineGeometryService _geometryService;

    public PipelineReconstructionExample(IPipelineGeometryService geometryService)
    {
        _geometryService = geometryService;
    }

    /// <summary>
    /// Example method showing complete pipeline reconstruction workflow
    /// </summary>
    /// <param name="connectionString">SQL Server connection string</param>
    /// <param name="pipeId">ID of the pipe to reconstruct</param>
    /// <param name="originalPipeLineId">Original pipeline line ID for angle points</param>
    /// <param name="featureId">Feature ID for angle points</param>
    /// <param name="jobId">Job ID for angle points</param>
    /// <returns>Reconstructed pipe geometry with curves</returns>
    public async Task<SqlGeometry> ReconstructPipelineAsync(
        string connectionString, 
        int pipeId, 
        int originalPipeLineId, 
        int featureId, 
        int jobId)
    {
        using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        try
        {
            // Step 1: Retrieve the original pipe geometry
            var originalPipe = await _geometryService.GetPipeGeometryAsync(connection, pipeId);
            
            if (originalPipe.IsNull)
            {
                throw new InvalidOperationException($"No pipe geometry found for ID: {pipeId}");
            }

            Console.WriteLine($"Retrieved pipe geometry: {originalPipe.STAsText().Value}");

            // Step 2: Get intersecting crossing geometries
            var crossings = await _geometryService.GetIntersectingCrossingsAsync(connection, originalPipe);
            Console.WriteLine($"Found {crossings.Count()} intersecting crossings");

            // Step 3: Get angle points for curve reconstruction
            var anglePoints = await _geometryService.GetAnglePointsAsync(connection, originalPipeLineId, featureId, jobId);
            Console.WriteLine($"Found {anglePoints.Count()} angle points for curve reconstruction");

            // Step 4: Reconstruct the pipe with curves
            var reconstructedPipe = await _geometryService.ReconstructPipeWithCurvesAsync(
                connection, originalPipe, originalPipeLineId, featureId, jobId);

            if (!reconstructedPipe.IsNull)
            {
                Console.WriteLine($"Reconstructed pipe geometry: {reconstructedPipe.STAsText().Value}");
                Console.WriteLine($"Geometry type: {reconstructedPipe.STGeometryType().Value}");
            }
            else
            {
                Console.WriteLine("Failed to reconstruct pipe geometry - returned original");
                reconstructedPipe = originalPipe;
            }

            return reconstructedPipe;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error during pipe reconstruction: {ex.Message}");
            throw;
        }
    }

    /// <summary>
    /// Example method to demonstrate individual service method calls
    /// </summary>
    public async Task DemonstrateIndividualMethodsAsync(string connectionString)
    {
        using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        // Example parameters - replace with actual values
        int pipeId = 123;
        int originalPipeLineId = 456;
        int featureId = 789;
        int jobId = 101112;

        try
        {
            // Demonstrate getting pipe geometry
            Console.WriteLine("=== Getting Pipe Geometry ===");
            var pipe = await _geometryService.GetPipeGeometryAsync(connection, pipeId);
            if (!pipe.IsNull)
            {
                Console.WriteLine($"Pipe Length: {pipe.STLength().Value}");
                Console.WriteLine($"Pipe Points: {pipe.STNumPoints().Value}");
            }

            // Demonstrate getting intersecting crossings
            Console.WriteLine("\n=== Getting Intersecting Crossings ===");
            if (!pipe.IsNull)
            {
                var crossings = await _geometryService.GetIntersectingCrossingsAsync(connection, pipe);
                foreach (var crossing in crossings)
                {
                    Console.WriteLine($"Crossing geometry type: {crossing.Shape.STGeometryType().Value}");
                }
            }

            // Demonstrate getting angle points
            Console.WriteLine("\n=== Getting Angle Points ===");
            var anglePoints = await _geometryService.GetAnglePointsAsync(connection, originalPipeLineId, featureId, jobId);
            var groupedBySeq = anglePoints.GroupBy(ap => ap.Seq);
            
            foreach (var group in groupedBySeq)
            {
                Console.WriteLine($"Sequence {group.Key}:");
                foreach (var point in group)
                {
                    Console.WriteLine($"  - Type: {point.LineType}, Point: ({point.Shape.STX.Value}, {point.Shape.STY.Value})");
                }
            }

        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in demonstration: {ex.Message}");
        }
    }
}