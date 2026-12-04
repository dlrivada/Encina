```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.75 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                      | keyCount | Mean        | Error         | StdDev       | Ratio | RatioSD | Gen0    | Gen1    | Gen2    | Allocated | Alloc Ratio |
|---------------------------- |--------- |------------:|--------------:|-------------:|------:|--------:|--------:|--------:|--------:|----------:|------------:|
| **Invalidation_NoMatchingKeys** | **?**        |    **26.76 μs** |      **1.352 μs** |     **0.074 μs** |  **1.00** |    **0.00** |  **0.1831** |       **-** |       **-** |  **17.34 KB** |        **1.00** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **5**        | **3,144.39 μs** |  **8,376.021 μs** |   **459.118 μs** |     **?** |       **?** | **15.6250** | **15.6250** | **15.6250** | **362.59 KB** |           **?** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **10**       | **5,819.65 μs** | **16,708.254 μs** |   **915.836 μs** |     **?** |       **?** | **16.6016** | **16.6016** | **16.6016** | **705.89 KB** |           **?** |
|                             |          |             |               |              |       |         |         |         |         |           |             |
| **Invalidation_MultipleKeys**   | **25**       | **7,529.67 μs** | **19,827.430 μs** | **1,086.808 μs** |     **?** |       **?** | **15.6250** | **15.6250** | **15.6250** | **885.91 KB** |           **?** |
