```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.51 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                      | keyCount | Mean         | Error        | StdDev        | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated  | Alloc Ratio |
|---------------------------- |--------- |-------------:|-------------:|--------------:|------:|--------:|--------:|--------:|--------:|-----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |     **40.24 μs** |     **0.359 μs** |      **0.503 μs** |  **1.00** |    **0.00** |  **1.0376** |       **-** |       **-** |   **17.38 KB** |        **1.00** |
|                             |          |              |              |               |       |         |         |         |         |            |             |
| **Invalidation_MultipleKeys**   | **5**        | **12,393.86 μs** | **2,635.959 μs** |  **3,945.380 μs** |     **?** |       **?** | **16.6016** | **15.6250** | **15.6250** | **1122.62 KB** |           **?** |
|                             |          |              |              |               |       |         |         |         |         |            |             |
| **Invalidation_MultipleKeys**   | **10**       | **24,310.35 μs** | **4,684.104 μs** |  **7,010.947 μs** |     **?** |       **?** | **17.5781** | **16.6016** | **16.6016** | **1083.75 KB** |           **?** |
|                             |          |              |              |               |       |         |         |         |         |            |             |
| **Invalidation_MultipleKeys**   | **25**       | **43,961.24 μs** | **8,022.753 μs** | **12,008.080 μs** |     **?** |       **?** | **17.5781** | **15.6250** | **15.6250** | **1564.77 KB** |           **?** |
