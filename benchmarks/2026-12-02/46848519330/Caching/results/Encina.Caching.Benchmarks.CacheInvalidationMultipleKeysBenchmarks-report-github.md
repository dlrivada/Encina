```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.62GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.64 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean        | Error         | StdDev       | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |------------:|--------------:|-------------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |    **26.75 μs** |      **1.608 μs** |     **0.088 μs** |  **1.00** |    **0.00** |  **0.1831** |       **-** |       **-** |  **17.25 KB** |        **1.00** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        | **3,147.45 μs** |  **7,135.418 μs** |   **391.116 μs** |     **?** |       **?** | **15.6250** | **15.6250** | **15.6250** | **362.58 KB** |           **?** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       | **6,334.26 μs** | **19,944.050 μs** | **1,093.201 μs** |     **?** |       **?** | **15.6250** | **15.6250** | **15.6250** | **705.89 KB** |           **?** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **7,862.35 μs** | **20,924.827 μs** | **1,146.960 μs** |     **?** |       **?** | **15.6250** | **15.6250** | **15.6250** | **885.92 KB** |           **?** |
