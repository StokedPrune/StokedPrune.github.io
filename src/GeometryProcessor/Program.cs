using System.Data.SqlClient;
using GeometryProcessor.Services;
using GeometryProcessor.Examples;

namespace GeometryProcessor;

/// <summary>
/// Main program demonstrating the pipeline geometry reconstruction functionality
/// </summary>
class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("Pipeline Geometry Reconstruction with Dapper and SQL Server");
        Console.WriteLine("=========================================================\n");

        // Example connection string - replace with your actual connection string
        string connectionString = "Server=your_server;Database=your_database;Integrated Security=true;TrustServerCertificate=true;";
        
        // Create service instance
        var geometryService = new PipelineGeometryService();
        var example = new PipelineReconstructionExample(geometryService);

        try
        {
            // Example usage - replace with your actual parameter values
            int pipeId = 123;
            int originalPipeLineId = 456;
            int featureId = 789;
            int jobId = 101112;

            Console.WriteLine("Starting pipeline reconstruction example...\n");

            // Demonstrate the complete reconstruction workflow
            var reconstructedGeometry = await example.ReconstructPipelineAsync(
                connectionString, pipeId, originalPipeLineId, featureId, jobId);

            Console.WriteLine("\n=== Reconstruction Complete ===");
            Console.WriteLine($"Final geometry type: {reconstructedGeometry.STGeometryType().Value}");
            
            // Also demonstrate individual method calls
            Console.WriteLine("\n=== Individual Method Demonstrations ===");
            await example.DemonstrateIndividualMethodsAsync(connectionString);

        }
        catch (Exception ex)
        {
            Console.WriteLine($"Application error: {ex.Message}");
            Console.WriteLine($"Stack trace: {ex.StackTrace}");
        }

        Console.WriteLine("\nPress any key to exit...");
        Console.ReadKey();
    }
}