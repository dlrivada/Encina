```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.74GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                      | keyCount | Mean         | Error        | StdDev        | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated  | Alloc Ratio |
|---------------------------- |--------- |-------------:|-------------:|--------------:|------:|--------:|--------:|--------:|--------:|-----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |     **40.36 μs** |     **0.153 μs** |      **0.219 μs** |  **1.00** |    **0.00** |  **1.0376** |       **-** |       **-** |   **17.27 KB** |        **1.00** |
|                             |          |              |              |               |       |         |         |         |         |            |             |
| **Invalidation_MultipleKeys**   | **5**        | **11,232.00 μs** | **2,416.148 μs** |  **3,616.377 μs** |     **?** |       **?** | **16.6016** | **15.6250** | **15.6250** | **1122.62 KB** |           **?** |
|                             |          |              |              |               |       |         |         |         |         |            |             |
| **Invalidation_MultipleKeys**   | **10**       | **23,564.70 μs** | **4,669.621 μs** |  **6,989.269 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** |    **1077 KB** |           **?** |
|                             |          |              |              |               |       |         |         |         |         |            |             |
| **Invalidation_MultipleKeys**   | **25**       | **42,376.26 μs** | **9,128.961 μs** | **13,663.800 μs** |     **?** |       **?** | **17.5781** | **15.6250** | **15.6250** | **1540.27 KB** |           **?** |
