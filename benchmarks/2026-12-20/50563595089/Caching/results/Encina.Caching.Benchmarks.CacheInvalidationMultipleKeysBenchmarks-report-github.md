```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.53 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                      | keyCount | Mean         | Error        | StdDev       | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated  | Alloc Ratio |
|---------------------------- |--------- |-------------:|-------------:|-------------:|------:|--------:|--------:|--------:|--------:|-----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |     **27.49 μs** |     **0.151 μs** |     **0.217 μs** |  **1.00** |    **0.00** |  **0.1831** |       **-** |       **-** |   **17.13 KB** |        **1.00** |
|                             |          |              |              |              |       |         |         |         |         |            |             |
| **Invalidation_MultipleKeys**   | **5**        |  **6,451.59 μs** |   **922.829 μs** | **1,381.247 μs** |     **?** |       **?** | **14.6484** | **14.6484** | **14.6484** | **1122.58 KB** |           **?** |
|                             |          |              |              |              |       |         |         |         |         |            |             |
| **Invalidation_MultipleKeys**   | **10**       | **12,785.92 μs** | **2,012.148 μs** | **3,011.689 μs** |     **?** |       **?** | **14.6484** | **14.6484** | **14.6484** | **2225.89 KB** |           **?** |
|                             |          |              |              |              |       |         |         |         |         |            |             |
| **Invalidation_MultipleKeys**   | **25**       | **16,768.24 μs** | **3,232.044 μs** | **4,837.572 μs** |     **?** |       **?** | **13.6719** | **13.6719** | **13.6719** | **2785.91 KB** |           **?** |
