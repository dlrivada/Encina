```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.04 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean        | Error         | StdDev       | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |------------:|--------------:|-------------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |    **28.54 μs** |      **2.023 μs** |     **0.111 μs** |  **1.00** |    **0.00** |  **1.0376** |  **0.0305** |       **-** |  **17.22 KB** |        **1.00** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        | **2,801.09 μs** |  **8,924.499 μs** |   **489.182 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **362.57 KB** |           **?** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       | **6,345.44 μs** | **26,934.297 μs** | **1,476.360 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **705.86 KB** |           **?** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **8,270.15 μs** | **32,847.563 μs** | **1,800.486 μs** |     **?** |       **?** | **17.5781** | **15.6250** | **15.6250** | **885.92 KB** |           **?** |
