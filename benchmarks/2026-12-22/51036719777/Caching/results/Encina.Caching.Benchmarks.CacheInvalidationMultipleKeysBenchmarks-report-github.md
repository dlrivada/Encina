```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.55 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean         | Error          | StdDev       | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |-------------:|---------------:|-------------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |     **28.79 μs** |       **2.132 μs** |     **0.117 μs** |  **1.00** |    **0.00** |  **1.0376** |  **0.0305** |       **-** |  **17.34 KB** |        **1.00** |
|                             |          |              |                |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        |  **3,241.42 μs** |   **8,950.883 μs** |   **490.628 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **362.57 KB** |           **?** |
|                             |          |              |                |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       |  **8,155.51 μs** |  **38,954.350 μs** | **2,135.219 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **705.88 KB** |           **?** |
|                             |          |              |                |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **17,497.56 μs** | **100,244.025 μs** | **5,494.713 μs** |     **?** |       **?** | **17.5781** | **15.6250** | **15.6250** | **885.94 KB** |           **?** |
