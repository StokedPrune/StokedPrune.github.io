# Pipeline Geometry Processor

A C# .NET 8 library using Dapper to work with SQL Server spatial geometry data for pipeline reconstruction with curves.

## Overview

This library provides functionality to:
1. Retrieve pipe geometries from SQL Server using Dapper
2. Find intersecting crossing geometries 
3. Reconstruct pipe geometries with compound curves based on angle points
4. Convert straight line segments to circular strings at specified vertices

## Key Features

- **Spatial Data Access**: Uses Dapper for efficient SQL Server spatial data retrieval
- **Geometry Processing**: Works with SQL Server geometry types (LINESTRING, COMPOUNDCURVE, CIRCULARSTRING)
- **Curve Reconstruction**: Automatically replaces straight line segments with circular arcs based on angle point data
- **Async/Await**: Fully asynchronous operations for database access

## Usage

### Basic Setup

```csharp
using System.Data.SqlClient;
using GeometryProcessor.Services;

// Create service instance
var geometryService = new PipelineGeometryService();

// Database connection
using var connection = new SqlConnection("your_connection_string");
await connection.OpenAsync();
```

### Retrieve Pipe Geometry

```csharp
var pipeGeometry = await geometryService.GetPipeGeometryAsync(connection, pipeId);
```

### Find Intersecting Crossings

```csharp
var crossings = await geometryService.GetIntersectingCrossingsAsync(connection, pipeGeometry);
```

### Get Angle Points

```csharp
var anglePoints = await geometryService.GetAnglePointsAsync(
    connection, originalPipeLineId, featureId, jobId);
```

### Reconstruct Pipe with Curves

```csharp
var reconstructedPipe = await geometryService.ReconstructPipeWithCurvesAsync(
    connection, originalPipe, originalPipeLineId, featureId, jobId);
```

## Database Schema Requirements

The library expects the following database structure:

### Tables

1. **pipe_table** (or your pipe table name)
   - `id` (int) - Pipe identifier
   - `geometry_column` (geometry) - Pipe line geometry

2. **crossing_ln**
   - `shape` (geometry) - Crossing line geometries

3. **wp_angle_pt**
   - `shape` (geometry) - Point geometries for curves
   - `linetype` (varchar) - Type: 'start', 'midpoint', 'end'
   - `seq` (int) - Sequence number grouping curve points
   - `originalpipelinelnoid` (int) - Original pipeline line ID
   - `featureid` (int) - Feature identifier
   - `jobid` (int) - Job identifier

## Algorithm Details

The reconstruction algorithm:

1. **Iterates through vertices** of the original pipe line geometry
2. **Checks each vertex** against angle points marked as 'start'
3. **When a start point is found**:
   - Finds corresponding 'midpoint' and 'end' points with same sequence number
   - Creates a CIRCULARSTRING using the three points
   - Skips intermediate vertices that fall within the curve
4. **For non-curve segments**: Creates regular line segments
5. **Combines all segments** into a COMPOUNDCURVE geometry

## Error Handling

- Returns `SqlGeometry.Null` for invalid inputs
- Falls back to original geometry if curve reconstruction fails
- Includes comprehensive exception handling with meaningful error messages

## Dependencies

- .NET 8.0
- Dapper 2.1.35
- Microsoft.SqlServer.Types 160.1000.6
- Microsoft.Data.SqlClient 5.1.2

## Example

See `Examples/PipelineReconstructionExample.cs` for complete usage examples and the `Program.cs` file for a runnable demonstration.

## Building

```bash
cd src/GeometryProcessor
dotnet restore
dotnet build
```

## Notes

- Designed for SQL Server spatial geometry types
- Uses small tolerance (0.001) for floating-point coordinate comparisons
- Optimized for pipeline/utility geometry reconstruction scenarios