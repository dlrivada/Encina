```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.01 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean         | Error         | StdDev       | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |-------------:|--------------:|-------------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |     **38.02 μs** |      **3.785 μs** |     **0.207 μs** |  **1.00** |    **0.00** |  **1.0376** |       **-** |       **-** |  **17.25 KB** |        **1.00** |
|                             |          |              |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        |  **3,148.63 μs** |  **8,637.731 μs** |   **473.463 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **368.74 KB** |           **?** |
|                             |          |              |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       |  **6,831.55 μs** | **28,199.714 μs** | **1,545.721 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **705.96 KB** |           **?** |
|                             |          |              |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **11,115.14 μs** | **50,087.256 μs** | **2,745.452 μs** |     **?** |       **?** | **17.5781** | **15.6250** | **15.6250** | **886.09 KB** |           **?** |
