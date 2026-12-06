```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.27 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                      | keyCount | Mean         | Error        | StdDev        | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated  | Alloc Ratio |
|---------------------------- |--------- |-------------:|-------------:|--------------:|------:|--------:|--------:|--------:|--------:|-----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |     **41.31 μs** |     **0.123 μs** |      **0.180 μs** |  **1.00** |    **0.00** |  **1.0376** |       **-** |       **-** |   **17.31 KB** |        **1.00** |
|                             |          |              |              |               |       |         |         |         |         |            |             |
| **Invalidation_MultipleKeys**   | **5**        | **13,070.34 μs** | **3,017.510 μs** |  **4,516.467 μs** |     **?** |       **?** | **16.6016** | **15.6250** | **15.6250** | **1122.63 KB** |           **?** |
|                             |          |              |              |               |       |         |         |         |         |            |             |
| **Invalidation_MultipleKeys**   | **10**       | **24,998.53 μs** | **4,141.750 μs** |  **6,070.924 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **1009.57 KB** |           **?** |
|                             |          |              |              |               |       |         |         |         |         |            |             |
| **Invalidation_MultipleKeys**   | **25**       | **45,552.96 μs** | **7,885.667 μs** | **11,802.897 μs** |     **?** |       **?** | **17.5781** | **15.6250** | **15.6250** | **1266.45 KB** |           **?** |
