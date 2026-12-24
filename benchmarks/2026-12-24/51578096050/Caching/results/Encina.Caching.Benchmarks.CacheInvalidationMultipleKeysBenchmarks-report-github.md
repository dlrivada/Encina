```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.12GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.7 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean        | Error         | StdDev     | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |------------:|--------------:|-----------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |    **26.76 μs** |      **0.676 μs** |   **0.037 μs** |  **1.00** |    **0.00** |  **0.1831** |       **-** |       **-** |   **17.2 KB** |        **1.00** |
|                             |          |             |               |            |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        | **2,452.95 μs** |  **5,867.330 μs** | **321.608 μs** |     **?** |       **?** | **15.6250** | **15.6250** | **15.6250** | **362.59 KB** |           **?** |
|                             |          |             |               |            |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       | **4,556.86 μs** | **11,945.505 μs** | **654.773 μs** |     **?** |       **?** | **15.6250** | **15.6250** | **15.6250** | **705.89 KB** |           **?** |
|                             |          |             |               |            |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **5,670.56 μs** | **14,204.107 μs** | **778.575 μs** |     **?** |       **?** | **15.6250** | **15.6250** | **15.6250** | **885.94 KB** |           **?** |
