```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.53GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.9 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean        | Error         | StdDev       | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |------------:|--------------:|-------------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |    **29.33 μs** |      **0.723 μs** |     **0.040 μs** |  **1.00** |    **0.00** |  **0.1831** |       **-** |       **-** |  **17.41 KB** |        **1.00** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        | **3,345.49 μs** |  **8,612.709 μs** |   **472.092 μs** |     **?** |       **?** | **15.6250** | **15.6250** | **15.6250** | **362.59 KB** |           **?** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       | **6,434.02 μs** | **20,009.532 μs** | **1,096.790 μs** |     **?** |       **?** | **15.6250** | **15.6250** | **15.6250** |  **705.9 KB** |           **?** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **8,177.10 μs** | **21,599.048 μs** | **1,183.917 μs** |     **?** |       **?** | **15.6250** | **15.6250** | **15.6250** | **885.94 KB** |           **?** |
