```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.27GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.86 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean        | Error         | StdDev       | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |------------:|--------------:|-------------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |    **20.76 μs** |      **7.329 μs** |     **0.402 μs** |  **1.00** |    **0.00** |  **1.0376** |  **0.0305** |       **-** |  **17.05 KB** |        **1.00** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        | **2,076.53 μs** |  **6,608.477 μs** |   **362.233 μs** |     **?** |       **?** | **16.6016** | **15.6250** | **15.6250** |  **362.6 KB** |           **?** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       | **5,551.71 μs** | **23,623.351 μs** | **1,294.876 μs** |     **?** |       **?** | **16.6016** | **15.6250** | **15.6250** | **705.88 KB** |           **?** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **8,216.40 μs** | **51,113.167 μs** | **2,801.685 μs** |     **?** |       **?** | **17.5781** | **15.6250** | **15.6250** |  **885.9 KB** |           **?** |
