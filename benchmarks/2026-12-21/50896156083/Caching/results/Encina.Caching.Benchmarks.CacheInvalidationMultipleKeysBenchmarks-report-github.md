```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.52GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.2 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean        | Error         | StdDev       | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |------------:|--------------:|-------------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |    **24.01 μs** |      **1.154 μs** |     **0.063 μs** |  **1.00** |    **0.00** |  **1.0376** |  **0.0305** |       **-** |  **17.29 KB** |        **1.00** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        | **2,403.49 μs** |  **8,130.790 μs** |   **445.676 μs** |     **?** |       **?** | **16.6016** | **15.6250** | **15.6250** | **362.61 KB** |           **?** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       | **5,863.56 μs** | **26,407.790 μs** | **1,447.500 μs** |     **?** |       **?** | **16.6016** | **15.6250** | **15.6250** | **705.88 KB** |           **?** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **8,001.32 μs** | **35,465.833 μs** | **1,944.002 μs** |     **?** |       **?** | **17.5781** | **15.6250** | **15.6250** | **885.93 KB** |           **?** |
