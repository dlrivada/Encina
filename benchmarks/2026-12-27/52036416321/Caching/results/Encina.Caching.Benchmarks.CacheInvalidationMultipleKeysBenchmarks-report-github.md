```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.53 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                      | keyCount | Mean         | Error        | StdDev        | Median       | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated  | Alloc Ratio |
|---------------------------- |--------- |-------------:|-------------:|--------------:|-------------:|------:|--------:|--------:|--------:|--------:|-----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |     **40.43 μs** |     **0.762 μs** |      **1.117 μs** |     **41.13 μs** |  **1.00** |    **0.00** |  **1.0376** |       **-** |       **-** |   **17.45 KB** |        **1.00** |
|                             |          |              |              |               |              |       |         |         |         |         |            |             |
| **Invalidation_MultipleKeys**   | **5**        | **12,000.51 μs** | **2,636.330 μs** |  **3,945.936 μs** | **11,552.78 μs** |     **?** |       **?** | **16.6016** | **15.6250** | **15.6250** | **1122.62 KB** |           **?** |
|                             |          |              |              |               |              |       |         |         |         |         |            |             |
| **Invalidation_MultipleKeys**   | **10**       | **24,487.68 μs** | **4,613.859 μs** |  **6,905.807 μs** | **22,388.29 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **1091.01 KB** |           **?** |
|                             |          |              |              |               |              |       |         |         |         |         |            |             |
| **Invalidation_MultipleKeys**   | **25**       | **44,081.96 μs** | **8,323.207 μs** | **12,457.785 μs** | **41,713.37 μs** |     **?** |       **?** | **17.5781** | **15.6250** | **15.6250** | **1508.49 KB** |           **?** |
