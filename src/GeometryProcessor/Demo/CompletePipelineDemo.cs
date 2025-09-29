using System.Data.SqlClient;
using GeometryProcessor.Services;
using GeometryProcessor.Examples;
using Microsoft.SqlServer.Types;

namespace GeometryProcessor.Demo;

/// <summary>
/// Complete demonstration of the pipeline geometry reconstruction functionality
/// This file shows all the key components and how they work together
/// </summary>
public class CompletePipelineDemo
{
    /// <summary>
    /// Demonstrates the complete workflow as specified in the requirements
    /// </summary>
    public static async Task RunCompleteDemo()
    {
        Console.WriteLine("=== Pipeline Geometry Reconstruction Demo ===\n");
        
        // These would be your actual database connection and parameters
        string connectionString = "Server=your_server;Database=your_database;Integrated Security=true;TrustServerCertificate=true;";
        int myId = 12345;           // @myId parameter
        int myFid = 67890;          // @myfid parameter  
        int myJobId = 111213;       // @myjobid parameter

        try
        {
            using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync();
            
            var service = new PipelineGeometryService();
            
            // Step 1: Retrieve the pipe geometry (assuming we have the pipe ID)
            Console.WriteLine("1. Retrieving pipe geometry...");
            var pipe = await GetPipeGeometryExample(connection);
            
            if (pipe.IsNull)
            {
                Console.WriteLine("   No pipe geometry found - demo cannot continue");
                return;
            }
            
            Console.WriteLine($"   Retrieved pipe: {pipe.STAsText().Value}");
            Console.WriteLine($"   Pipe has {pipe.STNumPoints().Value} vertices");
            
            // Step 2: Get intersecting crossings
            Console.WriteLine("\n2. Finding intersecting crossing geometries...");
            var crossings = await service.GetIntersectingCrossingsAsync(connection, pipe);
            Console.WriteLine($"   Found {crossings.Count()} crossing geometries that intersect");
            
            foreach (var crossing in crossings.Take(3)) // Show first 3
            {
                Console.WriteLine($"   - Crossing: {crossing.Shape.STGeometryType().Value}");
            }
            
            // Step 3: Get angle points for curve reconstruction
            Console.WriteLine("\n3. Retrieving angle points for curve reconstruction...");
            var anglePoints = await service.GetAnglePointsAsync(connection, myId, myFid, myJobId);
            var anglePointsList = anglePoints.ToList();
            
            Console.WriteLine($"   Found {anglePointsList.Count} angle points");
            
            // Group and display angle points by sequence
            var groupedPoints = anglePointsList.GroupBy(ap => ap.Seq).OrderBy(g => g.Key);
            foreach (var group in groupedPoints)
            {
                Console.WriteLine($"   Sequence {group.Key}:");
                foreach (var point in group.OrderBy(p => p.LineType))
                {
                    Console.WriteLine($"     - {point.LineType}: ({point.Shape.STX.Value:F2}, {point.Shape.STY.Value:F2})");
                }
            }
            
            // Step 4: Reconstruct pipe with curves
            Console.WriteLine("\n4. Reconstructing pipe geometry with curves...");
            var reconstructedPipe = await service.ReconstructPipeWithCurvesAsync(connection, pipe, myId, myFid, myJobId);
            
            if (!reconstructedPipe.IsNull)
            {
                Console.WriteLine($"   Original geometry type: {pipe.STGeometryType().Value}");
                Console.WriteLine($"   Reconstructed geometry type: {reconstructedPipe.STGeometryType().Value}");
                Console.WriteLine($"   Reconstructed WKT: {reconstructedPipe.STAsText().Value}");
                
                // Show the difference in complexity
                if (reconstructedPipe.STGeometryType().Value == "COMPOUNDCURVE")
                {
                    Console.WriteLine("   ✓ Successfully created compound curve with circular arcs!");
                }
            }
            else
            {
                Console.WriteLine("   ⚠ Reconstruction failed - returned original geometry");
            }
            
            Console.WriteLine("\n=== Demo Complete ===");
            
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Demo error: {ex.Message}");
        }
    }
    
    /// <summary>
    /// Example method to retrieve pipe geometry - you would replace this with your actual pipe table query
    /// </summary>
    private static Task<SqlGeometry> GetPipeGeometryExample(SqlConnection connection)
    {
        // This is a placeholder - you would use your actual pipe table and ID
        // For demo purposes, creating a simple line geometry
        
        try
        {
            // Example: Create a simple line geometry for demonstration
            // In reality, this would be: SELECT geometry_column FROM your_pipe_table WHERE id = @pipeId
            var wkt = "LINESTRING(0 0, 10 10, 20 10, 30 20)";
            var geometry = SqlGeometry.STGeomFromText(new System.Data.SqlTypes.SqlChars(wkt), 0);
            
            Console.WriteLine($"   (Demo: Created sample line geometry with {geometry.STNumPoints().Value} points)");
            return Task.FromResult(geometry);
        }
        catch
        {
            return Task.FromResult(SqlGeometry.Null);
        }
    }
    
    /// <summary>
    /// Shows the exact SQL queries that would be executed
    /// </summary>
    public static void ShowSqlQueries()
    {
        Console.WriteLine("=== SQL Queries Used by the Service ===\n");
        
        Console.WriteLine("1. Retrieve pipe geometry:");
        Console.WriteLine("   SELECT geometry_column FROM pipe_table WHERE id = @PipeId");
        
        Console.WriteLine("\n2. Find intersecting crossings:");
        Console.WriteLine("   SELECT shape.STAsBinary() as Shape");
        Console.WriteLine("   FROM crossing_ln");
        Console.WriteLine("   WHERE shape.STIntersects(@Pipe) = 1");
        
        Console.WriteLine("\n3. Get angle points:");
        Console.WriteLine("   SELECT shape.STAsBinary() as Shape, linetype as LineType, seq as Seq");
        Console.WriteLine("   FROM wp_angle_pt");
        Console.WriteLine("   WHERE originalpipelinelnoid = @OriginalPipeLineId");
        Console.WriteLine("     AND featureid = @FeatureId");
        Console.WriteLine("     AND jobid = @JobId");
        
        Console.WriteLine("\n4. Reconstruction Algorithm:");
        Console.WriteLine("   - Iterate through each vertex of the original pipe");
        Console.WriteLine("   - Check if vertex matches any 'start' angle point");
        Console.WriteLine("   - If match found, create CIRCULARSTRING using start/midpoint/end");
        Console.WriteLine("   - Combine all segments into COMPOUNDCURVE");
        Console.WriteLine("   - Skip vertices that fall within circular arc segments");
    }
}