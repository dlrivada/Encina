```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.27GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.18 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean        | Error         | StdDev     | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |------------:|--------------:|-----------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |    **20.51 μs** |      **4.454 μs** |   **0.244 μs** |  **1.00** |    **0.00** |  **1.0376** |  **0.0305** |       **-** |  **17.23 KB** |        **1.00** |
|                             |          |             |               |            |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        | **1,960.30 μs** |  **5,166.090 μs** | **283.171 μs** |     **?** |       **?** | **16.6016** | **15.6250** | **15.6250** | **362.59 KB** |           **?** |
|                             |          |             |               |            |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       | **4,301.65 μs** | **14,471.864 μs** | **793.252 μs** |     **?** |       **?** | **16.6016** | **15.6250** | **15.6250** | **705.85 KB** |           **?** |
|                             |          |             |               |            |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **5,612.72 μs** | **18,195.208 μs** | **997.341 μs** |     **?** |       **?** | **17.5781** | **15.6250** | **15.6250** | **885.91 KB** |           **?** |
