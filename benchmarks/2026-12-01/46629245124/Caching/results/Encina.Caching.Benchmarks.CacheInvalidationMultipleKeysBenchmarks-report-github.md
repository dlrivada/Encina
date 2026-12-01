```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.02GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.98 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean        | Error        | StdDev       | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |------------:|-------------:|-------------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |    **25.98 μs** |     **12.76 μs** |     **0.699 μs** |  **1.00** |    **0.00** |  **0.2136** |       **-** |       **-** |  **17.52 KB** |        **1.00** |
|                             |          |             |              |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        | **3,181.07 μs** |  **8,667.38 μs** |   **475.088 μs** |     **?** |       **?** | **15.6250** | **15.6250** | **15.6250** | **362.59 KB** |           **?** |
|                             |          |             |              |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       | **5,946.67 μs** | **18,658.53 μs** | **1,022.737 μs** |     **?** |       **?** | **15.6250** | **15.6250** | **15.6250** | **705.89 KB** |           **?** |
|                             |          |             |              |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **8,167.59 μs** | **18,866.55 μs** | **1,034.139 μs** |     **?** |       **?** | **15.6250** | **15.6250** | **15.6250** | **885.91 KB** |           **?** |
