```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.82 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean        | Error         | StdDev     | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |------------:|--------------:|-----------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |    **26.64 μs** |      **1.758 μs** |   **0.096 μs** |  **1.00** |    **0.00** |  **0.1831** |       **-** |       **-** |  **17.32 KB** |        **1.00** |
|                             |          |             |               |            |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        | **2,390.14 μs** |  **5,966.593 μs** | **327.049 μs** |     **?** |       **?** | **15.6250** | **15.6250** | **15.6250** |  **362.6 KB** |           **?** |
|                             |          |             |               |            |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       | **4,500.90 μs** | **11,905.385 μs** | **652.574 μs** |     **?** |       **?** | **15.6250** | **15.6250** | **15.6250** | **705.89 KB** |           **?** |
|                             |          |             |               |            |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **5,587.63 μs** | **13,911.096 μs** | **762.514 μs** |     **?** |       **?** | **15.6250** | **15.6250** | **15.6250** | **885.91 KB** |           **?** |
